using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerCrafter.Data.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Pure data migration — no schema/model change. Renames the "Admin" role value to
    /// "PlatformAdmin" on every existing Users row, matching the Enterprise Architecture
    /// Refactor's role rename ([Authorize(Roles = "PlatformAdmin")] on AdminController, from
    /// this same phase). On a database with no "Admin" rows yet, this is a no-op.
    /// </summary>
    public partial class RenameAdminRoleToPlatformAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [Users] SET [Role] = 'PlatformAdmin' WHERE [Role] = 'Admin';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [Users] SET [Role] = 'Admin' WHERE [Role] = 'PlatformAdmin';");
        }
    }
}
