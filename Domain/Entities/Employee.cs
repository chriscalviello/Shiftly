using Domain.Exceptions;

namespace Domain.Entities
{
    public class Employee
    {
        public int Id { get; private set; }

        public string FirstName { get; private set; } = null!;
        public string LastName { get; private set; } = null!;

        public EmploymentContract EmploymentContract { get; set; } = null!;

        private Employee() { }

        public Employee(string firstName, string lastName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                throw new DomainException("First name is required.");
            if (string.IsNullOrWhiteSpace(lastName))
                throw new DomainException("Last name is required.");

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
        }

        public void UpdateName(string firstName, string lastName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                throw new ArgumentException("First name is required.", nameof(firstName));
            if (string.IsNullOrWhiteSpace(lastName))
                throw new ArgumentException("Last name is required.", nameof(lastName));

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
        }
    }
}