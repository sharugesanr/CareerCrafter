using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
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
    public class JobListingService : IJobListingService
    {
        private readonly IJobListingRepository _jobRepo;
        private readonly IEmployerRepository _employerRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly IJobEmbeddingService _jobEmbeddingService;
        private readonly IMatchResultRepository _matchResultRepo;
        private readonly IMatchResultService _matchResultService;
        private readonly ILogger<JobListingService> _logger;

        public JobListingService(
            IJobListingRepository jobRepo,
            IEmployerRepository employerRepo,
            IJobSeekerRepository jobSeekerRepo,
            IJobEmbeddingService jobEmbeddingService,
            IMatchResultRepository matchResultRepo,
            IMatchResultService matchResultService,
            ILogger<JobListingService> logger)
        {
            _jobRepo = jobRepo;
            _employerRepo = employerRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _jobEmbeddingService = jobEmbeddingService;
            _matchResultRepo = matchResultRepo;
            _matchResultService = matchResultService;
            _logger = logger;
        }

        private static JobListingDto MapToDto(JobListing job)
        {
            return new JobListingDto
            {
                JobId = job.JobId,
                Title = job.Title,
                Description = job.Description,
                Location = job.Location,
                JobType = job.JobType,
                SalaryRange = job.SalaryRange,
                RequiredSkills = job.RequiredSkills,
                PostedAt = job.PostedAt,
                Deadline = job.Deadline,
                IsActive = job.IsActive,
                // Enterprise Architecture Refactor, Phase 5: company identity now reads from
                // Organization.Name, not the legacy EmployerProfile.CompanyName column (Phase 1's
                // doc comment on EmployerProfile.CompanyName flagged this as the intended
                // call-site migration once Phase 5 landed). Industry has no Organization
                // equivalent yet, so it still reads from EmployerProfile for now.
                CompanyName = job.EmployerProfile.Organization.Name,
                Industry = job.EmployerProfile.Industry,
                IsInternalOnly = job.IsInternalOnly
            };
        }

        public async Task<JobListingDto> CreateJobAsync(int userId, CreateJobListingDto dto)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            // Phase 9: a disabled Employer must not be able to post new jobs — their organization
            // admin disabled the account precisely to stop this, and the job would just be
            // invisible to job seekers anyway (see JobListingRepository.GetAllActiveAsync).
            if (!string.Equals(employer.Status, "Active", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedException(
                    "Your employer account has been disabled by your organization administrator. Please contact your organization for more information.");

            if (dto.Deadline.HasValue && dto.Deadline.Value.Date <= DateTime.Now.Date)
                throw new ValidationException("Deadline must be a future date.");

            var job = new JobListing
            {
                EmployerProfileId = employer.EmployerProfileId,
                // Enterprise Architecture Refactor, Phase 5: JobListings.OrganizationId is a
                // required (NOT NULL) column since Phase 1, but nothing set it on create until
                // now — every job posted since Phase 1 landed would have failed this insert with
                // a NOT NULL constraint violation. Denormalized straight from the owning
                // Employer's own OrganizationId, exactly as the JobListing.OrganizationId doc
                // comment describes.
                OrganizationId = employer.OrganizationId,
                Title = dto.Title,
                Description = dto.Description,
                Location = dto.Location,
                JobType = dto.JobType,
                SalaryRange = dto.SalaryRange,
                RequiredSkills = dto.RequiredSkills,
                PostedAt = DateTime.Now,
                Deadline = dto.Deadline,
                IsActive = true,
                IsInternalOnly = dto.IsInternalOnly
            };

            await _jobRepo.AddAsync(job);
            await _jobRepo.SaveChangesAsync();

            // Phase 5 / T39/T47: embed the new listing immediately so it's eligible for
            // semantic matching right away. Non-blocking on failure — the listing itself is
            // already saved; a missing embedding just means this job falls back to
            // keyword/location scoring only, until a later successful embed/backfill.
            try
            {
                await _jobEmbeddingService.GenerateAndStoreEmbeddingAsync(job);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Embedding generation failed for new job listing {JobId}.", job.JobId);
            }

            var saved = await _jobRepo.GetByIdAsync(job.JobId);
            return MapToDto(saved!);
        }

        public async Task<JobListingDto> UpdateJobAsync(int userId, int jobId, UpdateJobListingDto dto)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null)
                throw new NotFoundException("Job listing not found.");

            if (job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to update this job.");

            if (dto.Deadline.HasValue && dto.Deadline.Value.Date <= DateTime.Now.Date)
                throw new ValidationException("Deadline must be a future date.");

            job.Title = dto.Title;
            job.Description = dto.Description;
            job.Location = dto.Location;
            job.JobType = dto.JobType;
            job.SalaryRange = dto.SalaryRange;
            job.RequiredSkills = dto.RequiredSkills;
            job.Deadline = dto.Deadline;
            job.IsInternalOnly = dto.IsInternalOnly;

            await _jobRepo.UpdateAsync(job);
            await _jobRepo.SaveChangesAsync();

            // Phase 5 / T47: the listing's text changed, so its embedding and every previously
            // computed MatchResult for it are stale — regenerate the embedding and invalidate
            // stored matches so they recompute fresh the next time they're needed.
            try
            {
                await _jobEmbeddingService.GenerateAndStoreEmbeddingAsync(job);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Embedding regeneration failed for updated job listing {JobId}.", job.JobId);
            }

            await _matchResultRepo.DeleteByJobIdAsync(job.JobId);
            await _matchResultRepo.SaveChangesAsync();

            return MapToDto(job);
        }

        public async Task SoftDeleteJobAsync(int userId, int jobId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null)
                throw new NotFoundException("Job listing not found.");

            if (job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to delete this job.");

            job.IsActive = false;

            await _jobRepo.UpdateAsync(job);
            await _jobRepo.SaveChangesAsync();

            // Phase 5 / T47: an inactive listing shouldn't keep a stale match score/explanation
            // around — it'll recompute if the listing is ever reactivated.
            await _matchResultRepo.DeleteByJobIdAsync(job.JobId);
            await _matchResultRepo.SaveChangesAsync();
        }

        public async Task<JobListingDto?> GetJobByIdAsync(int jobId)
        {
            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null )
                return null;
            return MapToDto(job);
        }

        public async Task<PagedResultDto<JobListingDto>> SearchJobsAsync(JobSearchDto searchDto)
        {
            var jobs = await _jobRepo.GetAllActiveAsync();

            // Filtering
            if (!string.IsNullOrWhiteSpace(searchDto.Title))
                jobs = jobs.Where(j => j.Title.Contains(searchDto.Title, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!string.IsNullOrWhiteSpace(searchDto.Location))
                jobs = jobs.Where(j => j.Location != null && j.Location.Contains(searchDto.Location, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!string.IsNullOrWhiteSpace(searchDto.JobType))
                jobs = jobs.Where(j => j.JobType != null && j.JobType.Equals(searchDto.JobType, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!string.IsNullOrWhiteSpace(searchDto.CompanyName))
                // Phase 5: filter by Organization.Name, matching the CompanyName call-site
                // migration in MapToDto above — see that method's comment.
                jobs = jobs.Where(j => j.EmployerProfile.Organization.Name.Contains(searchDto.CompanyName, StringComparison.OrdinalIgnoreCase)).ToList();

            // Sorting
            jobs = searchDto.SortBy?.ToLower() == "oldest"
                ? jobs.OrderBy(j => j.PostedAt).ToList()
                : jobs.OrderByDescending(j => j.PostedAt).ToList();

            // Pagination
            var totalCount = jobs.Count;
            var totalPages = (int)Math.Ceiling((double)totalCount / searchDto.PageSize);
            var pagedItems = jobs
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .Select(j => MapToDto(j))
                .ToList();

            return new PagedResultDto<JobListingDto>
            {
                Items = pagedItems,
                TotalCount = totalCount,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalPages = totalPages
            };
        }

        public async Task<List<JobListingDto>> GetMyListingsAsync(int userId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var jobs = await _jobRepo.GetByEmployerProfileIdAsync(employer.EmployerProfileId);
            return jobs.Select(j => MapToDto(j)).ToList();
        }

        public async Task ReactivateJobAsync(int userId, int jobId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null)
                throw new NotFoundException("Job listing not found.");

            if (job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to reactivate this job.");

            // Phase 9: same posting block as CreateJobAsync — a disabled Employer shouldn't be
            // able to bring an old listing back either.
            if (!string.Equals(employer.Status, "Active", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedException(
                    "Your employer account has been disabled by your organization administrator. Please contact your organization for more information.");

            job.IsActive = true;

            await _jobRepo.UpdateAsync(job);
            await _jobRepo.SaveChangesAsync();
        }

        public async Task<List<JobListingDto>> GetRecommendedJobsAsync(int userId)
        {
            // Phase 5 / T43: the naive substring scorer that used to live here has been
            // replaced by IMatchResultService, which blends semantic (embedding) similarity,
            // explicit keyword overlap, and a location bonus (T41/T42). Signature and return
            // shape are unchanged, so nothing calling this method had to change.
            return await _matchResultService.GetRecommendedJobsWithScoresAsync(userId);
        }

        public async Task<MatchExplanationDto> GetMatchExplanationAsync(int userId, int jobId)
        {
            return await _matchResultService.ExplainMatchAsync(userId, jobId);
        }

        public async Task<List<JobListingDto>> GetInternalMobilityJobsAsync(int userId)
        {
            // Phase 7 / T53-T54: same scoring pipeline as GetRecommendedJobsAsync, restricted to
            // IsInternalOnly listings and gated on the caller being an internal employee.
            return await _matchResultService.GetInternalMobilityRecommendationsAsync(userId);
        }
    }
}
