using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using System;

namespace CareerCrafter.Services.Common
{
    /// <summary>
    /// Centralizes the "is this organization allowed to use org-scoped features right now" check
    /// shared by every Organization-Admin-facing service introduced from the Enterprise
    /// Architecture Refactor's Phase 4 onward (Employer management, Department management,
    /// EmployeeOrganization review) — avoids duplicating the same inline VerificationStatus
    /// comparison across EmployerService, DepartmentService, and EmployeeOrganizationService.
    /// Modeled on the existing EmbeddingVectorConverter precedent for small, stateless, widely
    /// reused service helpers living directly under CareerCrafter.Services/Common.
    /// </summary>
    public static class OrganizationAccessGuard
    {
        /// <summary>
        /// Throws <see cref="ValidationException"/> unless <paramref name="organization"/> is
        /// currently Approved. Every organization-scoped write (creating an Employer or a
        /// Department, reviewing an EmployeeOrganization request) must pass this first — Pending
        /// organizations haven't been vetted yet, and Rejected/Suspended ones have had their
        /// platform access deliberately revoked (see OrganizationService, Phase 3).
        /// </summary>
        public static void EnsureApproved(Organization organization)
        {
            if (organization == null)
                throw new ArgumentNullException(nameof(organization));

            if (!string.Equals(organization.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"'{organization.Name}' is not an Approved organization (currently {organization.VerificationStatus}). " +
                    "This action is unavailable until Platform Admin approval.");
            }
        }
    }
}
