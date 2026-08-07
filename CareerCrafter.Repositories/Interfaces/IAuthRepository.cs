using CareerCrafter.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<User?> GetUserByEmailAsync(string email);
        Task<User> AddUserAsync(User user);
        Task AddEmployerProfileAsync(EmployerProfile profile);
        Task AddJobSeekerProfileAsync(JobSeekerProfile profile);

        Task AddPasswordResetOtpAsync(PasswordResetOtp otp);
        Task<PasswordResetOtp?> GetLatestOtpAsync(int userId, string otpCode);
        Task UpdateUserAsync(User user);
        Task InvalidatePreviousOtpsAsync(int userId);

        // Enterprise Architecture Refactor, Phase 2 — Organization registration + org-context lookups.
        Task<Organization?> GetOrganizationByOfficialEmailAsync(string officialEmail);
        Task AddOrganizationAsync(Organization organization);
        Task AddOrganizationAdminProfileAsync(OrganizationAdminProfile profile);

        /// <summary>Resolves an Employer's Organization for JWT/OrganizationId-context purposes at login.</summary>
        Task<Organization?> GetOrganizationForEmployerAsync(int userId);

        /// <summary>Resolves an Organization Admin's Organization for JWT/OrganizationId-context purposes at login.</summary>
        Task<Organization?> GetOrganizationForOrganizationAdminAsync(int userId);

        Task SaveChangesAsync();
    }
}
