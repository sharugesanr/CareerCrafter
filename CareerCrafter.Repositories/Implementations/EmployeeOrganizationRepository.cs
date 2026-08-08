using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class EmployeeOrganizationRepository : IEmployeeOrganizationRepository
    {
        private readonly AppDbContext _context;

        public EmployeeOrganizationRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<EmployeeOrganization> QueryWithIncludes()
        {
            return _context.EmployeeOrganizations
                .Include(e => e.JobSeekerProfile).ThenInclude(p => p.User)
                .Include(e => e.Organization)
                .Include(e => e.EmployerProfile).ThenInclude(p => p.User)
                .Include(e => e.AssignedDepartment);
        }

        public async Task<EmployeeOrganization?> GetByIdAsync(int employeeOrganizationId)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(e => e.EmployeeOrganizationId == employeeOrganizationId);
        }

        public async Task<List<EmployeeOrganization>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId)
        {
            return await QueryWithIncludes()
                .Where(e => e.JobSeekerProfileId == jobSeekerProfileId)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<EmployeeOrganization>> GetByOrganizationIdAsync(int organizationId, string? status)
        {
            var query = QueryWithIncludes().Where(e => e.OrganizationId == organizationId);

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(e => e.Status == status);
            }

            return await query.OrderByDescending(e => e.CreatedAt).ToListAsync();
        }

        public async Task<bool> HasPendingRequestAsync(int jobSeekerProfileId)
        {
            return await _context.EmployeeOrganizations
                .AnyAsync(e => e.JobSeekerProfileId == jobSeekerProfileId && e.Status == "Pending");
        }

        public async Task<int?> GetApprovedOrganizationIdAsync(int jobSeekerProfileId)
        {
            return await _context.EmployeeOrganizations
                .Where(e => e.JobSeekerProfileId == jobSeekerProfileId && e.Status == "Approved")
                .Select(e => (int?)e.OrganizationId)
                .FirstOrDefaultAsync();
        }

        public async Task AddAsync(EmployeeOrganization employeeOrganization)
        {
            await _context.EmployeeOrganizations.AddAsync(employeeOrganization);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
