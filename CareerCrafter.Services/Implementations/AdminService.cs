using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IFileStorageService _fileStorage;
        private readonly IResumeRepository _resumeRepo;
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly IResumeParsingService _resumeParsingService;
        private readonly IJobEmbeddingService _jobEmbeddingService;
        private readonly ISkillEmbeddingService _skillEmbeddingService;
        private readonly ILogger<AdminService> _logger;

        public AdminService(
            IAdminRepository adminRepository,
            IFileStorageService fileStorage,
            IResumeRepository resumeRepo,
            ISkillProfileRepository skillProfileRepo,
            IResumeParsingService resumeParsingService,
            IJobEmbeddingService jobEmbeddingService,
            ISkillEmbeddingService skillEmbeddingService,
            ILogger<AdminService> logger)
        {
            _adminRepository = adminRepository;
            _fileStorage = fileStorage;
            _resumeRepo = resumeRepo;
            _skillProfileRepo = skillProfileRepo;
            _resumeParsingService = resumeParsingService;
            _jobEmbeddingService = jobEmbeddingService;
            _skillEmbeddingService = skillEmbeddingService;
            _logger = logger;
        }

        public async Task<AdminPurgeResultDto> PurgeDeletedResumesAsync()
        {
            var deletedResumes = await _adminRepository.GetSoftDeletedResumesAsync();

            if (!deletedResumes.Any())
            {
                return new AdminPurgeResultDto
                {
                    Deleted = 0,
                    Skipped = 0,
                    Message = "No soft-deleted resumes found to purge."
                };
            }

            var removableResumes = new List<Resume>();
            int skipped = 0;

            foreach (var resume in deletedResumes)
            {
                if (resume.Applications.Any())
                {
                    skipped++;
                    continue;
                }

                // Goes through the same IFileStorageService the upload/download paths use, so
                // purge deletes the actual blob once Azure Blob Storage is the active provider
                // instead of silently no-op'ing against a local path that no longer holds the file.
                await _fileStorage.DeleteAsync(resume.FilePath);

                removableResumes.Add(resume);
            }

            if (removableResumes.Any())
            {
                await _adminRepository.DeleteResumesAsync(removableResumes);
            }

            string message;

            if (removableResumes.Count == 0)
            {
                message = $"{skipped} resume(s) could not be deleted because they are linked to job applications.";
            }
            else if (skipped == 0)
            {
                message = $"{removableResumes.Count} resume(s) permanently deleted successfully.";
            }
            else
            {
                message = $"{removableResumes.Count} resume(s) permanently deleted. {skipped} resume(s) were retained because they are linked to job applications.";
            }

            return new AdminPurgeResultDto
            {
                Deleted = removableResumes.Count,
                Skipped = skipped,
                Message = message
            };
        }

        public async Task<List<AdminUserDto>> GetAllUsersAsync()
        {
            var users = await _adminRepository.GetAllUsersAsync();

            return users.Select(u => new AdminUserDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                CreatedAt = u.CreatedAt
            }).ToList();
        }

        public async Task<List<AdminJobDto>> GetAllJobsAsync()
        {
            var jobs = await _adminRepository.GetAllJobsAsync();

            return jobs.Select(j => new AdminJobDto
            {
                JobId = j.JobId,
                Title = j.Title,
                CompanyName = j.EmployerProfile!.CompanyName,
                IsActive = j.IsActive,
                PostedAt = j.PostedAt
            }).ToList();
        }

        public async Task<PlatformStatsDto> GetPlatformStatsAsync()
        {
            return new PlatformStatsDto
            {
                TotalJobSeekers = await _adminRepository.CountUsersByRoleAsync("JobSeeker"),
                TotalEmployers = await _adminRepository.CountUsersByRoleAsync("Employer"),
                TotalActiveJobs = await _adminRepository.CountActiveJobsAsync(),
                TotalApplications = await _adminRepository.CountTotalApplicationsAsync()
            };
        }

        public async Task<SkillProfileBackfillResultDto> BackfillResumeSkillProfilesAsync()
        {
            var resumes = await _resumeRepo.GetAllActiveResumesAsync();

            int processed = 0, skipped = 0, failed = 0;

            foreach (var resume in resumes)
            {
                var existingAIExtracted = await _skillProfileRepo.GetByJobSeekerProfileIdAndSourceAsync(
                    resume.JobSeekerProfileId, "AIExtracted");

                if (existingAIExtracted.Count > 0)
                {
                    skipped++;
                    continue;
                }

                try
                {
                    if (!await _fileStorage.ExistsAsync(resume.FilePath))
                    {
                        skipped++;
                        continue;
                    }

                    var fileBytes = await _fileStorage.ReadAllBytesAsync(resume.FilePath);
                    await _resumeParsingService.ProcessResumeAsync(
                        resume.ResumeId, resume.JobSeekerProfileId, fileBytes, resume.FileName);
                    processed++;
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogWarning(ex, "Backfill: AI resume parsing failed for resume {ResumeId}.", resume.ResumeId);
                }
            }

            return new SkillProfileBackfillResultDto
            {
                Processed = processed,
                Skipped = skipped,
                Failed = failed,
                Message = $"{processed} resume(s) parsed, {skipped} skipped (already had AI-extracted skills or file missing), {failed} failed."
            };
        }

        public async Task<JobEmbeddingBackfillResultDto> BackfillJobEmbeddingsAsync()
        {
            return await _jobEmbeddingService.BackfillAllAsync();
        }

        public async Task<SkillEmbeddingBackfillResultDto> BackfillSkillEmbeddingsAsync()
        {
            return await _skillEmbeddingService.BackfillAllAsync();
        }

        public async Task<MatchQualityStatsDto> GetMatchQualityStatsAsync()
        {
            var matchResults = await _adminRepository.GetAllMatchResultsAsync();
            var applications = await _adminRepository.GetAllApplicationsAsync();

            var scores = matchResults.Select(m => m.OverallScore).ToList();
            var applicationScores = applications
                .Where(a => a.MatchScore.HasValue)
                .Select(a => a.MatchScore!.Value)
                .ToList();

            return new MatchQualityStatsDto
            {
                TotalMatchResultsComputed = scores.Count,
                AverageOverallScore = scores.Count > 0 ? Math.Round(scores.Average(), 2) : 0,
                ExcellentCount = scores.Count(s => s >= 80),
                GoodCount = scores.Count(s => s >= 60 && s < 80),
                FairCount = scores.Count(s => s >= 40 && s < 60),
                PoorCount = scores.Count(s => s < 40),
                ApplicationsWithScoreCount = applicationScores.Count,
                AverageApplicationMatchScore = applicationScores.Count > 0
                    ? Math.Round(applicationScores.Average(), 2)
                    : (decimal?)null
            };
        }

        public async Task<ApplicationFunnelStatsDto> GetApplicationFunnelStatsAsync()
        {
            var applications = await _adminRepository.GetAllApplicationsAsync();
            var total = applications.Count;

            int CountByStatus(string status) => applications.Count(a => a.Status == status);

            var applied = CountByStatus("Applied");
            var reviewed = CountByStatus("Reviewed");
            var shortlisted = CountByStatus("Shortlisted");
            var rejected = CountByStatus("Rejected");
            var withdrawn = CountByStatus("Withdrawn");

            return new ApplicationFunnelStatsDto
            {
                TotalApplications = total,
                AppliedCount = applied,
                ReviewedCount = reviewed,
                ShortlistedCount = shortlisted,
                RejectedCount = rejected,
                WithdrawnCount = withdrawn,
                ShortlistRate = total > 0 ? Math.Round((decimal)shortlisted / total * 100, 2) : 0,
                RejectionRate = total > 0 ? Math.Round((decimal)rejected / total * 100, 2) : 0
            };
        }
    }
}
