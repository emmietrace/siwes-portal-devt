using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiwesPortal.Api.Migrations
{
    /// <inheritdoc />
    public partial class SyncDeletedLogbookTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
           
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_LogbookRecords",
                table: "LogbookRecords");

            migrationBuilder.DropColumn(
                name: "MatricNumber",
                table: "LogbookRecords");

            migrationBuilder.DropColumn(
                name: "PrimarySkillCategory",
                table: "LogbookRecords");

            migrationBuilder.DropColumn(
                name: "SupervisorComments",
                table: "LogbookRecords");

            migrationBuilder.RenameTable(
                name: "LogbookRecords",
                newName: "LogbookEntries");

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

            migrationBuilder.AddPrimaryKey(
                name: "PK_LogbookEntries",
                table: "LogbookEntries",
                column: "Id");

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
