using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Lop",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenLop = table.Column<string>(type: "text", nullable: false),
                    SiSo = table.Column<int>(type: "integer", nullable: false),
                    NamHoc = table.Column<string>(type: "text", nullable: false),
                    GiaoVienChuNhiemId = table.Column<Guid>(type: "uuid", nullable: false),
                    KhoiId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lop", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HocSinhLop",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HocSinhId = table.Column<Guid>(type: "uuid", nullable: false),
                    LopId = table.Column<Guid>(type: "uuid", nullable: false),
                    NgayVaoLop = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HocSinhLop", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HocSinhLop_Lop_LopId",
                        column: x => x.LopId,
                        principalTable: "Lop",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HocSinhLop_LopId",
                table: "HocSinhLop",
                column: "LopId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HocSinhLop");

            migrationBuilder.DropTable(
                name: "Lop");
        }
    }
}
