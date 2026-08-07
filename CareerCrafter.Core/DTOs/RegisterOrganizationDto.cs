using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// The only way a company (e.g. Google, Infosys, Hexaware) joins the platform. The person
    /// submitting this becomes that organization's Organization Admin once a Platform Admin
    /// approves the organization (see Organization.VerificationStatus) — there is no public
    /// Employer registration; Employers are created afterwards by that Organization Admin.
    /// </summary>
    public class RegisterOrganizationDto
    {
        [Required(ErrorMessage = "Organization name is required.")]
        [MaxLength(200)]
        public string OrganizationName { get; set; } = null!;

        [Required(ErrorMessage = "Official organization email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(150)]
        public string OfficialEmail { get; set; } = null!;

        [Url(ErrorMessage = "Please enter a valid website URL.")]
        [MaxLength(200)]
        public string? Website { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Your full name is required.")]
        [MaxLength(100)]
        public string AdminFullName { get; set; } = null!;

        [Required(ErrorMessage = "Your login email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string AdminEmail { get; set; } = null!;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).+$",
            ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, one number, and one special character.")]
        public string AdminPassword { get; set; } = null!;
    }
}
