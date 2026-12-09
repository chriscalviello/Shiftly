using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Services
{
	public class OrganizationService : IOrganizationService
	{
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IUnitOfWork _unitOfWork;

        public OrganizationService(
			IOrganizationRepository organizationRepository,
			IUnitOfWork unitOfWork)
		{
			_organizationRepository = organizationRepository;
			_unitOfWork = unitOfWork;
		}

        public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsByOrganizationAsync(Guid identifier, CancellationToken ct)
        {
            var organization = await _organizationRepository.GetEntityAsync(identifier, includeDepartments: true, ct)
                ?? throw new EntityNotFoundException($"Organization with identifier {identifier} not found.");

            return organization.Departments.Select(cs => new DepartmentDto(
                cs.Identifier,
                cs.Name
            )).ToList();
        }

        public async Task<Guid> AddDepartmentAsync(Guid organizationIdentifier, CreateDepartmentRequest request, CancellationToken ct = default)
        {
            var organization = await _organizationRepository.GetEntityAsync(organizationIdentifier, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Organization with identifier {organizationIdentifier} not found.");

            var departmentIdentifier = organization.AddDepartment(request.Name);

            await _unitOfWork.SaveChangesAsync(ct);

            return departmentIdentifier;
        }

        public async Task UpdateDepartmentAsync(
            Guid organizationIdentifier,
            Guid departmentIdentifier,
            UpdateDepartmentRequest request,
            CancellationToken ct = default)
        {
            var organization = await _organizationRepository.GetEntityAsync(organizationIdentifier, includeDepartments: true, ct)
                ?? throw new EntityNotFoundException($"Organization with identifier {organizationIdentifier} not found.");

            var department = organization.Departments
                .FirstOrDefault(c => c.Identifier == departmentIdentifier)
                ?? throw new EntityNotFoundException($"Department with identifier #{departmentIdentifier} not found within the charging station.");

            organization.UpdateDepartment(department.Id, request.Name);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task RemoveDepartmentAsync(Guid organizationIdentifier, Guid departmentIdentifier, CancellationToken ct = default)
        {
            var organization = await _organizationRepository.GetEntityAsync(organizationIdentifier, includeDepartments: true, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Organization with identifier {organizationIdentifier} not found.");

            var department = organization.Departments
                .FirstOrDefault(c => c.Identifier == departmentIdentifier)
                ?? throw new EntityNotFoundException($"Department with identifier #{departmentIdentifier} not found within the charging station.");

            organization.RemoveDepartment(department.Id);

            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task<Guid> CreateOrganizationAsync(CreateOrganizationRequest request, CancellationToken ct = default)
        {
            var organization = new Organization(request.Name);

            await _organizationRepository.AddAsync(organization, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return organization.Identifier;
        }

        public async Task DeleteOrganizationAsync(Guid identifier, CancellationToken ct = default)
        {
            var entity = await _organizationRepository.GetEntityAsync(identifier, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Group with identifier {identifier} not found.");

            _organizationRepository.Delete(entity);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task<PagedResult<OrganizationDto>> GetAllOrganizationsAsync(int page, int pageSize, CancellationToken ct)
        {
            var (organizations, total) = await _organizationRepository.GetPagedAsync(page, pageSize, ct);

            var dtos = organizations.Select(g => new OrganizationDto(
                g.Identifier,
                g.Name
            )).ToList();

            return new PagedResult<OrganizationDto>(dtos, total, page, pageSize);
        }

        public async Task<OrganizationDto> GetByIdentifierAsync(Guid identifier, CancellationToken ct)
        {
            var group = await _organizationRepository.GetByIdentifierAsync(identifier, ct)
                ?? throw new EntityNotFoundException($"Group with identifier {identifier} not found.");

            return new OrganizationDto(
                group.Identifier,
                group.Name);
        }

        public async Task UpdateOrganizationAsync(Guid identifier, UpdateOrganizationRequest request, CancellationToken ct = default)
        {
            var entity = await _organizationRepository.GetEntityAsync(identifier, cancellationToken: ct)
                ?? throw new EntityNotFoundException($"Group with identifier {identifier} not found.");

            if (!string.IsNullOrWhiteSpace(request.Name))
                entity.UpdateName(request.Name.Trim());

            await _unitOfWork.SaveChangesAsync(ct);
        }
    }
}

