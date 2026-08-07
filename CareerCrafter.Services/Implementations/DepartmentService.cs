using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Common;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// Lets an Organization Admin curate their own organization's Department catalog (Enterprise
    /// Architecture Refactor, Phase 4) — the catalog EmployerService.CreateEmployerAsync and
    /// EmployeeOrganizationService.ApproveAsync assign Employers/internal-employee records to.
    /// </summary>
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly ILogger<DepartmentService> _logger;

        public DepartmentService(
            IDepartmentRepository departmentRepository,
            IOrganizationRepository organizationRepository,
            ILogger<DepartmentService> logger)
        {
            _departmentRepository = departmentRepository;
            _organizationRepository = organizationRepository;
            _logger = logger;
        }

        public async Task<List<DepartmentDto>> GetByOrganizationAsync(int organizationId)
        {
            var departments = await _departmentRepository.GetByOrganizationIdAsync(organizationId);
            return departments.Select(MapToDto).ToList();
        }

        public async Task<DepartmentDto> CreateAsync(int organizationId, CreateDepartmentDto dto)
        {
            var organization = await _organizationRepository.GetByIdAsync(organizationId)
                ?? throw new NotFoundException($"Organization {organizationId} was not found.");

            OrganizationAccessGuard.EnsureApproved(organization);

            var existing = await _departmentRepository.GetByNameAsync(organizationId, dto.Name);
            if (existing != null)
                throw new DuplicateException($"A department named '{dto.Name}' already exists in this organization.");

            var department = new Department
            {
                OrganizationId = organizationId,
                Name = dto.Name,
                CreatedAt = DateTime.Now
            };

            await _departmentRepository.AddAsync(department);
            await _departmentRepository.SaveChangesAsync();

            _logger.LogInformation(
                "Organization {OrganizationId} created Department {DepartmentId} ('{Name}').",
                organizationId, department.DepartmentId, department.Name);

            return MapToDto(department);
        }

        private static DepartmentDto MapToDto(Department department) => new()
        {
            DepartmentId = department.DepartmentId,
            Name = department.Name,
            CreatedAt = department.CreatedAt,
            EmployerCount = department.EmployerProfiles?.Count ?? 0,
            EmployeeCount = department.EmployeeOrganizations?.Count ?? 0
        };
    }
}
