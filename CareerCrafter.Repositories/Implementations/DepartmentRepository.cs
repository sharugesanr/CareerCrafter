using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly AppDbContext _context;

        public DepartmentRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Department> QueryWithIncludes()
        {
            return _context.Departments
                .Include(d => d.EmployerProfiles)
                .Include(d => d.EmployeeOrganizations);
        }

        public async Task<List<Department>> GetByOrganizationIdAsync(int organizationId)
        {
            return await QueryWithIncludes()
                .Where(d => d.OrganizationId == organizationId)
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Department?> GetByIdAsync(int departmentId)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(d => d.DepartmentId == departmentId);
        }

        public async Task<Department?> GetByNameAsync(int organizationId, string name)
        {
            return await _context.Departments
                .FirstOrDefaultAsync(d => d.OrganizationId == organizationId && d.Name == name);
        }

        public async Task AddAsync(Department department)
        {
            await _context.Departments.AddAsync(department);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
