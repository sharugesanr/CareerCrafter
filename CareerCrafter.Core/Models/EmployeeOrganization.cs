using System;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// The relationship that makes a Job Seeker an Internal Employee of an Organization.
    /// This is deliberately a first-class entity with its own approval workflow — NOT a boolean
    /// flag on <see cref="JobSeekerProfile"/> — because internal-employee status is scoped to a
    /// single organization, must be requested and approved by that organization's Organization
    /// Admin, and needs its own audit trail (who requested it, when, under which employer, with
    /// what status history).
    ///
    /// A candidate submits a request (Status = "Pending") after being hired by an
    /// <see cref="EmployerProfile"/> belonging to <see cref="Organization"/>. The Organization
    /// Admin of that organization approves or rejects it. A filtered unique index on
    /// (<see cref="JobSeekerProfileId"/>, Status = "Approved") — configured in AppDbContext —
    /// enforces the business rule that a Job Seeker can hold at most ONE approved internal-employee
    /// membership at a time, while still allowing multiple historical Pending/Rejected rows across
    /// different organizations.
    /// </summary>
    public class EmployeeOrganization
    {
        public int EmployeeOrganizationId { get; set; }

        public int JobSeekerProfileId { get; set; }

        public int OrganizationId { get; set; }

        /// <summary>
        /// The Employer (within <see cref="Organization"/>) that hired this candidate and whose
        /// hiring decision is the basis for this internal-employee request.
        /// </summary>
        public int EmployerProfileId { get; set; }

        /// <summary>
        /// Legacy free-text department name. Superseded by <see cref="DepartmentId"/>/
        /// <see cref="AssignedDepartment"/> below (Enterprise Architecture Refactor, Phase 4).
        /// Retained only for data recorded before Phase 4 — do not set this for new requests.
        /// </summary>
        public string? Department { get; set; }

        /// <summary>
        /// FK to <see cref="Models.Department"/> (Enterprise Architecture Refactor, Phase 4).
        /// Nullable at request time; an Organization Admin may set it when approving the request.
        /// </summary>
        public int? DepartmentId { get; set; }

        /// <summary>
        /// "Pending" | "Approved" | "Rejected" | "Removed". Set by the Organization Admin.
        /// "Removed" (Enterprise Architecture Refactor, Phase 9) is a terminal state applied to a
        /// previously-Approved membership when the Organization Admin revokes internal-employee
        /// status — distinct from "Rejected", which only ever applies to a Pending request that
        /// was never approved in the first place. Removing clears the filtered-unique-index slot
        /// (see class doc above), so the candidate can be approved as an internal employee
        /// elsewhere afterward.
        /// </summary>
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// Internal employee identifier assigned by the organization. Optional at request time.
        /// </summary>
        public string? EmployeeCode { get; set; }

        public DateTime? JoinedDate { get; set; }

        /// <summary>
        /// Free-text notes supplied by the candidate when submitting the request.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// The Organization Admin's own remark recorded when approving or rejecting this request
        /// (Enterprise Architecture Refactor, Phase 4) — deliberately a separate field from
        /// <see cref="Notes"/>, which belongs to the candidate's own submission and must never be
        /// overwritten by the reviewer.
        /// </summary>
        public string? AdminNotes { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public virtual JobSeekerProfile JobSeekerProfile { get; set; } = null!;

        public virtual Organization Organization { get; set; } = null!;

        public virtual EmployerProfile EmployerProfile { get; set; } = null!;

        /// <summary>The <see cref="Models.Department"/> this internal-employee record is assigned to, if any. See <see cref="DepartmentId"/>.</summary>
        public virtual Department? AssignedDepartment { get; set; }
    }
}
