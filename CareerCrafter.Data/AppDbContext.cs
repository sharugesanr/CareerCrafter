using CareerCrafter.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CareerCrafter.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<EmployerProfile> EmployerProfiles { get; set; }
        public DbSet<JobSeekerProfile> JobSeekerProfiles { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<Experience> Experiences { get; set; }
        public DbSet<Resume> Resumes { get; set; }
        public DbSet<JobListing> JobListings { get; set; }
        public DbSet<Application> Applications { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; }

        // Phase 2 — Domain Extension (Skill Profiling, Matching, Career Advisor, Learning Recommendations)
        public DbSet<SkillTaxonomy> SkillTaxonomies { get; set; }
        public DbSet<SkillProfile> SkillProfiles { get; set; }
        public DbSet<MatchResult> MatchResults { get; set; }
        public DbSet<ChatSession> ChatSessions { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<LearningResource> LearningResources { get; set; }
        public DbSet<LearningRecommendation> LearningRecommendations { get; set; }

        // Enterprise Architecture Refactor, Phase 1 — Organization hierarchy
        // (Platform Admin -> Organization -> Organization Admin -> Employer -> Job Seeker -> Internal Employee)
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<OrganizationAdminProfile> OrganizationAdminProfiles { get; set; }
        public DbSet<EmployeeOrganization> EmployeeOrganizations { get; set; }

        // Enterprise Architecture Refactor, Phase 4 — Organization Admin backend
        public DbSet<Department> Departments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // User
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(150);
                entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Role).IsRequired().HasMaxLength(20);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // EmployerProfile
            modelBuilder.Entity<EmployerProfile>(entity =>
            {
                entity.HasKey(e => e.EmployerProfileId);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.Department).HasMaxLength(100);
                entity.Property(e => e.Designation).HasMaxLength(100);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Active");
                entity.Property(e => e.CompanyName).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Industry).HasMaxLength(100);
                entity.Property(e => e.Website).HasMaxLength(200);
                entity.Property(e => e.Location).HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.HasOne(e => e.User)
                      .WithOne(u => u.EmployerProfile)
                      .HasForeignKey<EmployerProfile>(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                // NoAction (not Cascade): Organization also cascades directly to JobListing and to
                // EmployeeOrganization; leaving this hop as NoAction avoids SQL Server's "multiple
                // cascade paths" error and — deliberately — means deleting an Organization never
                // silently deletes its Employers.
                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.EmployerProfiles)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.NoAction);
                // SetNull (Phase 4): deleting a Department must never cascade into deleting the
                // Employers assigned to it — they simply become unassigned.
                entity.HasOne(e => e.AssignedDepartment)
                      .WithMany(d => d.EmployerProfiles)
                      .HasForeignKey(e => e.DepartmentId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // JobSeekerProfile
            modelBuilder.Entity<JobSeekerProfile>(entity =>
            {
                entity.HasKey(e => e.JobSeekerProfileId);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.PhoneNumber).HasMaxLength(15);
                entity.Property(e => e.Location).HasMaxLength(100);
                entity.Property(e => e.Summary).HasMaxLength(1000);
                entity.Property(e => e.Skills).HasMaxLength(500);
                entity.Property(e => e.IsInternalEmployee).HasDefaultValue(false);
                entity.HasOne(e => e.User)
                      .WithOne(u => u.JobSeekerProfile)
                      .HasForeignKey<JobSeekerProfile>(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Education
            modelBuilder.Entity<Education>(entity =>
            {
                entity.HasKey(e => e.EducationId);
                entity.Property(e => e.Degree).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Institution).IsRequired().HasMaxLength(150);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.Educations)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Experience
            modelBuilder.Entity<Experience>(entity =>
            {
                entity.HasKey(e => e.ExperienceId);
                entity.Property(e => e.JobTitle).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Company).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Duration).HasMaxLength(50);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.Experiences)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Resume
            modelBuilder.Entity<Resume>(entity =>
            {
                entity.HasKey(e => e.ResumeId);
                entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
                entity.Property(e => e.FilePath).IsRequired().HasMaxLength(500);
                entity.Property(e => e.UploadedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.Resumes)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // JobListing
            modelBuilder.Entity<JobListing>(entity =>
            {
                entity.HasKey(e => e.JobId);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.Location).HasMaxLength(100);
                entity.Property(e => e.JobType).HasMaxLength(50);
                entity.Property(e => e.SalaryRange).HasMaxLength(50);
                entity.Property(e => e.RequiredSkills).HasMaxLength(500);
                entity.Property(e => e.PostedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.IsInternalOnly).HasDefaultValue(false);
                entity.HasOne(e => e.EmployerProfile)
                      .WithMany(p => p.JobListings)
                      .HasForeignKey(e => e.EmployerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.JobListings)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // Application
            modelBuilder.Entity<Application>(entity =>
            {
                entity.HasKey(e => e.ApplicationId);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.AppliedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.CoverNote).HasMaxLength(1000);
                entity.Property(e => e.MatchScore).HasColumnType("decimal(5,2)");
                entity.HasOne(e => e.Job)
                      .WithMany(p => p.Applications)
                      .HasForeignKey(e => e.JobId)
                      .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.Applications)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Resume)
                      .WithMany(p => p.Applications)
                      .HasForeignKey(e => e.ResumeId)
                      .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.MatchResult)
                      .WithMany()
                      .HasForeignKey(e => e.MatchResultId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // Notification
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasKey(e => e.NotificationId);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(500);
                entity.Property(e => e.IsRead).HasDefaultValue(false);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.User)
                      .WithMany(u => u.Notifications)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // PasswordResetOtp
            modelBuilder.Entity<PasswordResetOtp>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.OtpCode)
                      .IsRequired()
                      .HasMaxLength(6);

                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("GETDATE()");

                entity.Property(e => e.IsUsed)
                      .HasDefaultValue(false);

                entity.HasOne(e => e.User)
                      .WithMany(u => u.PasswordResetOtps)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // SkillTaxonomy
            modelBuilder.Entity<SkillTaxonomy>(entity =>
            {
                entity.HasKey(e => e.SkillTaxonomyId);
                entity.HasIndex(e => e.SkillName).IsUnique();
                entity.Property(e => e.SkillName).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Category).HasMaxLength(100);
                entity.Property(e => e.AliasesCsv).HasMaxLength(500);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // SkillProfile
            modelBuilder.Entity<SkillProfile>(entity =>
            {
                entity.HasKey(e => e.SkillProfileId);
                entity.Property(e => e.SkillNameRaw).IsRequired().HasMaxLength(150);
                entity.Property(e => e.ProficiencyLevel).HasMaxLength(20);
                entity.Property(e => e.YearsOfExperience).HasColumnType("decimal(4,1)");
                entity.Property(e => e.Source).IsRequired().HasMaxLength(20).HasDefaultValue("Manual");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.SkillProfiles)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.SkillTaxonomy)
                      .WithMany(t => t.SkillProfiles)
                      .HasForeignKey(e => e.SkillTaxonomyId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // MatchResult
            modelBuilder.Entity<MatchResult>(entity =>
            {
                entity.HasKey(e => e.MatchResultId);
                entity.HasIndex(e => new { e.JobId, e.JobSeekerProfileId }).IsUnique();
                entity.Property(e => e.OverallScore).HasColumnType("decimal(5,2)");
                entity.Property(e => e.ExplanationSummary).HasMaxLength(2000);
                entity.Property(e => e.ComputedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.Job)
                      .WithMany(j => j.MatchResults)
                      .HasForeignKey(e => e.JobId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.MatchResults)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // ChatSession
            modelBuilder.Entity<ChatSession>(entity =>
            {
                entity.HasKey(e => e.ChatSessionId);
                entity.Property(e => e.Title).HasMaxLength(200);
                entity.Property(e => e.StartedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.User)
                      .WithMany(u => u.ChatSessions)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ChatMessage
            modelBuilder.Entity<ChatMessage>(entity =>
            {
                entity.HasKey(e => e.ChatMessageId);
                entity.Property(e => e.Sender).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Content).IsRequired();
                entity.Property(e => e.SentAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.ChatSession)
                      .WithMany(s => s.Messages)
                      .HasForeignKey(e => e.ChatSessionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // LearningResource
            modelBuilder.Entity<LearningResource>(entity =>
            {
                entity.HasKey(e => e.LearningResourceId);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Provider).HasMaxLength(150);
                entity.Property(e => e.Url).IsRequired().HasMaxLength(500);
                entity.Property(e => e.ResourceType).HasMaxLength(50);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.SkillTaxonomy)
                      .WithMany(t => t.LearningResources)
                      .HasForeignKey(e => e.SkillTaxonomyId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // LearningRecommendation
            modelBuilder.Entity<LearningRecommendation>(entity =>
            {
                entity.HasKey(e => e.LearningRecommendationId);
                entity.Property(e => e.Rationale).HasMaxLength(1000);
                entity.Property(e => e.RecommendedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.IsDismissed).HasDefaultValue(false);
                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.LearningRecommendations)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.LearningResource)
                      .WithMany(r => r.Recommendations)
                      .HasForeignKey(e => e.LearningResourceId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // Organization
            modelBuilder.Entity<Organization>(entity =>
            {
                entity.HasKey(e => e.OrganizationId);
                entity.HasIndex(e => e.OfficialEmail).IsUnique();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Website).HasMaxLength(200);
                entity.Property(e => e.OfficialEmail).IsRequired().HasMaxLength(150);
                entity.Property(e => e.LogoUrl).HasMaxLength(500);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.VerificationStatus).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.RejectionReason).HasMaxLength(500);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // OrganizationAdminProfile
            modelBuilder.Entity<OrganizationAdminProfile>(entity =>
            {
                entity.HasKey(e => e.OrganizationAdminProfileId);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.HasIndex(e => e.OrganizationId).IsUnique();
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.User)
                      .WithOne(u => u.OrganizationAdminProfile)
                      .HasForeignKey<OrganizationAdminProfile>(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Organization)
                      .WithOne(o => o.OrganizationAdminProfile)
                      .HasForeignKey<OrganizationAdminProfile>(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // EmployeeOrganization
            modelBuilder.Entity<EmployeeOrganization>(entity =>
            {
                entity.HasKey(e => e.EmployeeOrganizationId);
                entity.Property(e => e.Department).HasMaxLength(100);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.EmployeeCode).HasMaxLength(50);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.Property(e => e.AdminNotes).HasMaxLength(500);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");

                // A Job Seeker belongs to at most ONE organization at a time: enforced at the
                // database level via a filtered unique index that applies only to Approved rows,
                // so history (Pending/Rejected requests across different organizations) can still
                // accumulate freely.
                entity.HasIndex(e => e.JobSeekerProfileId)
                      .IsUnique()
                      .HasFilter("[Status] = 'Approved'")
                      .HasDatabaseName("IX_EmployeeOrganizations_JobSeekerProfileId_ApprovedOnly");

                entity.HasOne(e => e.JobSeekerProfile)
                      .WithMany(p => p.EmployeeOrganizations)
                      .HasForeignKey(e => e.JobSeekerProfileId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.EmployeeOrganizations)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);

                // NoAction: EmployerProfile is already reachable from User via a Cascade path, and
                // JobSeekerProfile is also reachable from User via its own Cascade path above — both
                // converging on this same table would trip SQL Server's "multiple cascade paths" rule.
                entity.HasOne(e => e.EmployerProfile)
                      .WithMany(p => p.EmployeeOrganizations)
                      .HasForeignKey(e => e.EmployerProfileId)
                      .OnDelete(DeleteBehavior.NoAction);

                // NoAction (not SetNull): Organizations already cascades directly into
                // EmployeeOrganizations above, and Departments also cascades from Organizations
                // (see the Department config below) — a SetNull hop from Departments into
                // EmployeeOrganizations would give SQL Server two separate cascading paths from
                // Organizations into this same table ("may cause cycles or multiple cascade
                // paths"), which it rejects at migration time. EmployerProfile.AssignedDepartment
                // below doesn't hit this because Organizations->EmployerProfiles is NoAction, not
                // Cascade, so there's only one cascading path into that table.
                entity.HasOne(e => e.AssignedDepartment)
                      .WithMany(d => d.EmployeeOrganizations)
                      .HasForeignKey(e => e.DepartmentId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            // Department
            modelBuilder.Entity<Department>(entity =>
            {
                entity.HasKey(e => e.DepartmentId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");

                // A department name must be unique within its own organization, but the same name
                // ("Engineering", say) is free to exist under a different organization.
                entity.HasIndex(e => new { e.OrganizationId, e.Name }).IsUnique();

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.Departments)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}