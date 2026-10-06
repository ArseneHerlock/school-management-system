using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HealthService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChiSoSucKhoe",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HocSinhId = table.Column<Guid>(type: "uuid", nullable: false),
                    NgayDo = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CanNang = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ChieuCao = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    VongDau = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    VongNguc = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    GhiChu = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiSoSucKhoe", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChiSoSucKhoe_HocSinhId_NgayDo",
                table: "ChiSoSucKhoe",
                columns: new[] { "HocSinhId", "NgayDo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiSoSucKhoe");
        }
    }
}
