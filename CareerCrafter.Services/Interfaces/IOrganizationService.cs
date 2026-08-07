using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Platform Admin's organization management surface (Enterprise Architecture Refactor,
    /// Phase 3): list/inspect every organization on the platform and drive its verification
    /// workflow (approve a Pending registration, reject it with a reason, suspend/reactivate an
    /// already-Approved organization). Every state transition is validated against the
    /// organization's current <see cref="Core.Models.Organization.VerificationStatus"/> — see
    /// each method's remarks for the exact preconditions.
    ///
    /// Deliberately does NOT touch Employer/JobListing visibility here — propagating a
    /// suspended/rejected organization's status into job-search and matching queries is Phase 5
    /// (Employer &amp; Job Listing refactor)'s job, once those queries are being org-scoped anyway.
    /// </summary>
    public interface IOrganizationService
    {
        /// <summary>All organizations, optionally filtered to one VerificationStatus value.</summary>
        Task<List<OrganizationSummaryDto>> GetAllAsync(string? verificationStatus);

        Task<OrganizationDetailDto> GetByIdAsync(int organizationId);

        /// <summary>Pending → Approved. Throws <see cref="Core.Exceptions.ValidationException"/> if not currently Pending.</summary>
        Task<OrganizationDetailDto> ApproveAsync(int organizationId);

        /// <summary>Pending → Rejected. Throws <see cref="Core.Exceptions.ValidationException"/> if not currently Pending.</summary>
        Task<OrganizationDetailDto> RejectAsync(int organizationId, RejectOrganizationDto dto);

        /// <summary>Approved → Suspended. Throws <see cref="Core.Exceptions.ValidationException"/> if not currently Approved.</summary>
        Task<OrganizationDetailDto> SuspendAsync(int organizationId, SuspendOrganizationDto dto);

        /// <summary>Suspended → Approved. Throws <see cref="Core.Exceptions.ValidationException"/> if not currently Suspended.</summary>
        Task<OrganizationDetailDto> ReactivateAsync(int organizationId);

        Task<OrganizationAnalyticsDto> GetAnalyticsAsync();
    }
}
