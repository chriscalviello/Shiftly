namespace Application.DTOs
{
    /// <summary>
    /// Represents a Department's data returned by the API
    /// </summary>
	public record DepartmentDto(
        /// <summary>
        /// Unique identifier of the organization
        /// </summary>
        Guid Identifier,
        /// <summary>
        /// Name of the organization
        /// </summary>
        string Name);

    /// <summary>
    /// Request to create a new department
    /// </summary>
    public record CreateDepartmentRequest(
        /// <summary>
        /// Name of the department
        /// </summary>
        string Name);

    /// <summary>
    /// Request to update a department's name
    /// </summary>
    public record UpdateDepartmentRequest(
        /// <summary>
        /// Name of the department
        /// </summary>
        string Name);
}

