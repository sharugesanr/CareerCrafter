using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerCrafter.Data.Migrations
{
    /// <summary>
    /// Enterprise Architecture Refactor, Phase 8 cleanup: drops the deprecated
    /// <c>JobSeekerProfiles.IsInternalEmployee</c> boolean column. Every reader/writer moved onto
    /// the real <see cref="CareerCrafter.Core.Models.EmployeeOrganization"/> relationship back in
    /// Phase 6 (matching/eligibility) and Phase 7 (the Profile.jsx checkbox removed) — this
    /// migration removes the now-dead column itself, per the refactor's own ground rule that call
    /// sites migrate first and the old column is dropped only once nothing reads it anymore.
    /// </summary>
    public partial class RemoveJobSeekerIsInternalEmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsInternalEmployee",
                table: "JobSeekerProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsInternalEmployee",
                table: "JobSeekerProfiles",
                type: "bit",
                nullable: true,
                defaultValue: false);
        }
    }
}
