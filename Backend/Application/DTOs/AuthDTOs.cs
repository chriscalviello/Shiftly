namespace Application.DTOs
{
    public record RegisterRequest(
        Guid OrganizationIdentifier,
        string Email,
        string Password);

    public record LoginRequest(
        string Email,
        string Password);
}

