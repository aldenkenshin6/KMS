using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMS_Project.Migrations
{
    /// <inheritdoc />
    public partial class addBookMarkID : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "bookmark_id",
                table: "Best_Practices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Best_Practices_bookmark_id",
                table: "Best_Practices",
                column: "bookmark_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Best_Practices_Bookmarks_bookmark_id",
                table: "Best_Practices",
                column: "bookmark_id",
                principalTable: "Bookmarks",
                principalColumn: "bookmark_id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Best_Practices_Bookmarks_bookmark_id",
                table: "Best_Practices");

            migrationBuilder.DropIndex(
                name: "IX_Best_Practices_bookmark_id",
                table: "Best_Practices");

            migrationBuilder.DropColumn(
                name: "bookmark_id",
                table: "Best_Practices");
        }
    }
}
