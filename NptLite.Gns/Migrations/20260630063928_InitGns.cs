using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NptLite.Gns.Migrations
{
    /// <inheritdoc />
    public partial class InitGns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Taxpayers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tin = table.Column<string>(type: "TEXT", maxLength: 14, nullable: false),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Taxpayers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Npts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Number = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    TaxpayerId = table.Column<int>(type: "INTEGER", nullable: false),
                    DebtSum = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    PaidSum = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Npts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Npts_Taxpayers_TaxpayerId",
                        column: x => x.TaxpayerId,
                        principalTable: "Taxpayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Npts_Number",
                table: "Npts",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Npts_TaxpayerId",
                table: "Npts",
                column: "TaxpayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Taxpayers_Tin",
                table: "Taxpayers",
                column: "Tin",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Npts");

            migrationBuilder.DropTable(
                name: "Taxpayers");
        }
    }
}
