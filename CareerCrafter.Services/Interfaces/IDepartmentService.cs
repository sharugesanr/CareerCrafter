using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IDepartmentService
    {
        Task<List<DepartmentDto>> GetByOrganizationAsync(int organizationId);
        Task<DepartmentDto> CreateAsync(int organizationId, CreateDepartmentDto dto);
    }
}
