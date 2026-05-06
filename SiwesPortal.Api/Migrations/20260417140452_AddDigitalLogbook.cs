using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiwesPortal.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDigitalLogbook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatricNumber",
                table: "LogbookEntries");

            migrationBuilder.DropColumn(
                name: "PrimarySkillCategory",
                table: "LogbookEntries");

            migrationBuilder.DropColumn(
                name: "SupervisorComments",
                table: "LogbookEntries");

            migrationBuilder.RenameColumn(
                name: "WeekStartDate",
                table: "LogbookEntries",
                newName: "StartDate");

            migrationBuilder.RenameColumn(
                name: "WeekEndDate",
                table: "LogbookEntries",
                newName: "EndDate");

            migrationBuilder.RenameColumn(
                name: "TasksPerformed",
                table: "LogbookEntries",
                newName: "TaskPerformed");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "LogbookEntries",
                newName: "Category");

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "LogbookEntries",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_LogbookEntries_StudentId",
                table: "LogbookEntries",
                column: "StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_LogbookEntries_Students_StudentId",
                table: "LogbookEntries",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}