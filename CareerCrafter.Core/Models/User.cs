using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{

    public class User
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string PasswordHash { get; set; } = null!;

        /// <summary>
        /// Current values: "Admin", "Employer", "JobSeeker". The Enterprise Architecture Refactor
        /// introduces "PlatformAdmin" (renaming "Admin"), "OrganizationAdmin", and keeps "Employer"/
        /// "JobSeeker" — that rename lands in the Authorization phase together with every
        /// [Authorize(Roles = ...)] attribute it affects, so it is NOT changed here in Phase 1.
        /// </summary>
        public string Role { get; set; } = null!;

        public DateTime? CreatedAt { get; set; }

        public virtual EmployerProfile? EmployerProfile { get; set; }

        public virtual JobSeekerProfile? JobSeekerProfile { get; set; }

        /// <summary>
        /// Set only for the user who registered an Organization, once that organization is
        /// approved and this user becomes its Organization Admin. Null for every other role.
        /// </summary>
        public virtual OrganizationAdminProfile? OrganizationAdminProfile { get; set; }

        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

        public virtual ICollection<PasswordResetOtp> PasswordResetOtps { get; set; } = new List<PasswordResetOtp>();

        public virtual ICollection<ChatSession> ChatSessions { get; set; } = new List<ChatSession>();
    }
}