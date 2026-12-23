using Application.DTOs;
using DataAccess;
using DataAccess.Identity;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _dbContext;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext dbContext)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
    }

    [HttpGet("registration-status")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetRegistrationStatus(CancellationToken ct)
    {
        var requiresInitialSetup = !await _dbContext.Organizations.AnyAsync(ct);
        return Ok(new { RequiresInitialSetup = requiresInitialSetup });
    }

    [HttpPost("register-first-organization")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterFirstOrganization(
        RegisterFirstOrganizationRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
            return BadRequest("Organization name is required.");

        // SQL Server's retrying execution strategy requires the entire transaction
        // to execute as a single retriable operation.
        var strategy = _dbContext.Database.CreateExecutionStrategy();

        var outcome = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(ct);

            if (await _dbContext.Organizations.AnyAsync(ct))
            {
                return (
                    Result: (IActionResult)Conflict(
                        "Initial setup has already been completed. Use your organization code to register."),
                    User: (ApplicationUser?)null
                );
            }

            var organization = new Organization(request.OrganizationName);
            _dbContext.Organizations.Add(organization);
            await _dbContext.SaveChangesAsync(ct);

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                OrganizationId = organization.Id
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                return (
                    Result: (IActionResult)BadRequest(new
                    {
                        Errors = createResult.Errors.Select(e => e.Description)
                    }),
                    User: (ApplicationUser?)null
                );
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                return (
                    Result: (IActionResult)StatusCode(
                        StatusCodes.Status500InternalServerError,
                        new { Errors = roleResult.Errors.Select(e => e.Description) }),
                    User: (ApplicationUser?)null
                );
            }

            await transaction.CommitAsync(ct);

            return (
                Result: (IActionResult)Ok(new
                {
                    user.Id,
                    user.Email,
                    OrganizationIdentifier = organization.Identifier,
                    Organization = organization.Name,
                    IsAdmin = true
                }),
                User: user
            );
        });

        if (outcome.User is not null)
            await _signInManager.SignInAsync(outcome.User, isPersistent: false);

        return outcome.Result;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var organization = await _dbContext.Organizations
            .FirstOrDefaultAsync(
                o => o.Identifier == request.OrganizationIdentifier);

        if (organization is null)
            return BadRequest("Invalid organization identifier.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            OrganizationId = organization.Id
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Errors = result.Errors.Select(e => e.Description)
            });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);

        return Ok(new
        {
            user.Id,
            user.Email,
            OrganizationIdentifier = organization.Identifier,
            Organization = organization.Name
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null)
            return Unauthorized();

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
            return Unauthorized();

        return Ok(new
        {
            user.Id,
            user.Email,
            OrganizationId = user.OrganizationId
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
            return Unauthorized();

        return Ok(new
        {
            user.Id,
            user.Email,
            OrganizationId = user.OrganizationId,
            IsAdmin = await _userManager.IsInRoleAsync(user, "Admin")
        });
    }
}
