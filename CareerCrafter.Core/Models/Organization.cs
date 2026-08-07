using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// Represents a real-world company/enterprise on the platform (e.g. Google, Microsoft,
    /// Infosys, Hexaware). Every Employer and every internal-employee relationship is scoped
    /// to exactly one Organization. An Organization must be verified by a Platform Admin
    /// (<see cref="VerificationStatus"/> = "Approved") before any of its Employers can post
    /// jobs, manage applicants, or its Organization Admin can manage employees.
    /// </summary>
    public class Organization
    {
        public int OrganizationId { get; set; }

        public string Name { get; set; } = null!;

        public string? Website { get; set; }

        public string OfficialEmail { get; set; } = null!;

        /// <summary>
        /// Blob Storage URL of the organization's logo. Null until uploaded.
        /// </summary>
        public string? LogoUrl { get; set; }

        public string? Description { get; set; }

        /// <summary>
        /// "Pending" (awaiting Platform Admin review) | "Approved" | "Rejected" | "Suspended".
        /// Only a Platform Admin may transition this value. Every organization-scoped feature
        /// (Employer creation, job posting, employee management, analytics, Internal Mobility)
        /// is gated on this being "Approved".
        /// </summary>
        public string VerificationStatus { get; set; } = "Pending";

        /// <summary>
        /// Reason for the most recent Rejected or Suspended decision (Enterprise Architecture
        /// Refactor, Phase 3: <c>OrganizationService.RejectAsync</c>/<c>SuspendAsync</c> both
        /// populate this from their respective request DTOs). Cleared back to null whenever the
        /// organization becomes Approved again (via ApproveAsync or ReactivateAsync).
        /// </summary>
        public string? RejectionReason { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Timestamp of the most recent Platform Admin verification decision (Approved/Rejected/Suspended).
        /// </summary>
        public DateTime? VerifiedAt { get; set; }

        /// <summary>
        /// The single Organization Admin account for this organization — the user who
        /// registered it, promoted to Organization Admin once Platform Admin approves it.
        /// </summary>
        public virtual OrganizationAdminProfile? OrganizationAdminProfile { get; set; }

        public virtual ICollection<EmployerProfile> EmployerProfiles { get; set; } = new List<EmployerProfile>();

        public virtual ICollection<JobListing> JobListings { get; set; } = new List<JobListing>();

        public virtual ICollection<EmployeeOrganization> EmployeeOrganizations { get; set; } = new List<EmployeeOrganization>();

        /// <summary>This organization's Department catalog (Enterprise Architecture Refactor, Phase 4).</summary>
        public virtual ICollection<Department> Departments { get; set; } = new List<Department>();
    }
}
