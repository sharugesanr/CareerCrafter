using System;
using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>Row shape for an Organization Admin's Department catalog (Enterprise Architecture Refactor, Phase 4).</summary>
    public class DepartmentDto
    {
        public int DepartmentId { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateTime? CreatedAt { get; set; }

        public int EmployerCount { get; set; }

        public int EmployeeCount { get; set; }
    }

    /// <summary>Request body for POST /api/v1/organization-admin/departments.</summary>
    public class CreateDepartmentDto
    {
        [Required(ErrorMessage = "Department name is required.")]
        [MaxLength(100)]
        public string Name { get; set; } = null!;
    }
}
