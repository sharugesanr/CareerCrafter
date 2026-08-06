using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface ISkillProfileService
    {
        Task<List<SkillProfileDto>> GetMySkillProfileAsync(int userId, CancellationToken cancellationToken = default);

        Task<SkillProfileDto> AddSkillAsync(int userId, AddSkillProfileDto dto, CancellationToken cancellationToken = default);

        Task<SkillProfileDto> UpdateSkillAsync(int userId, int skillProfileId, UpdateSkillProfileDto dto, CancellationToken cancellationToken = default);

        Task DeleteSkillAsync(int userId, int skillProfileId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces every existing Source="AIExtracted" row for the candidate with the newly
        /// parsed skills, leaving Source="Manual" rows untouched (Phase 4 / T34). Called by
        /// IResumeParsingService after a resume is parsed.
        /// </summary>
        Task ReplaceAIExtractedSkillsAsync(int jobSeekerProfileId, List<ParsedSkillDto> parsedSkills, CancellationToken cancellationToken = default);
    }
}
