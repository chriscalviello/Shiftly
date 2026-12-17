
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

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var organization = new Organization(request.OrganizationName);

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            Organization = organization
        };

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync();

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Errors = result.Errors.Select(e => e.Description)
            });
        }

        await transaction.CommitAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);

        return Ok(new
        {
            user.Id,
            user.Email,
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

public record RegisterRequest(
    string OrganizationName,
    string Email,
    string Password);

public record LoginRequest(
    string Email,
    string Password);
