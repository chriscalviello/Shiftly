namespace Application.DTOs
{
    /// <summary>
    /// Represents an Employee's data returned by the API
    /// </summary>
	public record EmployeeDto(
        /// <summary>
        /// Unique identifier of the employee
        /// </summary>
        Guid Identifier,
        /// <summary>
        /// Name of the employee
        /// </summary>
        string FirstName,
        /// <summary>
        /// Last name of the employee
        /// </summary>
        string LastName);

    /// <summary>
    /// Request to create a new employee
    /// </summary>
    public record CreateEmployeeRequest(
        /// <summary>
        /// Name of the employee
        /// </summary>
        string FirstName,
        /// <summary>
        /// Last name of the employee
        /// </summary>
        string LastName);

    /// <summary>
    /// Request to update an employee
    /// </summary>
    public record UpdateEmployeeRequest(
        /// <summary>
        /// Name of the employee
        /// </summary>
        string FirstName,
        /// <summary>
        /// Last name of the employee
        /// </summary>
        string LastName);
}

