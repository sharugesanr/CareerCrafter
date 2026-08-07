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

        public string? Department { get; set; }

        /// <summary>
        /// "Pending" | "Approved" | "Rejected". Set by the Organization Admin.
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

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public virtual JobSeekerProfile JobSeekerProfile { get; set; } = null!;

        public virtual Organization Organization { get; set; } = null!;

        public virtual EmployerProfile EmployerProfile { get; set; } = null!;
    }
}
