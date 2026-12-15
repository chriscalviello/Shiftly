using Application.DTOs;

namespace Application.Interfaces
{
    public interface IDepartmentService
    {
        Task<IReadOnlyList<EmployeeDto>> GetEmployeesByDepartmentAsync(Guid departmentIdentifier, CancellationToken ct);
        Task<Guid> AddEmployeeAsync(
            Guid departmentIdentifier,
            CreateEmployeeRequest request,
            CancellationToken ct = default);
        Task UpdateEmployeeAsync(
            Guid departmentIdentifier,
            Guid employeeIdentifier,
            UpdateEmployeeRequest request,
            CancellationToken ct = default);
        Task RemoveEmployeeAsync(Guid departmentIdentifier, Guid employeeIdentifier, CancellationToken ct = default);
        Task<IReadOnlyList<DepartmentShiftDto>> GetShiftsAsync(Guid departmentIdentifier, CancellationToken ct = default);
        Task<DepartmentShiftDto> AddShiftAsync(
            Guid departmentIdentifier,
            CreateDepartmentShiftRequest request,
            CancellationToken ct = default);
        Task UpdateShiftAsync(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            UpdateDepartmentShiftRequest request,
            CancellationToken ct = default);
        Task RemoveShiftAsync(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            CancellationToken ct = default);
    }
}

