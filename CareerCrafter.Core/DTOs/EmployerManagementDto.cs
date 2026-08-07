using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// Request body for POST /api/v1/organization-admin/employers — an Organization Admin
    /// creating a new Employer account under their own (Approved) organization (Enterprise
    /// Architecture Refactor, Phase 4). This is the only way an Employer account comes into
    /// being; there is no public Employer registration (see AuthService.RegisterAsync).
    /// </summary>
    public class CreateEmployerDto
    {
        [Required(ErrorMessage = "Full name is required.")]
        [MaxLength(100)]
        public string FullName { get; set; } = null!;

        [Required(ErrorMessage = "Login email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).+$",
            ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, one number, and one special character.")]
        public string Password { get; set; } = null!;

        /// <summary>Optional — one of the caller's own organization's Departments (see IDepartmentService).</summary>
        public int? DepartmentId { get; set; }

        [MaxLength(100)]
        public string? Designation { get; set; }
    }

    /// <summary>Row shape for the Organization Admin's Employer list (GET /api/v1/organization-admin/employers).</summary>
    public class EmployerSummaryDto
    {
        public int EmployerProfileId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }

        public string? DepartmentName { get; set; }

        public string? Designation { get; set; }

        /// <summary>"Active" | "Disabled".</summary>
        public string Status { get; set; } = string.Empty;

        public int ActiveJobCount { get; set; }
    }
}
