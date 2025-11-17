using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ST10434135_PROG6212_POE.Migrations
{
    /// <inheritdoc />
    public partial class HRUserPaidStatusApplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Claims_Lecturers_LecturerId1",
                table: "Claims");

            migrationBuilder.DropForeignKey(
                name: "FK_Claims_Users_LecturerUserId",
                table: "Claims");

            migrationBuilder.DropTable(
                name: "Lecturers");

            migrationBuilder.DropIndex(
                name: "IX_Claims_LecturerId1",
                table: "Claims");

            migrationBuilder.DropIndex(
                name: "IX_Claims_LecturerUserId",
                table: "Claims");

            migrationBuilder.DropColumn(
                name: "LecturerId1",
                table: "Claims");

            migrationBuilder.DropColumn(
                name: "LecturerUserId",
                table: "Claims");

            migrationBuilder.AddColumn<DateTime>(
                name: "DatePaid",
                table: "Claims",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceNumber",
                table: "Claims",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    InvoiceId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    InvoiceNumber = table.Column<string>(type: "TEXT", nullable: false),
                    LecturerId = table.Column<int>(type: "INTEGER", nullable: false),
                    InvoiceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PeriodStart = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                    TotalHours = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.InvoiceId);
                    table.UniqueConstraint("AK_Invoices_InvoiceNumber", x => x.InvoiceNumber);
                    table.ForeignKey(
                        name: "FK_Invoices_Users_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_InvoiceNumber",
                table: "Claims",
                column: "InvoiceNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_LecturerId",
                table: "Invoices",
                column: "LecturerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Claims_Invoices_InvoiceNumber",
                table: "Claims",
                column: "InvoiceNumber",
                principalTable: "Invoices",
                principalColumn: "InvoiceNumber",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Claims_Invoices_InvoiceNumber",
                table: "Claims");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Claims_InvoiceNumber",
                table: "Claims");

            migrationBuilder.DropColumn(
                name: "DatePaid",
                table: "Claims");

            migrationBuilder.DropColumn(
                name: "InvoiceNumber",
                table: "Claims");

            migrationBuilder.AddColumn<int>(
                name: "LecturerId1",
                table: "Claims",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LecturerUserId",
                table: "Claims",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Lecturers",
                columns: table => new
                {
                    LecturerId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HourlyRate = table.Column<decimal>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lecturers", x => x.LecturerId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_LecturerId1",
                table: "Claims",
                column: "LecturerId1");

            migrationBuilder.CreateIndex(
                name: "IX_Claims_LecturerUserId",
                table: "Claims",
                column: "LecturerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Claims_Lecturers_LecturerId1",
                table: "Claims",
                column: "LecturerId1",
                principalTable: "Lecturers",
                principalColumn: "LecturerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Claims_Users_LecturerUserId",
                table: "Claims",
                column: "LecturerUserId",
                principalTable: "Users",
                principalColumn: "UserId");
        }
    }
}
