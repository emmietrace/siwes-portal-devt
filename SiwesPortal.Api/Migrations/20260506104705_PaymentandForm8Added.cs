using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiwesPortal.Api.Migrations
{
    /// <inheritdoc />
    public partial class PaymentandForm8Added : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MasterList_MatricNumber",
                table: "MasterList");

            migrationBuilder.AlterColumn<string>(
                name: "MatricNumber",
                table: "MasterList",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateTable(
                name: "Form8Records",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatricNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StudentFullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ScafId = table.Column<int>(type: "int", nullable: false),
                    EmployerId = table.Column<int>(type: "int", nullable: false),
                    EmployerName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstitutionName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ScoreTechnicalKnowledge = table.Column<int>(type: "int", nullable: false),
                    ScorePracticalSkills = table.Column<int>(type: "int", nullable: false),
                    ScoreProfessionalism = table.Column<int>(type: "int", nullable: false),
                    ScoreTeamwork = table.Column<int>(type: "int", nullable: false),
                    ScoreInitiative = table.Column<int>(type: "int", nullable: false),
                    ScoreCommunication = table.Column<int>(type: "int", nullable: false),
                    OverallScore = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    GradeBand = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EmployerRemarks = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SupervisorName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SupervisorDesignation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EmployerSignatureDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InstitutionSupervisorName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InstitutionRemarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InstitutionSignatureDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Form8Records", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchReference = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AreaOffice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AcademicYear = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TotalBeneficiaries = table.Column<int>(type: "int", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedByEmail = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ApprovedByEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateApproved = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentBatchItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentBatchId = table.Column<int>(type: "int", nullable: false),
                    MatricNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StudentFullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstitutionName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AccountNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsExcluded = table.Column<bool>(type: "bit", nullable: false),
                    ExclusionReason = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentBatchItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentBatchItems_PaymentBatches_PaymentBatchId",
                        column: x => x.PaymentBatchId,
                        principalTable: "PaymentBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Form8Records_ScafId",
                table: "Form8Records",
                column: "ScafId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentBatches_BatchReference",
                table: "PaymentBatches",
                column: "BatchReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentBatchItems_PaymentBatchId",
                table: "PaymentBatchItems",
                column: "PaymentBatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Form8Records");

            migrationBuilder.DropTable(
                name: "PaymentBatchItems");

            migrationBuilder.DropTable(
                name: "PaymentBatches");

            migrationBuilder.AlterColumn<string>(
                name: "MatricNumber",
                table: "MasterList",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_MasterList_MatricNumber",
                table: "MasterList",
                column: "MatricNumber");
        }
    }
}
