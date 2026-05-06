using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiwesPortal.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSupNameandEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IndustrySupervisorName",
                table: "Scafs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SupervisorEmail",
                table: "Scafs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IndustrySupervisorName",
                table: "Scafs");

            migrationBuilder.DropColumn(
                name: "SupervisorEmail",
                table: "Scafs");
        }
    }
}
