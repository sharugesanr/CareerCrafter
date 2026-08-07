using System;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// Profile-extension row (mirrors <see cref="EmployerProfile"/>/<see cref="JobSeekerProfile"/>)
    /// that marks a <see cref="User"/> (Role = "OrganizationAdmin") as the administrator of exactly
    /// one <see cref="Organization"/>. Created for the user who registered the organization; becomes
    /// active once a Platform Admin approves that organization. There is no public registration path
    /// for this role — it only ever exists as the by-product of an organization registration.
    /// </summary>
    public class OrganizationAdminProfile
    {
        public int OrganizationAdminProfileId { get; set; }

        public int UserId { get; set; }

        public int OrganizationId { get; set; }

        public DateTime? CreatedAt { get; set; }

        public virtual User User { get; set; } = null!;

        public virtual Organization Organization { get; set; } = null!;
    }
}
