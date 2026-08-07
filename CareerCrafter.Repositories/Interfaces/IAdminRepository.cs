using CareerCrafter.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IAdminRepository
    {
        Task<List<User>> GetAllUsersAsync();

        Task<List<JobListing>> GetAllJobsAsync();

        Task<int> CountUsersByRoleAsync(string role);

        Task<int> CountActiveJobsAsync();

        Task<int> CountTotalApplicationsAsync();

        Task<List<Resume>> GetSoftDeletedResumesAsync();
        Task DeleteResumesAsync(List<Resume> resumes);

        /// <summary>All computed match results, for the Phase 6 recruiter-dashboard match-quality aggregate (T49).</summary>
        Task<List<MatchResult>> GetAllMatchResultsAsync();

        /// <summary>All applications, for the Phase 6 recruiter-dashboard pipeline-funnel aggregate (T50).</summary>
        Task<List<Application>> GetAllApplicationsAsync();
    }
}
