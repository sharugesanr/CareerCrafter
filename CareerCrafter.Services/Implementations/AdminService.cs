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
        private readonly IAuthService _authService;
        private readonly IOrganizationService _organizationService;
        private readonly IEmployerService _employerService;
        private readonly IDepartmentService _departmentService;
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
            IAuthService authService,
            IOrganizationService organizationService,
            IEmployerService employerService,
            IDepartmentService departmentService,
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
            _authService = authService;
            _organizationService = organizationService;
            _employerService = employerService;
            _departmentService = departmentService;
            _logger = logger;
        }

        /// <summary>
        /// One seed organization's shape: its own registration fields, the department names to
        /// create, and the employers to create under them (each tagged to one of those department
        /// names so <see cref="SeedDemoOrganizationsAsync"/> can resolve the right DepartmentId).
        /// </summary>
        private sealed record DemoOrgSeed(
            string OrganizationName,
            string OfficialEmail,
            string Website,
            string Description,
            string AdminFullName,
            string AdminEmail,
            string[] DepartmentNames,
            (string FullName, string Email, string DepartmentName, string Designation)[] Employers);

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
                // Final-verification fix: read from Organization.Name, not the legacy
                // EmployerProfile.CompanyName column — this call site was the one place Phase
                // 5/6's CompanyName migration missed, so the Admin Dashboard's "All Jobs" list
                // could show a different company name than the one Job Seekers see for the same
                // job (e.g. after CompanyName was seeded once at Employer-creation time but the
                // Employer later edited their own profile's free-text CompanyName field).
                CompanyName = j.EmployerProfile!.Organization!.Name,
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

        public async Task<DemoOrganizationSeedResultDto> SeedDemoOrganizationsAsync()
        {
            const string demoPassword = "Demo@12345";

            var seeds = new[]
            {
                new DemoOrgSeed(
                    OrganizationName: "Nexbridge Technologies",
                    OfficialEmail: "hr@nexbridgetech.example.com",
                    Website: "https://www.nexbridgetech.example.com",
                    Description: "A mid-size software consultancy specializing in cloud-native enterprise platforms.",
                    AdminFullName: "Asha Nair",
                    AdminEmail: "admin@nexbridgetech.example.com",
                    DepartmentNames: new[] { "Engineering", "Human Resources" },
                    Employers: new[]
                    {
                        ("Rahul Menon", "rahul.menon@nexbridgetech.example.com", "Engineering", "Engineering Manager"),
                        ("Priya Iyer", "priya.iyer@nexbridgetech.example.com", "Human Resources", "Talent Acquisition Lead")
                    }),
                new DemoOrgSeed(
                    OrganizationName: "Meridian Financial Group",
                    OfficialEmail: "hr@meridianfg.example.com",
                    Website: "https://www.meridianfg.example.com",
                    Description: "A financial services firm offering wealth management and corporate lending.",
                    AdminFullName: "Karan Shah",
                    AdminEmail: "admin@meridianfg.example.com",
                    DepartmentNames: new[] { "Finance", "Operations" },
                    Employers: new[]
                    {
                        ("Neha Kulkarni", "neha.kulkarni@meridianfg.example.com", "Finance", "Finance Director"),
                        ("Vikram Rao", "vikram.rao@meridianfg.example.com", "Operations", "Operations Manager")
                    })
            };

            var existingOrganizations = await _organizationService.GetAllAsync(null);
            if (seeds.Any(seed => existingOrganizations.Any(o => o.Name == seed.OrganizationName)))
            {
                return new DemoOrganizationSeedResultDto
                {
                    OrganizationsCreated = 0,
                    DepartmentsCreated = 0,
                    EmployersCreated = 0,
                    Skipped = seeds.Length,
                    Message = "One or more demo organizations already exist; seeding was skipped. Safe to re-run once they've been removed."
                };
            }

            int organizationsCreated = 0, departmentsCreated = 0, employersCreated = 0;

            foreach (var seed in seeds)
            {
                // Goes through the real registration pipeline (proper password hashing, an atomic
                // User+Organization+OrganizationAdminProfile insert) rather than a raw SQL insert —
                // then immediately approved, since the point of this seed is a ready-to-demo
                // organization, not one still sitting in the Platform Admin's Pending queue.
                var registration = await _authService.RegisterOrganizationAsync(new RegisterOrganizationDto
                {
                    OrganizationName = seed.OrganizationName,
                    OfficialEmail = seed.OfficialEmail,
                    Website = seed.Website,
                    Description = seed.Description,
                    AdminFullName = seed.AdminFullName,
                    AdminEmail = seed.AdminEmail,
                    AdminPassword = demoPassword
                });
                var organizationId = registration.OrganizationId!.Value;
                await _organizationService.ApproveAsync(organizationId);
                organizationsCreated++;

                var departmentIdsByName = new Dictionary<string, int>();
                foreach (var departmentName in seed.DepartmentNames)
                {
                    var department = await _departmentService.CreateAsync(
                        organizationId, new CreateDepartmentDto { Name = departmentName });
                    departmentIdsByName[departmentName] = department.DepartmentId;
                    departmentsCreated++;
                }

                foreach (var employer in seed.Employers)
                {
                    await _employerService.CreateEmployerAsync(organizationId, new CreateEmployerDto
                    {
                        FullName = employer.FullName,
                        Email = employer.Email,
                        Password = demoPassword,
                        DepartmentId = departmentIdsByName[employer.DepartmentName],
                        Designation = employer.Designation
                    });
                    employersCreated++;
                }
            }

            return new DemoOrganizationSeedResultDto
            {
                OrganizationsCreated = organizationsCreated,
                DepartmentsCreated = departmentsCreated,
                EmployersCreated = employersCreated,
                Skipped = 0,
                Message = $"{organizationsCreated} demo organization(s), {departmentsCreated} department(s), and " +
                          $"{employersCreated} employer(s) created and approved. Every seeded account's password is " +
                          $"\"{demoPassword}\" — change it before using this in front of anyone."
            };
        }
    }
}
