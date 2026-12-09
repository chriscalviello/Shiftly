namespace Application.DTOs
{
    /// <summary>
    /// Represents an Organization's data returned by the API
    /// </summary>
    public record OrganizationDto(
        /// <summary>
        /// Unique identifier of the organization
        /// </summary>
        Guid Identifier,
        /// <summary>
        /// Name of the organization
        /// </summary>
        string Name);

    /// <summary>
    /// Request to create a new organization
    /// </summary>
    public record CreateOrganizationRequest(
        /// <summary>
        /// Name of the organization
        /// </summary>
        string Name);

    /// <summary>
    /// Request to update an organization
    /// </summary>
    public record UpdateOrganizationRequest(
        /// <summary>
        /// New name for the organization
        /// </summary>
        string Name);
}

