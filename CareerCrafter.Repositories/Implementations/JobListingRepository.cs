using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{

    public class JobListingRepository : IJobListingRepository
    {
        private readonly AppDbContext _context;

        public JobListingRepository(AppDbContext context)
        {
            _context = context;
        }

        // Phase 5 (Enterprise Architecture Refactor): every query below now also loads
        // EmployerProfile.Organization, since JobListingService.MapToDto/SearchJobsAsync read
        // CompanyName from Organization.Name rather than the legacy EmployerProfile.CompanyName
        // column — see that service for the rationale.

        public async Task<JobListing?> GetByIdAsync(int jobId)
        {
            return await _context.JobListings
                .Include(j => j.EmployerProfile).ThenInclude(e => e.Organization)
                .FirstOrDefaultAsync(j => j.JobId == jobId);
        }

        public async Task<List<JobListing>> GetAllActiveAsync()
        {
            // Phase 9: a listing is only publicly visible while its own Employer is Active AND
            // its Organization is still Approved — an Organization Admin suspending the
            // organization, or being disabled by their own Organization Admin, must immediately
            // pull every one of that Employer's/Organization's jobs out of search and
            // recommendations, not just block new posts going forward.
            return await _context.JobListings
                .Include(j => j.EmployerProfile).ThenInclude(e => e.Organization)
                .Where(j => j.IsActive == true
                    && j.IsInternalOnly != true
                    && j.EmployerProfile.Status == "Active"
                    && j.EmployerProfile.Organization.VerificationStatus == "Approved")
                .ToListAsync();
        }

        public async Task<List<JobListing>> GetAllActiveInternalOnlyAsync(int organizationId)
        {
            // Enterprise Architecture Refactor, Phase 6: scoped to one organization — see the
            // interface doc comment for why the old unscoped signature was a cross-org leak.
            // Phase 9: same Employer-Active/Organization-Approved visibility rule as
            // GetAllActiveAsync above — an internal listing from a disabled Employer or a
            // since-suspended Organization must disappear from Internal Mobility too.
            return await _context.JobListings
                .Include(j => j.EmployerProfile).ThenInclude(e => e.Organization)
                .Where(j => j.IsActive == true
                    && j.IsInternalOnly == true
                    && j.OrganizationId == organizationId
                    && j.EmployerProfile.Status == "Active"
                    && j.EmployerProfile.Organization.VerificationStatus == "Approved")
                .ToListAsync();
        }

        public async Task<List<JobListing>> GetAllAsync()
        {
            return await _context.JobListings
                .Include(j => j.EmployerProfile).ThenInclude(e => e.Organization)
                .ToListAsync();
        }

        public async Task<List<JobListing>> GetByEmployerProfileIdAsync(int employerProfileId)
        {
            return await _context.JobListings
                .Include(j => j.EmployerProfile).ThenInclude(e => e.Organization)
                .Where(j => j.EmployerProfileId == employerProfileId)
                .ToListAsync();
        }

        public async Task AddAsync(JobListing job)
        {
            await _context.JobListings.AddAsync(job);
        }

        public async Task UpdateAsync(JobListing job)
        {
            _context.JobListings.Update(job);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
