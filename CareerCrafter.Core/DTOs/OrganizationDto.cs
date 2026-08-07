using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// Row shape for the Platform Admin organization list (Enterprise Architecture Refactor,
    /// Phase 3 / GET /api/v1/organizations). Deliberately lean — counts only, no nested
    /// collections — since this powers a list view that may show every organization on the
    /// platform. Use <see cref="OrganizationDetailDto"/> for the single-organization view.
    /// </summary>
    public class OrganizationSummaryDto
    {
        public int OrganizationId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string OfficialEmail { get; set; } = string.Empty;

        public string? Website { get; set; }

        /// <summary>"Pending" | "Approved" | "Rejected" | "Suspended".</summary>
        public string VerificationStatus { get; set; } = string.Empty;

        public DateTime? CreatedAt { get; set; }

        /// <summary>Full name of the user who registered this organization (its Organization Admin).</summary>
        public string? AdminFullName { get; set; }

        /// <summary>Login email of this organization's Organization Admin.</summary>
        public string? AdminEmail { get; set; }

        public int EmployerCount { get; set; }

        /// <summary>Job Seekers with an Approved <see cref="Models.EmployeeOrganization"/> row for this organization.</summary>
        public int ApprovedEmployeeCount { get; set; }

        public int ActiveJobCount { get; set; }
    }

    /// <summary>
    /// Full detail shape for a single organization (GET /api/v1/organizations/{id}), and the
    /// response returned by every verify/reject/suspend/reactivate action so the caller sees the
    /// resulting state without a second round-trip.
    /// </summary>
    public class OrganizationDetailDto : OrganizationSummaryDto
    {
        public string? LogoUrl { get; set; }

        public string? Description { get; set; }

        /// <summary>
        /// Reason recorded for the most recent Rejected or Suspended decision. Null once the
        /// organization is Approved again. See <see cref="Models.Organization.RejectionReason"/>.
        /// </summary>
        public string? RejectionReason { get; set; }

        public DateTime? VerifiedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>Request body for PATCH /api/v1/organizations/{id}/reject.</summary>
    public class RejectOrganizationDto
    {
        [Required(ErrorMessage = "A rejection reason is required.")]
        [MaxLength(500)]
        public string Reason { get; set; } = null!;
    }

    /// <summary>Request body for PATCH /api/v1/organizations/{id}/suspend.</summary>
    public class SuspendOrganizationDto
    {
        [Required(ErrorMessage = "A suspension reason is required.")]
        [MaxLength(500)]
        public string Reason { get; set; } = null!;
    }

    /// <summary>
    /// Platform-wide organization analytics (GET /api/v1/organizations/analytics) — how many
    /// organizations are in each verification state, and how much of the platform's Employer/
    /// job-listing/internal-employee activity sits under currently Approved organizations.
    /// </summary>
    public class OrganizationAnalyticsDto
    {
        public int TotalOrganizations { get; set; }

        public int PendingCount { get; set; }

        public int ApprovedCount { get; set; }

        public int RejectedCount { get; set; }

        public int SuspendedCount { get; set; }

        /// <summary>Sum of EmployerProfiles across all currently Approved organizations.</summary>
        public int TotalApprovedEmployers { get; set; }

        /// <summary>Sum of active job listings across all currently Approved organizations.</summary>
        public int TotalActiveJobListings { get; set; }

        /// <summary>Sum of Approved EmployeeOrganization rows across all currently Approved organizations.</summary>
        public int TotalApprovedInternalEmployees { get; set; }
    }
}
