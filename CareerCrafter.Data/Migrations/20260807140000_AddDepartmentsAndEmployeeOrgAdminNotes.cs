using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerCrafter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentsAndEmployeeOrgAdminNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Step 1: Departments — a per-organization catalog an Organization Admin curates,
            //             replacing the free-text Department strings on EmployerProfile/
            //             EmployeeOrganization for new records (those columns are kept, deprecated,
            //             for data recorded before this migration). ---

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.DepartmentId);
                    table.ForeignKey(
                        name: "FK_Departments_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Departments_OrganizationId_Name",
                table: "Departments",
                columns: new[] { "OrganizationId", "Name" },
                unique: true);

            // --- Step 2: nullable FK columns onto EmployerProfiles/EmployeeOrganizations, plus
            //             EmployeeOrganization's AdminNotes (the Organization Admin's own
            //             approval/rejection remark — distinct from the candidate's own Notes). ---

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "EmployerProfiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "EmployeeOrganizations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdminNotes",
                table: "EmployeeOrganizations",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployerProfiles_DepartmentId",
                table: "EmployerProfiles",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizations_DepartmentId",
                table: "EmployeeOrganizations",
                column: "DepartmentId");

            // --- Step 3: foreign keys.
            //             EmployerProfiles->Departments is SetNull — deleting a Department must
            //             never cascade into deleting the Employers assigned to it; they simply
            //             become unassigned. Organizations->EmployerProfiles is NoAction, so this
            //             is the only cascading path into EmployerProfiles — safe.
            //             EmployeeOrganizations->Departments must be NoAction, NOT SetNull:
            //             Organizations already cascades directly into EmployeeOrganizations, and
            //             Departments also cascades from Organizations, so a SetNull hop from
            //             Departments into EmployeeOrganizations would give SQL Server two
            //             cascading paths from Organizations into the same table ("may cause
            //             cycles or multiple cascade paths"), which SQL Server rejects outright. ---

            migrationBuilder.AddForeignKey(
                name: "FK_EmployerProfiles_Departments_DepartmentId",
                table: "EmployerProfiles",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "DepartmentId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeOrganizations_Departments_DepartmentId",
                table: "EmployeeOrganizations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "DepartmentId",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployerProfiles_Departments_DepartmentId",
                table: "EmployerProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeOrganizations_Departments_DepartmentId",
                table: "EmployeeOrganizations");

            migrationBuilder.DropTable(
                name: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_EmployerProfiles_DepartmentId",
                table: "EmployerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeOrganizations_DepartmentId",
                table: "EmployeeOrganizations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "EmployerProfiles");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "EmployeeOrganizations");

            migrationBuilder.DropColumn(
                name: "AdminNotes",
                table: "EmployeeOrganizations");
        }
    }
}
