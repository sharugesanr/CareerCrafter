using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerCrafter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterpriseOrganizationHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Step 1: additive, nullable columns first (existing rows have none of this yet) ---

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "EmployerProfiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Department",
                table: "EmployerProfiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Designation",
                table: "EmployerProfiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "EmployerProfiles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "JobListings",
                type: "int",
                nullable: true);

            // --- Step 2: new tables for the Organization hierarchy ---

            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    OrganizationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Website = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OfficialEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VerificationStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationAdminProfiles",
                columns: table => new
                {
                    OrganizationAdminProfileId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationAdminProfiles", x => x.OrganizationAdminProfileId);
                    table.ForeignKey(
                        name: "FK_OrganizationAdminProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrganizationAdminProfiles_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeOrganizations",
                columns: table => new
                {
                    EmployeeOrganizationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobSeekerProfileId = table.Column<int>(type: "int", nullable: false),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    EmployerProfileId = table.Column<int>(type: "int", nullable: false),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    EmployeeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    JoinedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeOrganizations", x => x.EmployeeOrganizationId);
                    table.ForeignKey(
                        name: "FK_EmployeeOrganizations_JobSeekerProfiles_JobSeekerProfileId",
                        column: x => x.JobSeekerProfileId,
                        principalTable: "JobSeekerProfiles",
                        principalColumn: "JobSeekerProfileId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeOrganizations_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeOrganizations_EmployerProfiles_EmployerProfileId",
                        column: x => x.EmployerProfileId,
                        principalTable: "EmployerProfiles",
                        principalColumn: "EmployerProfileId",
                        onDelete: ReferentialAction.NoAction);
                });

            // --- Step 3: backfill existing data onto a single auto-approved "Legacy / Unassigned"
            //             Organization, so pre-existing Employers/Jobs keep working unmodified.
            //             On a fresh/empty database this block is a no-op. ---

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [EmployerProfiles]) OR EXISTS (SELECT 1 FROM [JobListings])
BEGIN
    DECLARE @LegacyOwnerUserId INT;
    SELECT TOP 1 @LegacyOwnerUserId = [UserId] FROM [Users] WHERE [Role] = 'Employer' ORDER BY [UserId];

    IF @LegacyOwnerUserId IS NULL
        SELECT TOP 1 @LegacyOwnerUserId = [UserId] FROM [Users] ORDER BY [UserId];

    IF @LegacyOwnerUserId IS NOT NULL
    BEGIN
        DECLARE @LegacyOrganizationId INT;

        SELECT TOP 1 @LegacyOrganizationId = [OrganizationId]
        FROM [Organizations]
        WHERE [OfficialEmail] = N'legacy-unassigned@careercrafter.local';

        IF @LegacyOrganizationId IS NULL
        BEGIN
            INSERT INTO [Organizations] ([Name], [Website], [OfficialEmail], [LogoUrl], [Description], [VerificationStatus], [CreatedAt], [UpdatedAt], [VerifiedAt])
            VALUES (
                N'Legacy / Unassigned',
                NULL,
                N'legacy-unassigned@careercrafter.local',
                NULL,
                N'Auto-created by the Enterprise Architecture migration to hold employer and job data that predates the Organization hierarchy. Safe to rename or re-verify once real organizations are onboarded.',
                N'Approved',
                GETDATE(),
                GETDATE(),
                GETDATE());

            SET @LegacyOrganizationId = SCOPE_IDENTITY();
        END

        UPDATE [EmployerProfiles] SET [OrganizationId] = @LegacyOrganizationId WHERE [OrganizationId] IS NULL;
        UPDATE [JobListings] SET [OrganizationId] = @LegacyOrganizationId WHERE [OrganizationId] IS NULL;
    END
END
");

            // --- Step 4: now that every existing row has a value, tighten the columns to required ---

            migrationBuilder.AlterColumn<int>(
                name: "OrganizationId",
                table: "EmployerProfiles",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OrganizationId",
                table: "JobListings",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // --- Step 5: foreign keys + indexes ---

            migrationBuilder.AddForeignKey(
                name: "FK_EmployerProfiles_Organizations_OrganizationId",
                table: "EmployerProfiles",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "OrganizationId",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_JobListings_Organizations_OrganizationId",
                table: "JobListings",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "OrganizationId",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.CreateIndex(
                name: "IX_EmployerProfiles_OrganizationId",
                table: "EmployerProfiles",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_JobListings_OrganizationId",
                table: "JobListings",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_OfficialEmail",
                table: "Organizations",
                column: "OfficialEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationAdminProfiles_UserId",
                table: "OrganizationAdminProfiles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationAdminProfiles_OrganizationId",
                table: "OrganizationAdminProfiles",
                column: "OrganizationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizations_JobSeekerProfileId_ApprovedOnly",
                table: "EmployeeOrganizations",
                column: "JobSeekerProfileId",
                unique: true,
                filter: "[Status] = 'Approved'");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizations_OrganizationId",
                table: "EmployeeOrganizations",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizations_EmployerProfileId",
                table: "EmployeeOrganizations",
                column: "EmployerProfileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployerProfiles_Organizations_OrganizationId",
                table: "EmployerProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_JobListings_Organizations_OrganizationId",
                table: "JobListings");

            migrationBuilder.DropTable(
                name: "EmployeeOrganizations");

            migrationBuilder.DropTable(
                name: "OrganizationAdminProfiles");

            migrationBuilder.DropTable(
                name: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_EmployerProfiles_OrganizationId",
                table: "EmployerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_JobListings_OrganizationId",
                table: "JobListings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "EmployerProfiles");

            migrationBuilder.DropColumn(
                name: "Department",
                table: "EmployerProfiles");

            migrationBuilder.DropColumn(
                name: "Designation",
                table: "EmployerProfiles");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "EmployerProfiles");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "JobListings");
        }
    }
}
