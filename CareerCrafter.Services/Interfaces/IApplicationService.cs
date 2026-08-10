using CareerCrafter.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IApplicationService
    {
        Task<ApplicationDto> ApplyAsync(int userId, CreateApplicationDto dto);
        Task<List<ApplicationDto>> GetMyApplicationsAsync(int userId);
        Task<ApplicationDto> GetApplicationByIdAsync(int userId, int applicationId);
        Task WithdrawApplicationAsync(int userId, int applicationId);
        Task<List<ApplicantDto>> GetApplicantsByJobAsync(int userId, int jobId);
        Task<ApplicantDto> UpdateApplicationStatusAsync(int userId, int applicationId, UpdateApplicationStatusDto dto);
        Task<CandidateProfileDto> GetCandidateProfileAsync(int userId, int applicationId);

        /// <summary>
        /// AI match detail for one Application, for the Employer reviewing it (Enterprise
        /// Architecture Refactor, Phase 9) — matched/missing skills and the human-readable
        /// rationale, the same detail level ExplainMatchAsync gives the candidate on the job
        /// detail page. ApplicantDto already carries the score/summary for every applicant in
        /// the list at no extra cost; this is the heavier, lazily-fetched detail view for one
        /// applicant at a time.
        /// </summary>
        Task<MatchExplanationDto> GetApplicationMatchExplanationAsync(int userId, int applicationId);
    }
}
