namespace Domain.Entities;

public class EmploymentContract
{
    public Guid Id { get; set; }

    public EmploymentType EmploymentType { get; set; }

    public int ContractedHoursPerWeek { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public decimal? HourlyRate { get; set; }
}