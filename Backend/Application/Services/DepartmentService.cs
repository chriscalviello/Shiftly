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
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IUnitOfWork _unitOfWork;

        public DepartmentService(
            IDepartmentRepository departmentRepository,
            IEmployeeRepository employeeRepository,
            IUnitOfWork unitOfWork)
        {
            _departmentRepository = departmentRepository;
            _employeeRepository = employeeRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> AddEmployeeAsync(Guid departmentIdentifier, CreateEmployeeRequest request, CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(departmentIdentifier, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Department with identifier {departmentIdentifier} not found.");

            var employeeIdentifier = department.AddEmployee(request.FirstName, request.LastName);

            await _unitOfWork.SaveChangesAsync(ct);

            return employeeIdentifier;
        }

        public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesByDepartmentAsync(Guid departmentIdentifier, CancellationToken ct)
        {
            var department = await _departmentRepository.GetEntityAsync(departmentIdentifier, includeEmployees: true, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Department with identifier {departmentIdentifier} not found.");

            return department.Employees.Select(cs => new EmployeeDto(
                cs.Identifier,
                cs.FirstName,
                cs.LastName
            )).ToList();
        }

        public async Task RemoveEmployeeAsync(Guid departmentIdentifier, Guid employeeIdentifier, CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(departmentIdentifier, includeEmployees: true, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Department with identifier {departmentIdentifier} not found.");

            var employee = department.Employees.FirstOrDefault(e => e.Identifier == employeeIdentifier)
                ?? throw new EntityNotFoundException($"Employee with identifier {employeeIdentifier} not found.");

            department.RemoveEmployee(employee.Id);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task UpdateEmployeeAsync(Guid departmentIdentifier, Guid employeeIdentifier, UpdateEmployeeRequest request, CancellationToken ct = default)
        {
            var department = await _departmentRepository.GetEntityAsync(departmentIdentifier, includeEmployees: true, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Department with identifier {departmentIdentifier} not found.");

            var employee = department.Employees
                .FirstOrDefault(c => c.Identifier == employeeIdentifier)
                ?? throw new EntityNotFoundException($"Employee with identifier #{departmentIdentifier} not found within the department.");

            department.UpdateEmployee(employee.Id, request.FirstName, request.LastName);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<DepartmentShiftDto>> GetShiftsAsync(
    Guid departmentIdentifier,
    CancellationToken ct = default)
        {
            var department = await _departmentRepository
                .GetEntityAsync(departmentIdentifier, includeShifts: true, cancellationToken: ct);

            if (department is null)
                throw new InvalidOperationException("Department not found.");

            return department.Shifts
                .OrderBy(s => s.StartTime)
                .Select(MapToShiftDto)
                .ToList();
        }

        public async Task<DepartmentShiftDto> AddShiftAsync(
            Guid departmentIdentifier,
            CreateDepartmentShiftRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository
                .GetEntityAsync(departmentIdentifier, includeShifts: true, cancellationToken: ct);

            if (department is null)
                throw new InvalidOperationException("Department not found.");

            department.AddShift(request.StartTime, request.EndTime);

            await _unitOfWork.SaveChangesAsync(ct);

            var shift = department.Shifts
                .Single(s =>
                    s.StartTime == request.StartTime &&
                    s.EndTime == request.EndTime);

            return MapToShiftDto(shift);
        }

        public async Task UpdateShiftAsync(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            UpdateDepartmentShiftRequest request,
            CancellationToken ct = default)
        {
            var department = await _departmentRepository
                .GetEntityAsync(departmentIdentifier, includeShifts: true, cancellationToken: ct);

            if (department is null)
                throw new InvalidOperationException("Department not found.");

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
            var department = await _departmentRepository
                .GetEntityAsync(departmentIdentifier, includeShifts: true, cancellationToken: ct);

            if (department is null)
                throw new InvalidOperationException("Department not found.");

            department.RemoveShift(shiftIdentifier);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        private static DepartmentShiftDto MapToShiftDto(DepartmentShift shift)
        {
            return new DepartmentShiftDto(
                shift.Identifier,
                shift.StartTime,
                shift.EndTime);
        }
    }
}

