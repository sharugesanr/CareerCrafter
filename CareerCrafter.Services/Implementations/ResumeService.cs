using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class ResumeService : IResumeService
    {
        private readonly IResumeRepository _resumeRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly IFileStorageService _fileStorage;

        private readonly IEmployerRepository _employerRepo;
        private readonly IApplicationRepository _applicationRepo;
        private readonly IResumeParsingService _resumeParsingService;
        private readonly ILogger<ResumeService> _logger;

        private static readonly string[] AllowedExtensions = { ".pdf", ".doc", ".docx" };
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

        public ResumeService(
            IResumeRepository resumeRepo,
            IJobSeekerRepository jobSeekerRepo,
            IFileStorageService fileStorage,
            IEmployerRepository employerReop,
            IApplicationRepository applicationRepo,
            IResumeParsingService resumeParsingService,
            ILogger<ResumeService> logger)
        {
            _resumeRepo = resumeRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _fileStorage = fileStorage;
            _employerRepo = employerReop;
            _applicationRepo = applicationRepo;
            _resumeParsingService = resumeParsingService;
            _logger = logger;
        }

        private static ResumeDto MapToDto(Resume resume)
        {
            return new ResumeDto
            {
                ResumeId = resume.ResumeId,
                FileName = resume.FileName,
                FilePath = resume.FilePath,
                UploadedAt = resume.UploadedAt
            };
        }

        public async Task<ResumeDto> UploadResumeAsync(int userId, IFormFile file)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var existingResumes = await _resumeRepo.GetActiveByJobSeekerProfileIdAsync(jobSeekerProfile.JobSeekerProfileId);
            if (existingResumes.Count >= 4)
                throw new ValidationException("Resume limit reached. You can store a maximum of 4 resumes. Please delete an existing resume before uploading a new one.");

            if (file == null || file.Length == 0)
                throw new ValidationException("Please select a file to upload.");

            if (file.Length > MaxFileSizeBytes)
                throw new ValidationException("File size exceeds 5MB limit.");


            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new ValidationException("Only PDF, DOC, and DOCX files are allowed.");


            // "resumes/{uniqueFileName}" is a storage-relative key, not a filesystem path — it
            // resolves under wwwroot for the Local provider and as a blob name for AzureBlob,
            // so the same value is safe to persist regardless of which provider is active.
            var uniqueFileName = $"{userId}_{DateTime.Now:yyyyMMddHHmmss}_{Path.GetFileName(file.FileName)}";
            var storagePath = $"resumes/{uniqueFileName}";

            // Buffered once into memory (files are capped at 5MB above) so the same bytes can
            // back both the storage write and the AI text-extraction pass below, without
            // re-reading the original IFormFile stream (which cannot be rewound after disposal).
            byte[] fileBytes;
            using (var buffer = new MemoryStream())
            {
                await file.CopyToAsync(buffer);
                fileBytes = buffer.ToArray();
            }

            using (var uploadStream = new MemoryStream(fileBytes))
            {
                await _fileStorage.SaveAsync(storagePath, uploadStream);
            }

            var resume = new Resume
            {
                JobSeekerProfileId = jobSeekerProfile.JobSeekerProfileId,
                FileName = file.FileName,
                FilePath = storagePath,
                UploadedAt = DateTime.Now,
                IsActive = true
            };

            await _resumeRepo.AddAsync(resume);
            await _resumeRepo.SaveChangesAsync();

            // AI Resume Understanding (Phase 4 / T33): parse the resume and populate the
            // candidate's skill profile immediately after upload. Deliberately non-blocking on
            // failure — the resume upload has already succeeded and must not depend on the AI
            // provider's availability, so any parsing error is logged as a warning only.
            try
            {
                await _resumeParsingService.ProcessResumeAsync(
                    resume.ResumeId, jobSeekerProfile.JobSeekerProfileId, fileBytes, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "AI resume parsing failed for resume {ResumeId}; the upload itself succeeded and is unaffected.",
                    resume.ResumeId);
            }

            return MapToDto(resume);
        }

        public async Task<List<ResumeDto>> GetMyResumesAsync(int userId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var resumes = await _resumeRepo.GetActiveByJobSeekerProfileIdAsync(jobSeekerProfile.JobSeekerProfileId);
            return resumes.Select(r => MapToDto(r)).ToList();
        }

        public async Task<ResumeDto> GetResumeByIdAsync(int userId, int resumeId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var resume = await _resumeRepo.GetByIdAsync(resumeId);
            if (resume == null || resume.IsActive == false)
                throw new NotFoundException("Resume not found.");

            if (resume.JobSeekerProfileId != jobSeekerProfile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to view this resume.");

            return MapToDto(resume);
        }

        public async Task DeleteResumeAsync(int userId, int resumeId)
        {
            var jobSeekerProfile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (jobSeekerProfile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var resume = await _resumeRepo.GetByIdAsync(resumeId);
            if (resume == null || resume.IsActive == false)
                throw new NotFoundException("Resume not found.");

            if (resume.JobSeekerProfileId != jobSeekerProfile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to delete this resume.");

            resume.IsActive = false;

            await _resumeRepo.UpdateAsync(resume);
            await _resumeRepo.SaveChangesAsync();
        }

        private async Task<(byte[] FileBytes, string FileName)> ReadResumeFileAsync(Resume resume)
        {
            if (!await _fileStorage.ExistsAsync(resume.FilePath))
                throw new NotFoundException("Resume file not found in storage.");

            var bytes = await _fileStorage.ReadAllBytesAsync(resume.FilePath);
            return (bytes, resume.FileName);
        }

        public async Task<(byte[] FileBytes, string FileName)> DownloadResumeForJobSeekerAsync(int userId, int resumeId)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null) throw new NotFoundException("Job seeker profile not found.");

            var resume = await _resumeRepo.GetByIdAsync(resumeId);
            if (resume == null || resume.IsActive == false) throw new NotFoundException("Resume not found.");
            if (resume.JobSeekerProfileId != profile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to download this resume.");

            return await ReadResumeFileAsync(resume);
        }

        public async Task<(byte[] FileBytes, string FileName)> DownloadResumeForEmployerAsync(int userId, int resumeId)
        {
            var employer = await _employerRepo.GetByUserIdAsync(userId);
            if (employer == null) throw new NotFoundException("Employer profile not found.");

            var resume = await _resumeRepo.GetByIdAsync(resumeId);
            if (resume == null) throw new NotFoundException("Resume not found.");

            var hasAccess = await _applicationRepo.ExistsForResumeAndEmployerAsync(resumeId, employer.EmployerProfileId);
            if (!hasAccess) throw new UnauthorizedException("You are not authorized to download this resume.");

            return await ReadResumeFileAsync(resume);
        }
    }
}
