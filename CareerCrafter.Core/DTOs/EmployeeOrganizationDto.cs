using System;
using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>Picker row — an Approved organization a Job Seeker may request to join (Enterprise Architecture Refactor, Phase 4).</summary>
    public class OrganizationPickerDto
    {
        public int OrganizationId { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Picker row — an Active Employer within a chosen organization, shown once the candidate has picked an organization.</summary>
    public class EmployerPickerDto
    {
        public int EmployerProfileId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string? DepartmentName { get; set; }

        public string? Designation { get; set; }
    }

    /// <summary>
    /// Request body for a Job Seeker submitting an internal-employee request. Names both the
    /// target Organization and a specific Employer within it, because
    /// <c>EmployeeOrganization.EmployerProfileId</c> is a required FK (see Models/EmployeeOrganization.cs) —
    /// use GET .../internal-mobility/organizations and .../employers to populate the two pickers first.
    /// </summary>
    public class SubmitEmployeeOrganizationRequestDto
    {
        [Required(ErrorMessage = "An organization must be selected.")]
        public int OrganizationId { get; set; }

        [Required(ErrorMessage = "An employer contact within the organization must be selected.")]
        public int EmployerProfileId { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }

    /// <summary>Request body for an Organization Admin approving a pending request.</summary>
    public class ReviewEmployeeOrganizationRequestDto
    {
        [MaxLength(50)]
        public string? EmployeeCode { get; set; }

        /// <summary>Optional — one of the caller's own organization's Departments (see IDepartmentService).</summary>
        public int? DepartmentId { get; set; }

        [MaxLength(500)]
        public string? AdminNotes { get; set; }
    }

    /// <summary>Request body for an Organization Admin rejecting a pending request — unlike approval, a reason is mandatory.</summary>
    public class RejectEmployeeOrganizationRequestDto
    {
        [Required(ErrorMessage = "A rejection reason is required.")]
        [MaxLength(500)]
        public string AdminNotes { get; set; } = null!;
    }

    /// <summary>
    /// Request body for an Organization Admin removing (revoking) a previously-Approved
    /// internal-employee membership (Enterprise Architecture Refactor, Phase 9) — a reason is
    /// mandatory, same as rejection, since this is an adverse action against the candidate.
    /// </summary>
    public class RemoveEmployeeOrganizationRequestDto
    {
        [Required(ErrorMessage = "A reason for removal is required.")]
        [MaxLength(500)]
        public string AdminNotes { get; set; } = null!;
    }

    /// <summary>Row shape for both the Job Seeker's own request history and the Organization Admin's review queue.</summary>
    public class EmployeeOrganizationSummaryDto
    {
        public int EmployeeOrganizationId { get; set; }

        public int JobSeekerProfileId { get; set; }

        public string JobSeekerFullName { get; set; } = string.Empty;

        public string JobSeekerEmail { get; set; } = string.Empty;

        public int OrganizationId { get; set; }

        public string OrganizationName { get; set; } = string.Empty;

        public int EmployerProfileId { get; set; }

        public string EmployerFullName { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }

        public string? DepartmentName { get; set; }

        /// <summary>"Pending" | "Approved" | "Rejected".</summary>
        public string Status { get; set; } = string.Empty;

        public string? EmployeeCode { get; set; }

        public DateTime? JoinedDate { get; set; }

        /// <summary>The candidate's own submission text.</summary>
        public string? Notes { get; set; }

        /// <summary>The Organization Admin's own approval/rejection remark.</summary>
        public string? AdminNotes { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
