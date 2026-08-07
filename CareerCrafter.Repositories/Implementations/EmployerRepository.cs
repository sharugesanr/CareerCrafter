using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class EmployerRepository : IEmployerRepository
    {
        private readonly AppDbContext _context;

        public EmployerRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<EmployerProfile> QueryWithIncludes()
        {
            return _context.EmployerProfiles
                .Include(e => e.User)
                .Include(e => e.AssignedDepartment)
                .Include(e => e.JobListings);
        }

        public async Task<EmployerProfile?> GetByUserIdAsync(int userId)
        {
            return await _context.EmployerProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.UserId == userId);
        }

        public async Task<EmployerProfile?> GetByIdAsync(int employerProfileId)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(e => e.EmployerProfileId == employerProfileId);
        }

        public async Task<List<EmployerProfile>> GetByOrganizationIdAsync(int organizationId)
        {
            return await QueryWithIncludes()
                .Where(e => e.OrganizationId == organizationId)
                .OrderBy(e => e.User.FullName)
                .ToListAsync();
        }

        public async Task UpdateProfileAsync(EmployerProfile profile)
        {
            _context.EmployerProfiles.Update(profile);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
