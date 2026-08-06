using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerCrafter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhase2DomainExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsInternalOnly",
                table: "JobListings",
                type: "bit",
                nullable: true,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EmbeddingVector",
                table: "JobListings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmbeddingUpdatedAt",
                table: "JobListings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsInternalEmployee",
                table: "JobSeekerProfiles",
                type: "bit",
                nullable: true,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "MatchScore",
                table: "Applications",
                type: "decimal(5,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MatchResultId",
                table: "Applications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SkillTaxonomies",
                columns: table => new
                {
                    SkillTaxonomyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SkillName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AliasesCsv = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillTaxonomies", x => x.SkillTaxonomyId);
                });

            migrationBuilder.CreateTable(
                name: "SkillProfiles",
                columns: table => new
                {
                    SkillProfileId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobSeekerProfileId = table.Column<int>(type: "int", nullable: false),
                    SkillNameRaw = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SkillTaxonomyId = table.Column<int>(type: "int", nullable: true),
                    ProficiencyLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    YearsOfExperience = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Manual"),
                    EmbeddingVector = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmbeddingUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillProfiles", x => x.SkillProfileId);
                    table.ForeignKey(
                        name: "FK_SkillProfiles_JobSeekerProfiles_JobSeekerProfileId",
                        column: x => x.JobSeekerProfileId,
                        principalTable: "JobSeekerProfiles",
                        principalColumn: "JobSeekerProfileId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SkillProfiles_SkillTaxonomies_SkillTaxonomyId",
                        column: x => x.SkillTaxonomyId,
                        principalTable: "SkillTaxonomies",
                        principalColumn: "SkillTaxonomyId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MatchResults",
                columns: table => new
                {
                    MatchResultId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobId = table.Column<int>(type: "int", nullable: false),
                    JobSeekerProfileId = table.Column<int>(type: "int", nullable: false),
                    OverallScore = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    ExplanationSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ScoreBreakdownJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ComputedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchResults", x => x.MatchResultId);
                    table.ForeignKey(
                        name: "FK_MatchResults_JobListings_JobId",
                        column: x => x.JobId,
                        principalTable: "JobListings",
                        principalColumn: "JobId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MatchResults_JobSeekerProfiles_JobSeekerProfileId",
                        column: x => x.JobSeekerProfileId,
                        principalTable: "JobSeekerProfiles",
                        principalColumn: "JobSeekerProfileId");
                });

            migrationBuilder.CreateTable(
                name: "ChatSessions",
                columns: table => new
                {
                    ChatSessionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()"),
                    LastMessageAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatSessions", x => x.ChatSessionId);
                    table.ForeignKey(
                        name: "FK_ChatSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    ChatMessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChatSessionId = table.Column<int>(type: "int", nullable: false),
                    Sender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.ChatMessageId);
                    table.ForeignKey(
                        name: "FK_ChatMessages_ChatSessions_ChatSessionId",
                        column: x => x.ChatSessionId,
                        principalTable: "ChatSessions",
                        principalColumn: "ChatSessionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LearningResources",
                columns: table => new
                {
                    LearningResourceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SkillTaxonomyId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningResources", x => x.LearningResourceId);
                    table.ForeignKey(
                        name: "FK_LearningResources_SkillTaxonomies_SkillTaxonomyId",
                        column: x => x.SkillTaxonomyId,
                        principalTable: "SkillTaxonomies",
                        principalColumn: "SkillTaxonomyId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "LearningRecommendations",
                columns: table => new
                {
                    LearningRecommendationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobSeekerProfileId = table.Column<int>(type: "int", nullable: false),
                    LearningResourceId = table.Column<int>(type: "int", nullable: false),
                    Rationale = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecommendedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()"),
                    IsDismissed = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningRecommendations", x => x.LearningRecommendationId);
                    table.ForeignKey(
                        name: "FK_LearningRecommendations_JobSeekerProfiles_JobSeekerProfileId",
                        column: x => x.JobSeekerProfileId,
                        principalTable: "JobSeekerProfiles",
                        principalColumn: "JobSeekerProfileId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LearningRecommendations_LearningResources_LearningResourceId",
                        column: x => x.LearningResourceId,
                        principalTable: "LearningResources",
                        principalColumn: "LearningResourceId");
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Applications_MatchResults_MatchResultId",
                table: "Applications",
                column: "MatchResultId",
                principalTable: "MatchResults",
                principalColumn: "MatchResultId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.CreateIndex(
                name: "IX_Applications_MatchResultId",
                table: "Applications",
                column: "MatchResultId");

            migrationBuilder.CreateIndex(
                name: "IX_SkillTaxonomies_SkillName",
                table: "SkillTaxonomies",
                column: "SkillName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkillProfiles_JobSeekerProfileId",
                table: "SkillProfiles",
                column: "JobSeekerProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_SkillProfiles_SkillTaxonomyId",
                table: "SkillProfiles",
                column: "SkillTaxonomyId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchResults_JobId_JobSeekerProfileId",
                table: "MatchResults",
                columns: new[] { "JobId", "JobSeekerProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchResults_JobSeekerProfileId",
                table: "MatchResults",
                column: "JobSeekerProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_UserId",
                table: "ChatSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ChatSessionId",
                table: "ChatMessages",
                column: "ChatSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningResources_SkillTaxonomyId",
                table: "LearningResources",
                column: "SkillTaxonomyId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRecommendations_JobSeekerProfileId",
                table: "LearningRecommendations",
                column: "JobSeekerProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRecommendations_LearningResourceId",
                table: "LearningRecommendations",
                column: "LearningResourceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Applications_MatchResults_MatchResultId",
                table: "Applications");

            migrationBuilder.DropTable(
                name: "LearningRecommendations");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "LearningResources");

            migrationBuilder.DropTable(
                name: "MatchResults");

            migrationBuilder.DropTable(
                name: "SkillProfiles");

            migrationBuilder.DropTable(
                name: "ChatSessions");

            migrationBuilder.DropTable(
                name: "SkillTaxonomies");

            migrationBuilder.DropIndex(
                name: "IX_Applications_MatchResultId",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "MatchResultId",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "MatchScore",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "IsInternalEmployee",
                table: "JobSeekerProfiles");

            migrationBuilder.DropColumn(
                name: "EmbeddingUpdatedAt",
                table: "JobListings");

            migrationBuilder.DropColumn(
                name: "EmbeddingVector",
                table: "JobListings");

            migrationBuilder.DropColumn(
                name: "IsInternalOnly",
                table: "JobListings");
        }
    }
}
