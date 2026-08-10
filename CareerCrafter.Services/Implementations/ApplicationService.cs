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
    public class ApplicationService : IApplicationService
    {
        private readonly IApplicationRepository _applicationRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly IJobListingRepository _jobListingRepo;
        private readonly IEmployerRepository _employerRepo;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notificationService;
        private readonly IMatchResultService _matchResultService;
        private readonly IEmployeeOrganizationService _employeeOrganizationService;
        private readonly ILogger<ApplicationService> _logger;

        public ApplicationService(
            IApplicationRepository applicationRepo,
            IJobSeekerRepository jobSeekerRepo,
            IJobListingRepository jobListingRepo,
            IEmployerRepository employerRepo,
            IEmailService emailService,
            INotificationService notificationService,
            IMatchResultService matchResultService,
            IEmployeeOrganizationService employeeOrganizationService,
            ILogger<ApplicationService> logger)
        {
            _applicationRepo = applicationRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _jobListingRepo = jobListingRepo;
            _employerRepo = employerRepo;
            _emailService = emailService;
            _notificationService = notificationService;
            _matchResultService = matchResultService;
            _employeeOrganizationService = employeeOrganizationService;
            _logger = logger;
        }
        private static ApplicationDto MapToApplicationDto(Application application)
        {
            return new ApplicationDto
            {
                ApplicationId = application.ApplicationId,
                JobId = application.JobId,
                JobTitle = application.Job.Title,
                // Enterprise Architecture Refactor, Phase 5: company identity now reads from
                // Organization.Name, not the legacy EmployerProfile.CompanyName column — see
                // JobListingService.MapToDto for the same migration and its rationale.
                CompanyName = application.Job.EmployerProfile.Organization.Name,
                Status = application.Status,
                AppliedAt = application.AppliedAt,
                CoverNote = application.CoverNote,
                ResumeId = application.ResumeId,
                MatchScore = application.MatchScore,
                MatchExplanationSummary = application.MatchResult?.ExplanationSummary,
                // Phase 9: mirrors the same Employer-Active/Organization-Approved visibility rule
                // JobListingRepository.GetAllActiveAsync uses for search/recommendations — an
                // application whose job would no longer show up there is flagged here so My
                // Applications can tell the candidate it's no longer available.
                IsJobActive = application.Job.IsActive == true
                    && string.Equals(application.Job.EmployerProfile.Status, "Active", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(application.Job.EmployerProfile.Organization.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase)
            };
        }

        private static ApplicantDto MapToApplicantDto(Application application)
        {
            return new ApplicantDto
            {
                ApplicationId = application.ApplicationId,
                JobSeekerName = application.JobSeekerProfile.User.FullName,
                JobSeekerEmail = application.JobSeekerProfile.User.Email,
                Status = application.Status,
                AppliedAt = application.AppliedAt,
                CoverNote = application.CoverNote,
                ResumeId = application.ResumeId,
                ResumeFileName = application.Resume.FileName,
                MatchScore = application.MatchScore,
                MatchExplanationSummary = application.MatchResult?.ExplanationSummary
            };
        }

        public async Task<ApplicationDto> ApplyAsync(int userId, CreateApplicationDto dto)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            if (string.IsNullOrWhiteSpace(jobSeekerProfile.PhoneNumber) ||
                    string.IsNullOrWhiteSpace(jobSeekerProfile.Location) ||
                    string.IsNullOrWhiteSpace(jobSeekerProfile.Skills) ||
                    jobSeekerProfile.Educations.Count == 0)
            {
                throw new ValidationException("Please complete your profile (phone number, location, skills) and add at least one education record before applying to jobs.");
            }

            var job = await _jobListingRepo.GetByIdAsync(dto.JobId);
            if (job == null || job.IsActive == false)
                throw new NotFoundException("Job listing not found or is no longer active.");

            var resume = jobSeekerProfile.Resumes
                .FirstOrDefault(r => r.ResumeId == dto.ResumeId);
            if (resume == null)
                throw new NotFoundException("Resume not found. Please upload a resume before applying.");

            var existing = await _applicationRepo.GetByJobAndJobSeekerAsync(dto.JobId, jobSeekerProfile.JobSeekerProfileId);
            if (existing != null)
                throw new DuplicateException("You have already applied for this job.");

            var application = new Application
            {
                JobId = dto.JobId,
                JobSeekerProfileId = jobSeekerProfile.JobSeekerProfileId,
                ResumeId = dto.ResumeId,
                CoverNote = dto.CoverNote,
                Status = "Applied",
                AppliedAt = DateTime.Now
            };

            await _applicationRepo.AddAsync(application);
            await _applicationRepo.SaveChangesAsync();

            // Phase 5 / T45: snapshot a match score against this application at submission
            // time. Non-blocking on failure — the application itself is already submitted
            // successfully; a missing score just means MatchScore stays null until the
            // candidate/employer next views a scored list or explanation.
            try
            {
                var matchResult = await _matchResultService.ComputeAndPersistScoreAsync(job, jobSeekerProfile);
                application.MatchScore = matchResult.OverallScore;
                application.MatchResultId = matchResult.MatchResultId;

                await _applicationRepo.UpdateAsync(application);
                await _applicationRepo.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Match score computation failed for Application {ApplicationId}.", application.ApplicationId);
            }

            var saved = await _applicationRepo.GetByIdAsync(application.ApplicationId);
            return MapToApplicationDto(saved!);
        }

        public async Task<List<ApplicationDto>> GetMyApplicationsAsync(int userId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var applications = await _applicationRepo.GetByJobSeekerProfileIdAsync(jobSeekerProfile.JobSeekerProfileId);
            return applications.Select(a => MapToApplicationDto(a)).ToList();
        }

        public async Task<ApplicationDto> GetApplicationByIdAsync(int userId, int applicationId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var application = await _applicationRepo.GetByIdAsync(applicationId);
            if (application == null)
                throw new NotFoundException("Application not found.");

            if (application.JobSeekerProfileId != jobSeekerProfile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to view applications for this job.");

            return MapToApplicationDto(application);
        }

        public async Task WithdrawApplicationAsync(int userId, int applicationId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var application = await _applicationRepo.GetByIdAsync(applicationId);
            if (application == null)
                throw new NotFoundException("Application not found.");

            if (application.JobSeekerProfileId != jobSeekerProfile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to withdraw this application.");

            if (application.Status == "Withdrawn")
                throw new ValidationException("You have already Withdrawed this Application.");

            if (application.Status != "Applied")
                throw new ValidationException("Cannot withdraw application after it has been reviewed.");

            application.Status = "Withdrawn";

            await _applicationRepo.UpdateAsync(application);
            await _applicationRepo.SaveChangesAsync();
        }

        public async Task<List<ApplicantDto>> GetApplicantsByJobAsync(int userId, int jobId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var job = await _jobListingRepo.GetByIdAsync(jobId);
            if (job == null)
                throw new NotFoundException("Job listing not found.");

            if (job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to view applications for this job.");



            var applications = await _applicationRepo.GetByJobIdAsync(jobId);
            return applications.Select(a => MapToApplicantDto(a)).ToList();
        }

        public async Task<ApplicantDto> UpdateApplicationStatusAsync(int userId, int applicationId, UpdateApplicationStatusDto dto)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var application = await _applicationRepo.GetByIdAsync(applicationId);
            if (application == null)
                throw new NotFoundException("Application not found.");

            if (application.Job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to update this application.");

            if (application.Status == "Withdrawn")
                throw new ValidationException("Cannot update status of a withdrawn application.");

            if (application.Status == "Rejected")
                throw new ValidationException("Cannot update status of a rejected application.");

            // Enterprise Architecture Refactor, Phase 5: Hired is terminal, same as Withdrawn/
            // Rejected above — once a candidate is hired for this job, the decision (and the
            // internal-employee record it creates below) shouldn't be silently overwritten by a
            // later status edit.
            if (application.Status == "Hired")
                throw new ValidationException("Cannot update status of a hired application.");

            var validStatuses = new[] { "Applied", "Reviewed", "Shortlisted", "Hired", "Rejected" };
            if (!validStatuses.Contains(dto.Status))
                throw new ValidationException("Invalid status. Valid values: Applied, Reviewed, Shortlisted, Hired, Rejected.");

            application.Status = dto.Status;

            await _applicationRepo.UpdateAsync(application);
            await _applicationRepo.SaveChangesAsync();

            try
            {
                var jobSeekerEmail = application.JobSeekerProfile.User.Email;
                var jobSeekerUserId = application.JobSeekerProfile.UserId;
                var jobTitle = application.Job.Title;

                await _emailService.SendEmailAsync(
                    jobSeekerEmail,
                    "Application Status Update - CareerCrafter",
                    $"Hi,\n\nYour application for '{jobTitle}' has been updated to: {dto.Status}.\n\nLogin to CareerCrafter to view more details.\n\n- CareerCrafter Team");

                await _notificationService.CreateNotificationAsync(jobSeekerUserId, $"Your application for '{jobTitle}' is now {dto.Status}.");
            }
            catch (Exception)
            {
                // Email/notification failure should not break status update
            }

            // Enterprise Architecture Refactor, Phase 5 — hiring-flow trigger: being Hired makes
            // a candidate an internal employee of the hiring Employer's Organization. Delegates
            // to EmployeeOrganizationService.CreateFromHireAsync rather than duplicating the
            // EmployeeOrganization creation/approval logic already living there for the
            // self-service Internal Mobility request flow (Phase 4). Non-blocking, same pattern
            // as the email/notification call above: a failure here must never mask or roll back
            // the hiring decision that already committed.
            if (dto.Status == "Hired")
            {
                try
                {
                    await _employeeOrganizationService.CreateFromHireAsync(
                        application.JobSeekerProfileId,
                        application.Job.EmployerProfileId,
                        application.ApplicationId,
                        application.Job.Title);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Failed to create/approve an internal-employee record for Application {ApplicationId} after hiring.",
                        application.ApplicationId);
                }
            }

            return MapToApplicantDto(application);
        }

        public async Task<CandidateProfileDto> GetCandidateProfileAsync(int userId, int applicationId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var application = await _applicationRepo.GetByIdAsync(applicationId);
            if (application == null)
                throw new NotFoundException("Application not found.");

            if (application.Job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to view this candidate's profile.");

            var jobSeekerUserId = application.JobSeekerProfile.UserId;
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(jobSeekerUserId);

            return new CandidateProfileDto
            {
                FullName = profile!.User.FullName,
                Email = profile.User.Email,
                PhoneNumber = profile.PhoneNumber,
                Location = profile.Location,
                Summary = profile.Summary,
                Skills = profile.Skills,
                Educations = profile.Educations.Select(e => new CandidateEducationDto
                {
                    Degree = e.Degree,
                    Institution = e.Institution,
                    YearOfPassing = e.YearOfPassing
                }).ToList(),
                Experiences = profile.Experiences.Select(e => new CandidateExperienceDto
                {
                    JobTitle = e.JobTitle,
                    Company = e.Company,
                    Duration = e.Duration,
                    Description = e.Description
                }).ToList(),
                ResumeId = application.ResumeId,
                ResumeFileName = application.Resume.FileName,
                ResumeUploadedAt = application.Resume.UploadedAt
            };
        }

        public async Task<MatchExplanationDto> GetApplicationMatchExplanationAsync(int userId, int applicationId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null)
                throw new NotFoundException("Employer profile not found.");

            var application = await _applicationRepo.GetByIdAsync(applicationId);
            if (application == null)
                throw new NotFoundException("Application not found.");

            if (application.Job.EmployerProfileId != employer.EmployerProfileId)
                throw new UnauthorizedException("You are not authorized to view this application's match details.");

            return await _matchResultService.ExplainMatchForApplicationAsync(application.Job, application.JobSeekerProfile);
        }
    }
}
