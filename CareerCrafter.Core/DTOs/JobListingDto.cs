using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Core.DTOs
{
    public class JobListingDto
    {
        public int JobId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Location { get; set; }
        public string? JobType { get; set; }
        public string? SalaryRange { get; set; }
        public string? RequiredSkills { get; set; }
        public DateTime? PostedAt { get; set; }
        public DateTime? Deadline { get; set; }
        public bool? IsActive { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Industry { get; set; }

        /// <summary>
        /// Populated only by recommendation/matching endpoints (Phase 5) — null for plain
        /// search/create/update/my-listings results, where no candidate context exists.
        /// </summary>
        public decimal? MatchScore { get; set; }

        /// <summary>Populated only alongside MatchScore when a full explanation has been generated.</summary>
        public string? MatchExplanationSummary { get; set; }

        /// <summary>
        /// True when this listing is scoped to internal employees only (Phase 7 Internal
        /// Mobility / T53-T54) — hidden from the public search/recommendation pool.
        /// </summary>
        public bool? IsInternalOnly { get; set; }
    }

    public class CreateJobListingDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Location { get; set; }

        [MaxLength(50)]
        public string? JobType { get; set; }

        [MaxLength(100)]
        public string? SalaryRange { get; set; }

        public string? RequiredSkills { get; set; }

        public DateTime? Deadline { get; set; }

        /// <summary>Phase 7 / T53-T54: mark this listing visible only to internal employees via Internal Mobility.</summary>
        public bool IsInternalOnly { get; set; }
    }

    public class UpdateJobListingDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Location { get; set; }

        [MaxLength(50)]
        public string? JobType { get; set; }

        [MaxLength(100)]
        public string? SalaryRange { get; set; }

        public string? RequiredSkills { get; set; }

        public DateTime? Deadline { get; set; }

        /// <summary>Phase 7 / T53-T54: mark this listing visible only to internal employees via Internal Mobility.</summary>
        public bool IsInternalOnly { get; set; }
    }

    public class JobSearchDto
    {
        public string? Title { get; set; }
        public string? Location { get; set; }
        public string? JobType { get; set; }
        public string? CompanyName { get; set; }
        public string? SortBy { get; set; }        // "newest" or "oldest"
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }
}