using CareerCrafter.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto registerDto);

        /// <summary>Registers a new Organization (VerificationStatus = "Pending") and its Organization Admin in one step.</summary>
        Task<AuthResponseDto> RegisterOrganizationAsync(RegisterOrganizationDto registerOrganizationDto);

        Task<AuthResponseDto> LoginAsync(LoginDto loginDto);

        Task ForgotPasswordAsync(ForgotPasswordDto dto);

        Task ResetPasswordAsync(ResetPasswordDto dto);
    }
}
