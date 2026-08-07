using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Core.DTOs
{
    public class AuthResponseDto
    {
        public string Token { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Role { get; set; } = null!;
        public int UserId { get; set; }

        /// <summary>
        /// Populated for Employer and OrganizationAdmin logins/registrations only (null for
        /// JobSeeker/PlatformAdmin) — lets the frontend route an Organization Admin straight to
        /// the pending-verification page, or an Employer to their organization's context, without
        /// a second round-trip. Mirrors the "OrganizationId" claim embedded in the JWT itself.
        /// </summary>
        public int? OrganizationId { get; set; }

        /// <summary>
        /// The organization's current Organization.VerificationStatus ("Pending"/"Approved"/
        /// "Rejected"/"Suspended") at the moment this token was issued. Null when
        /// <see cref="OrganizationId"/> is null.
        /// </summary>
        public string? OrganizationVerificationStatus { get; set; }
    }
}
