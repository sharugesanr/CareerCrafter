using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Core.DTOs
{
    public class UpdateJobSeekerProfileDto
    {
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Please enter a valid 10-digit Indian mobile number.")]
        public string? PhoneNumber { get; set; }
        public string? Location { get; set; }
        public string? Summary { get; set; }
        public string? Skills { get; set; }

        /// <summary>Phase 7 / T53-T54: true for existing employees, enabling the Internal Mobility view.</summary>
        public bool? IsInternalEmployee { get; set; }
    }
}
