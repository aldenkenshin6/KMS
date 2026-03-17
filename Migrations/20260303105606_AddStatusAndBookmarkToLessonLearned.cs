using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMS_Project.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusAndBookmarkToLessonLearned : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "bookmark_id",
                table: "Lesson_Learneds",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "Lesson_Learneds",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lesson_Learneds_bookmark_id",
                table: "Lesson_Learneds",
                column: "bookmark_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Lesson_Learneds_Bookmarks_bookmark_id",
                table: "Lesson_Learneds",
                column: "bookmark_id",
                principalTable: "Bookmarks",
                principalColumn: "bookmark_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lesson_Learneds_Bookmarks_bookmark_id",
                table: "Lesson_Learneds");

            migrationBuilder.DropIndex(
                name: "IX_Lesson_Learneds_bookmark_id",
                table: "Lesson_Learneds");

            migrationBuilder.DropColumn(
                name: "bookmark_id",
                table: "Lesson_Learneds");

            migrationBuilder.DropColumn(
                name: "status",
                table: "Lesson_Learneds");
        }
    }
}
