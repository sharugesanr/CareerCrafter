using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Resolves a free-text skill name (from a resume or manual entry) to a canonical
    /// SkillTaxonomy row, creating one if no confident match exists yet (Phase 4 / T35).
    /// Matching is deterministic (exact name, then exact alias) rather than LLM-based — this
    /// runs once per extracted skill per resume upload, and a Groq call per skill would be
    /// both slow and wasteful of free-tier quota. Fuzzy/semantic matching across skills is
    /// handled later by embeddings (Phase 5), not here.
    /// </summary>
    public interface ISkillNormalizationService
    {
        /// <summary>Returns the SkillTaxonomyId for the given skill name, creating a new taxonomy entry if needed.</summary>
        Task<int> NormalizeAsync(string rawSkillName, CancellationToken cancellationToken = default);
    }
}
