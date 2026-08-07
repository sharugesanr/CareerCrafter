using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Common;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class JobEmbeddingService : IJobEmbeddingService
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly IJobListingRepository _jobRepo;
        private readonly ILogger<JobEmbeddingService> _logger;

        public JobEmbeddingService(IEmbeddingService embeddingService, IJobListingRepository jobRepo, ILogger<JobEmbeddingService> logger)
        {
            _embeddingService = embeddingService;
            _jobRepo = jobRepo;
            _logger = logger;
        }

        private static string BuildEmbeddingText(JobListing job)
        {
            var parts = new List<string> { job.Title, job.Description };

            if (!string.IsNullOrWhiteSpace(job.RequiredSkills))
                parts.Add("Required skills: " + job.RequiredSkills);

            return string.Join(". ", parts);
        }

        public async Task GenerateAndStoreEmbeddingAsync(JobListing job, CancellationToken cancellationToken = default)
        {
            var text = BuildEmbeddingText(job);
            var vector = await _embeddingService.GenerateEmbeddingAsync(text, cancellationToken);

            job.EmbeddingVector = EmbeddingVectorConverter.Serialize(vector);
            job.EmbeddingUpdatedAt = DateTime.UtcNow;

            await _jobRepo.UpdateAsync(job);
            await _jobRepo.SaveChangesAsync();
        }

        public async Task<JobEmbeddingBackfillResultDto> BackfillAllAsync(CancellationToken cancellationToken = default)
        {
            var jobs = await _jobRepo.GetAllAsync();

            int processed = 0, skipped = 0, failed = 0;

            foreach (var job in jobs)
            {
                if (!string.IsNullOrWhiteSpace(job.EmbeddingVector))
                {
                    skipped++;
                    continue;
                }

                try
                {
                    await GenerateAndStoreEmbeddingAsync(job, cancellationToken);
                    processed++;
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogWarning(ex, "Embedding backfill failed for Job {JobId}.", job.JobId);
                }
            }

            return new JobEmbeddingBackfillResultDto
            {
                Processed = processed,
                Skipped = skipped,
                Failed = failed,
                Message = $"{processed} job listing(s) embedded, {skipped} already embedded, {failed} failed."
            };
        }
    }
}
