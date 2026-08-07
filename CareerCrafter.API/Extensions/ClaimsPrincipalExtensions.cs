using CareerCrafter.Core.Exceptions;
using System.Security.Claims;

namespace CareerCrafter.API.Extensions
{
    /// <summary>
    /// Centralizes reading identity claims off the current request's <see cref="ClaimsPrincipal"/>,
    /// so every controller that needs the caller's UserId/OrganizationId reads it the same way
    /// instead of re-parsing claims inline (previously duplicated per-controller — see
    /// EmployerController's old private GetUserId()).
    ///
    /// "OrganizationId" is only present on Employer/OrganizationAdmin tokens (embedded in
    /// AuthService.GenerateJwtToken) — GetOrganizationId() returns null for JobSeeker/PlatformAdmin
    /// callers, and GetRequiredOrganizationId() throws for controllers where an organization
    /// context is mandatory (Employer/OrganizationAdmin-only endpoints from Phase 3 onward).
    /// </summary>
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(value) || !int.TryParse(value, out var userId))
                throw new UnauthorizedException("Request is missing a valid user identity.");

            return userId;
        }

        public static int? GetOrganizationId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue("OrganizationId");
            return int.TryParse(value, out var organizationId) ? organizationId : (int?)null;
        }

        public static int GetRequiredOrganizationId(this ClaimsPrincipal user)
        {
            return user.GetOrganizationId()
                ?? throw new UnauthorizedException("Your account is not associated with an organization.");
        }
    }
}
