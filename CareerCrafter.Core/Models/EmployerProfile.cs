using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{

    public class EmployerProfile
    {
        public int EmployerProfileId { get; set; }

        public int UserId { get; set; }

        /// <summary>
        /// The Organization this Employer belongs to. Every Employer is created BY an
        /// Organization Admin, for exactly one Organization — there is no public Employer
        /// registration. Required (see the Enterprise Architecture Refactor, Phase 1).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Department within the organization this employer operates in (e.g. "Engineering",
        /// "Talent Acquisition"). Optional, set by the Organization Admin at creation time.
        /// </summary>
        public string? Department { get; set; }

        /// <summary>
        /// Job title/designation of this employer within the organization (e.g. "Senior Recruiter").
        /// </summary>
        public string? Designation { get; set; }

        /// <summary>
        /// "Active" | "Disabled". An Organization Admin can disable an Employer account without
        /// deleting it (preserving job/application history). Defaults to "Active".
        /// </summary>
        public string Status { get; set; } = "Active";

        /// <summary>
        /// Legacy company-identity fields retained from the pre-Organization design. Once every
        /// call site reads company identity from <see cref="Organization"/> instead, these will
        /// be removed in a later cleanup phase. Do not use these for new code — use
        /// <see cref="Organization"/>.Name/Website/Description instead.
        /// </summary>
        public string CompanyName { get; set; } = null!;

        public string? Industry { get; set; }

        public string? Website { get; set; }

        public string? Location { get; set; }

        public string? Description { get; set; }

        public virtual Organization Organization { get; set; } = null!;

        public virtual ICollection<JobListing> JobListings { get; set; } = new List<JobListing>();

        public virtual ICollection<EmployeeOrganization> EmployeeOrganizations { get; set; } = new List<EmployeeOrganization>();

        public virtual User User { get; set; } = null!;
    }
}