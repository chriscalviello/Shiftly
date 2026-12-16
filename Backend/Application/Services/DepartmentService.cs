
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IScheduleRepository _scheduleRepository;
        private readonly IUnitOfWork _unitOfWork;

        public DepartmentService(
            IDepartmentRepository departmentRepository,
            IScheduleRepository scheduleRepository,
            IUnitOfWork unitOfWork)
        {
            _departmentRepository = departmentRepository;
            _scheduleRepository = scheduleRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> AddEmployeeAsync(
            Guid departmentIdentifier,
            CreateEmployeeRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var employeeIdentifier = department.AddEmployee(
                request.FirstName,
                request.LastName);

            await _unitOfWork.SaveChangesAsync(ct);

            return employeeIdentifier;
        }

        public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesByDepartmentAsync(
            Guid departmentIdentifier,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeEmployees: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            return department.Employees
                .Select(e => new EmployeeDto(
                    e.Identifier,
                    e.FirstName,
                    e.LastName))
                .ToList();
        }

        public async Task RemoveEmployeeAsync(
            Guid departmentIdentifier,
            Guid employeeIdentifier,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeEmployees: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var employee = department.Employees.FirstOrDefault(
                e => e.Identifier == employeeIdentifier)
                ?? throw new EntityNotFoundException(
                    $"Employee with identifier {employeeIdentifier} not found.");

            department.RemoveEmployee(employee.Id);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task UpdateEmployeeAsync(
            Guid departmentIdentifier,
            Guid employeeIdentifier,
            UpdateEmployeeRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeEmployees: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var employee = department.Employees.FirstOrDefault(
                e => e.Identifier == employeeIdentifier)
                ?? throw new EntityNotFoundException(
                    $"Employee with identifier {employeeIdentifier} not found within the department.");

            department.UpdateEmployee(
                employee.Id,
                request.FirstName,
                request.LastName);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<DepartmentShiftDto>> GetShiftsAsync(
            Guid departmentIdentifier,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeShifts: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            return department.Shifts
                .Where(s => s.IsActive)
                .OrderBy(s => s.StartTime)
                .Select(MapToShiftDto)
                .ToList();
        }

        public async Task<DepartmentShiftDto> AddShiftAsync(
            Guid departmentIdentifier,
            CreateDepartmentShiftRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeShifts: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var shiftIdentifier = department.AddShift(
                request.StartTime,
                request.EndTime);

            await _unitOfWork.SaveChangesAsync(ct);

            var shift = department.Shifts.Single(
                s => s.Identifier == shiftIdentifier);

            return MapToShiftDto(shift);
        }

        public async Task UpdateShiftAsync(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            UpdateDepartmentShiftRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeShifts: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var shift = department.Shifts.FirstOrDefault(
                s => s.Identifier == shiftIdentifier)
                ?? throw new EntityNotFoundException(
                    $"Department shift with identifier {shiftIdentifier} not found.");

            if (!shift.IsActive)
                throw new DomainException("An inactive shift cannot be updated.");

            var isUsed = await _scheduleRepository.IsDepartmentShiftUsedAsync(
                shiftIdentifier,
                ct);

            if (isUsed)
                throw new DomainException(
                    "A department shift that has been used in a schedule cannot be updated. Create a new shift instead.");

            department.UpdateShift(
                shiftIdentifier,
                request.StartTime,
                request.EndTime);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task RemoveShiftAsync(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(
                departmentIdentifier,
                includeShifts: true,
                cancellationToken: ct)
                ?? throw new EntityNotFoundException(
                    $"Department with identifier {departmentIdentifier} not found.");

            var shift = department.Shifts.FirstOrDefault(
                s => s.Identifier == shiftIdentifier)
                ?? throw new EntityNotFoundException(
                    $"Department shift with identifier {shiftIdentifier} not found.");

            if (!shift.IsActive)
                return;

            department.DeactivateShift(shiftIdentifier);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        private static DepartmentShiftDto MapToShiftDto(
            DepartmentShift shift)
        {
            return new DepartmentShiftDto(
                shift.Identifier,
                shift.StartTime,
                shift.EndTime);
        }
    }
}
