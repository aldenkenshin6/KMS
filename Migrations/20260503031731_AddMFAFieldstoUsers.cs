using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMS_Project.Migrations
{
    /// <inheritdoc />
    public partial class AddMFAFieldstoUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "mfa_enabled",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "phone_number",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "mfa_enabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "phone_number",
                table: "Users");
        }
    }
}
