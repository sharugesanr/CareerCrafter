using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// A department within an Organization (e.g. "Engineering", "Talent Acquisition"). Introduced
    /// in the Enterprise Architecture Refactor, Phase 4, to replace the free-text Department
    /// strings previously duplicated on <see cref="EmployerProfile"/> and
    /// <see cref="EmployeeOrganization"/> with a proper per-organization catalog an Organization
    /// Admin curates. Scoped to exactly one <see cref="Organization"/> — the
    /// (OrganizationId, Name) pair is unique (see AppDbContext.OnModelCreating).
    /// </summary>
    public class Department
    {
        public int DepartmentId { get; set; }

        public int OrganizationId { get; set; }

        public string Name { get; set; } = null!;

        public DateTime? CreatedAt { get; set; }

        public virtual Organization Organization { get; set; } = null!;

        public virtual ICollection<EmployerProfile> EmployerProfiles { get; set; } = new List<EmployerProfile>();

        public virtual ICollection<EmployeeOrganization> EmployeeOrganizations { get; set; } = new List<EmployeeOrganization>();
    }
}
