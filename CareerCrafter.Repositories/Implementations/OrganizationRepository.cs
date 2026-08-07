using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class OrganizationRepository : IOrganizationRepository
    {
        private readonly AppDbContext _context;

        public OrganizationRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Organization> QueryWithIncludes()
        {
            return _context.Organizations
                .Include(o => o.OrganizationAdminProfile)
                    .ThenInclude(p => p.User)
                .Include(o => o.EmployerProfiles)
                .Include(o => o.JobListings)
                .Include(o => o.EmployeeOrganizations);
        }

        public async Task<List<Organization>> GetAllAsync(string? verificationStatus)
        {
            var query = QueryWithIncludes();

            if (!string.IsNullOrWhiteSpace(verificationStatus))
            {
                query = query.Where(o => o.VerificationStatus == verificationStatus);
            }

            return await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<Organization?> GetByIdAsync(int organizationId)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(o => o.OrganizationId == organizationId);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
