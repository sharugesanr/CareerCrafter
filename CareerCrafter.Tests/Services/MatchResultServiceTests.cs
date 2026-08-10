using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace CareerCrafter.Tests.Services
{
    [TestFixture]
    public class MatchResultServiceTests
    {
        private Mock<IJobListingRepository> _jobRepoMock = null!;
        private Mock<IJobSeekerRepository> _jobSeekerRepoMock = null!;
        private Mock<ISkillProfileRepository> _skillProfileRepoMock = null!;
        private Mock<IMatchResultRepository> _matchResultRepoMock = null!;
        private Mock<IEmployeeOrganizationRepository> _employeeOrgRepoMock = null!;
        private Mock<IMatchingService> _matchingServiceMock = null!;
        private Mock<IExplainabilityService> _explainabilityServiceMock = null!;
        private Mock<ILogger<MatchResultService>> _loggerMock = null!;
        private MatchResultService _service = null!;

        [SetUp]
        public void SetUp()
        {
            _jobRepoMock = new Mock<IJobListingRepository>();
            _jobSeekerRepoMock = new Mock<IJobSeekerRepository>();
            _skillProfileRepoMock = new Mock<ISkillProfileRepository>();
            _matchResultRepoMock = new Mock<IMatchResultRepository>();
            _employeeOrgRepoMock = new Mock<IEmployeeOrganizationRepository>();
            _matchingServiceMock = new Mock<IMatchingService>();
            _explainabilityServiceMock = new Mock<IExplainabilityService>();
            _loggerMock = new Mock<ILogger<MatchResultService>>();

            _service = new MatchResultService(
                _jobRepoMock.Object,
                _jobSeekerRepoMock.Object,
                _skillProfileRepoMock.Object,
                _matchResultRepoMock.Object,
                _employeeOrgRepoMock.Object,
                _matchingServiceMock.Object,
                _explainabilityServiceMock.Object,
                _loggerMock.Object);
        }

        private static JobSeekerProfile CreateProfile(int profileId = 1, int userId = 1)
        {
            return new JobSeekerProfile
            {
                JobSeekerProfileId = profileId,
                UserId = userId,
                Skills = null
            };
        }

        private static EmployerProfile CreateEmployer(int employerProfileId, int organizationId)
        {
            return new EmployerProfile
            {
                EmployerProfileId = employerProfileId,
                OrganizationId = organizationId,
                CompanyName = "LegacyName",
                Organization = new Organization
                {
                    OrganizationId = organizationId,
                    Name = "Hexaware Technologies",
                    OfficialEmail = $"hr{organizationId}@hexaware.example"
                }
            };
        }

        private static JobListing CreateJob(int jobId, int employerProfileId, int organizationId, bool isInternalOnly = true)
        {
            return new JobListing
            {
                JobId = jobId,
                EmployerProfileId = employerProfileId,
                OrganizationId = organizationId,
                Title = "Internal Backend Role",
                Description = "Internal Mobility opening",
                IsActive = true,
                IsInternalOnly = isInternalOnly,
                PostedAt = DateTime.Now,
                EmployerProfile = CreateEmployer(employerProfileId, organizationId)
            };
        }

        [Test]
        public void GetInternalMobilityRecommendationsAsync_ProfileNotFound_ThrowsNotFoundException()
        {
            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync((JobSeekerProfile?)null);

            var ex = Assert.ThrowsAsync<NotFoundException>(
                async () => await _service.GetInternalMobilityRecommendationsAsync(1));

            Assert.That(ex!.Message, Is.EqualTo("Job seeker profile not found."));
        }

        [Test]
        public void GetInternalMobilityRecommendationsAsync_NoApprovedMembership_ThrowsUnauthorizedException()
        {
            // Enterprise Architecture Refactor, Phase 6 regression test: eligibility now comes
            // from an Approved EmployeeOrganization row, not the deprecated IsInternalEmployee
            // boolean — a candidate with no such row must still be rejected.
            var profile = CreateProfile();

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(profile);
            _employeeOrgRepoMock.Setup(r => r.GetApprovedOrganizationIdAsync(profile.JobSeekerProfileId)).ReturnsAsync((int?)null);

            var ex = Assert.ThrowsAsync<UnauthorizedException>(
                async () => await _service.GetInternalMobilityRecommendationsAsync(1));

            Assert.That(ex!.Message, Is.EqualTo("Internal Mobility is only available to internal employees."));
            _jobRepoMock.Verify(r => r.GetAllActiveInternalOnlyAsync(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetInternalMobilityRecommendationsAsync_ApprovedMembership_ScopesQueryToOwnOrganizationOnly()
        {
            // Regression test for the cross-org leak this phase fixes: the query must be scoped
            // to the candidate's own approved OrganizationId, not every organization's listings.
            var profile = CreateProfile();
            var ownOrgJobs = new List<JobListing> { CreateJob(1, employerProfileId: 10, organizationId: 5) };

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(profile);
            _employeeOrgRepoMock.Setup(r => r.GetApprovedOrganizationIdAsync(profile.JobSeekerProfileId)).ReturnsAsync(5);
            _jobRepoMock.Setup(r => r.GetAllActiveInternalOnlyAsync(5)).ReturnsAsync(ownOrgJobs);
            _skillProfileRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId)).ReturnsAsync(new List<SkillProfile>());

            var result = await _service.GetInternalMobilityRecommendationsAsync(1);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].JobId, Is.EqualTo(1));
            _jobRepoMock.Verify(r => r.GetAllActiveInternalOnlyAsync(5), Times.Once);
            _jobRepoMock.Verify(r => r.GetAllActiveInternalOnlyAsync(It.Is<int>(id => id != 5)), Times.Never);
        }

        [Test]
        public async Task GetInternalMobilityRecommendationsAsync_NoSkillsYet_FallsBackToNewestFirst()
        {
            var profile = CreateProfile();
            var older = CreateJob(1, employerProfileId: 10, organizationId: 5);
            older.PostedAt = DateTime.Now.AddDays(-5);
            var newer = CreateJob(2, employerProfileId: 10, organizationId: 5);
            newer.PostedAt = DateTime.Now;

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(profile);
            _employeeOrgRepoMock.Setup(r => r.GetApprovedOrganizationIdAsync(profile.JobSeekerProfileId)).ReturnsAsync(5);
            _jobRepoMock.Setup(r => r.GetAllActiveInternalOnlyAsync(5)).ReturnsAsync(new List<JobListing> { older, newer });
            _skillProfileRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId)).ReturnsAsync(new List<SkillProfile>());

            var result = await _service.GetInternalMobilityRecommendationsAsync(1);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].JobId, Is.EqualTo(2));
            _matchingServiceMock.Verify(m => m.ComputeMatch(It.IsAny<JobListing>(), It.IsAny<JobSeekerProfile>(), It.IsAny<List<SkillProfile>>()), Times.Never);
        }

        [Test]
        public async Task GetRecommendedJobsWithScoresAsync_ReturnsCompanyNameFromOrganization()
        {
            // Regression test for the CompanyName call site Phase 5 missed in this file —
            // fixed alongside the Phase 6 org-boundary rewire above.
            var profile = CreateProfile();
            var job = CreateJob(1, employerProfileId: 10, organizationId: 5, isInternalOnly: false);

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(profile);
            _jobRepoMock.Setup(r => r.GetAllActiveAsync()).ReturnsAsync(new List<JobListing> { job });
            _skillProfileRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId)).ReturnsAsync(new List<SkillProfile>());

            var result = await _service.GetRecommendedJobsWithScoresAsync(1);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].CompanyName, Is.EqualTo("Hexaware Technologies"));
        }

        [Test]
        public void GetRecommendedJobsWithScoresAsync_ProfileNotFound_ThrowsNotFoundException()
        {
            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync((JobSeekerProfile?)null);

            var ex = Assert.ThrowsAsync<NotFoundException>(
                async () => await _service.GetRecommendedJobsWithScoresAsync(1));

            Assert.That(ex!.Message, Is.EqualTo("Job seeker profile not found."));
        }

        // --- ExplainMatchForApplicationAsync (Enterprise Architecture Refactor, Phase 9 / item 5) ---

        [Test]
        public async Task ExplainMatchForApplicationAsync_ComputesAndPersistsSameAsExplainMatchAsync()
        {
            // The Employer-facing path (already-loaded entities) must produce the same shape and
            // go through the same persistence as the candidate-facing ExplainMatchAsync path —
            // both funnel through the shared ExplainAndPersistAsync helper.
            var profile = CreateProfile(profileId: 7, userId: 3);
            var job = CreateJob(1, employerProfileId: 10, organizationId: 5, isInternalOnly: false);
            var breakdown = new MatchScoreBreakdownDto
            {
                OverallScore = 72,
                MatchedSkills = new List<string> { "C#" },
                MissingSkills = new List<string> { "Azure" }
            };

            _skillProfileRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(7)).ReturnsAsync(new List<SkillProfile>());
            _matchingServiceMock.Setup(m => m.ComputeMatch(job, profile, It.IsAny<List<SkillProfile>>())).Returns(breakdown);
            _explainabilityServiceMock
                .Setup(e => e.GenerateExplanationAsync(job, breakdown, default))
                .ReturnsAsync("Strong match on core backend skills.");
            _matchResultRepoMock.Setup(r => r.GetByJobAndJobSeekerAsync(1, 7)).ReturnsAsync((MatchResult?)null);
            _matchResultRepoMock.Setup(r => r.AddAsync(It.IsAny<MatchResult>())).Returns(Task.CompletedTask);
            _matchResultRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.ExplainMatchForApplicationAsync(job, profile);

            Assert.That(result.JobId, Is.EqualTo(1));
            Assert.That(result.OverallScore, Is.EqualTo(72));
            Assert.That(result.ExplanationSummary, Is.EqualTo("Strong match on core backend skills."));
            _matchResultRepoMock.Verify(r => r.AddAsync(It.IsAny<MatchResult>()), Times.Once);
            _matchResultRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }
    }
}
