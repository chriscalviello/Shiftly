namespace Domain.Projections
{
	public record EmployeeProjection(
        Guid Identifier,
        string Name,
        string LastName);
}

