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
        private readonly ISkillNormalizationService _skillNormalizationService;
        private readonly ILearningResourceRepository _learningResourceRepo;
        private readonly ILogger<AdminService> _logger;

        public AdminService(
            IAdminRepository adminRepository,
            IFileStorageService fileStorage,
            IResumeRepository resumeRepo,
            ISkillProfileRepository skillProfileRepo,
            IResumeParsingService resumeParsingService,
            IJobEmbeddingService jobEmbeddingService,
            ISkillEmbeddingService skillEmbeddingService,
            ISkillNormalizationService skillNormalizationService,
            ILearningResourceRepository learningResourceRepo,
            ILogger<AdminService> logger)
        {
            _adminRepository = adminRepository;
            _fileStorage = fileStorage;
            _resumeRepo = resumeRepo;
            _skillProfileRepo = skillProfileRepo;
            _resumeParsingService = resumeParsingService;
            _jobEmbeddingService = jobEmbeddingService;
            _skillEmbeddingService = skillEmbeddingService;
            _skillNormalizationService = skillNormalizationService;
            _learningResourceRepo = learningResourceRepo;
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

        public async Task<LearningResourceSeedResultDto> SeedLearningResourcesAsync()
        {
            if (await _learningResourceRepo.AnyAsync())
            {
                return new LearningResourceSeedResultDto
                {
                    ResourcesCreated = 0,
                    Skipped = 0,
                    Message = "The learning resource catalog already has entries; seeding was skipped. Safe to re-run once the catalog is empty."
                };
            }

            // Phase 7 / T56: there's no external course-provider integration yet, so the catalog
            // starts from a curated, static set covering the skills this marketplace's job
            // listings realistically require. Each entry is tagged to a SkillTaxonomy row via the
            // same auto-create-if-missing normalization Phase 4 already uses for resume skills.
            var catalog = new (string Title, string Provider, string Url, string ResourceType, string SkillName)[]
            {
                ("React – The Complete Guide", "Udemy", "https://www.udemy.com/course/react-the-complete-guide-incl-redux/", "Course", "React"),
                ("JavaScript.info — The Modern JavaScript Tutorial", "javascript.info", "https://javascript.info/", "Article", "JavaScript"),
                ("TypeScript Deep Dive", "GitBook", "https://basarat.gitbook.io/typescript/", "Article", "TypeScript"),
                ("C# Programming Guide", "Microsoft Learn", "https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/", "Documentation", "C#"),
                ("Build web APIs with ASP.NET Core", "Microsoft Learn", "https://learn.microsoft.com/en-us/training/modules/build-web-api-aspnet-core/", "Course", "ASP.NET Core"),
                ("Entity Framework Core: Get Started", "Microsoft Learn", "https://learn.microsoft.com/en-us/ef/core/get-started/overview/first-app", "Documentation", "Entity Framework Core"),
                ("SQL for Data Analysis", "Udacity", "https://www.udacity.com/course/sql-for-data-analysis--ud198", "Course", "SQL"),
                ("Microsoft Azure Fundamentals (AZ-900)", "Microsoft Learn", "https://learn.microsoft.com/en-us/training/courses/az-900t00", "Certification", "Azure"),
                ("Docker: Get Started", "Docker Docs", "https://docs.docker.com/get-started/", "Documentation", "Docker"),
                ("Kubernetes Basics", "Kubernetes.io", "https://kubernetes.io/docs/tutorials/kubernetes-basics/", "Documentation", "Kubernetes"),
                ("Python for Everybody", "Coursera", "https://www.coursera.org/specializations/python", "Course", "Python"),
                ("Node.js Design Patterns", "O'Reilly", "https://www.oreilly.com/library/view/nodejs-design-patterns/9781839214110/", "Book", "Node.js"),
                ("Pro Git", "git-scm.com", "https://git-scm.com/book/en/v2", "Book", "Git"),
                ("REST API Design Best Practices", "Microsoft Learn", "https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design", "Article", "REST API Design"),
                ("Agile Development Specialization", "Coursera", "https://www.coursera.org/specializations/agile-development", "Course", "Agile"),
                ("Effective Communication Skills", "LinkedIn Learning", "https://www.linkedin.com/learning/topics/communication", "Course", "Communication"),
                ("Leadership Foundations", "LinkedIn Learning", "https://www.linkedin.com/learning/topics/leadership", "Course", "Leadership"),
                ("Data Structures and Algorithms Specialization", "Coursera", "https://www.coursera.org/specializations/data-structures-algorithms", "Course", "Data Structures")
            };

            var resources = new List<LearningResource>();
            foreach (var entry in catalog)
            {
                var skillTaxonomyId = await _skillNormalizationService.NormalizeAsync(entry.SkillName);
                resources.Add(new LearningResource
                {
                    Title = entry.Title,
                    Provider = entry.Provider,
                    Url = entry.Url,
                    ResourceType = entry.ResourceType,
                    SkillTaxonomyId = skillTaxonomyId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _learningResourceRepo.AddRangeAsync(resources);
            await _learningResourceRepo.SaveChangesAsync();

            return new LearningResourceSeedResultDto
            {
                ResourcesCreated = resources.Count,
                Skipped = 0,
                Message = $"{resources.Count} learning resource(s) seeded across {catalog.Select(c => c.SkillName).Distinct().Count()} skill(s)."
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
