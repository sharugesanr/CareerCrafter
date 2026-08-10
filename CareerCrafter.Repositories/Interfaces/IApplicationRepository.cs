using CareerCrafter.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IApplicationRepository
    {
        Task<Application?> GetByIdAsync(int applicationId);
        Task<Application?> GetByJobAndJobSeekerAsync(int jobId, int jobSeekerProfileId);
        Task<List<Application>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId);
        Task<List<Application>> GetByJobIdAsync(int jobId);

        /// <summary>
        /// Every Application this candidate has with Status = "Hired", across every Employer/
        /// Organization they've ever been hired by (Enterprise Architecture Refactor, Phase 9).
        /// Backs the Internal Mobility "who am I actually eligible to request" gate —
        /// EmployeeOrganizationService.GetJoinableOrganizationsAsync/GetJoinableEmployersAsync use
        /// this to restrict the picker to organizations/employers that hired this candidate,
        /// instead of every Approved organization on the platform.
        /// </summary>
        Task<List<Application>> GetHiredApplicationsByJobSeekerAsync(int jobSeekerProfileId);

        Task AddAsync(Application application);
        Task UpdateAsync(Application application);
        Task<bool> ExistsForResumeAndEmployerAsync(int resumeId, int employerProfileId);
        Task SaveChangesAsync();
    }
}
