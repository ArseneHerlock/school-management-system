using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewsService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitNewsService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "nhan_sus",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ho_ten = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    chuc_vu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nhan_sus", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tin_tucs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tieu_de = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    tom_tat = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    pham_vi = table.Column<int>(type: "integer", nullable: false),
                    trang_thai = table.Column<int>(type: "integer", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ngay_cap_nhat = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ngay_xuat_ban = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    nhan_su_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tin_tucs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "chi_tiet_tin_tucs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tin_tuc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    noi_dung = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chi_tiet_tin_tucs", x => x.id);
                    table.ForeignKey(
                        name: "FK_chi_tiet_tin_tucs_tin_tucs_tin_tuc_id",
                        column: x => x.tin_tuc_id,
                        principalTable: "tin_tucs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "medias",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tin_tuc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ten_file = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    duong_dan = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    kieu_file = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    kich_thuoc = table.Column<long>(type: "bigint", nullable: false),
                    ngay_tai = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medias", x => x.id);
                    table.ForeignKey(
                        name: "FK_medias_tin_tucs_tin_tuc_id",
                        column: x => x.tin_tuc_id,
                        principalTable: "tin_tucs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_chi_tiet_tin_tucs_tin_tuc_id",
                table: "chi_tiet_tin_tucs",
                column: "tin_tuc_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_medias_tin_tuc_id",
                table: "medias",
                column: "tin_tuc_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhan_sus_email",
                table: "nhan_sus",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tin_tucs_ngay_tao",
                table: "tin_tucs",
                column: "ngay_tao");

            migrationBuilder.CreateIndex(
                name: "ix_tin_tucs_nhan_su_id",
                table: "tin_tucs",
                column: "nhan_su_id");

            migrationBuilder.CreateIndex(
                name: "ix_tin_tucs_pham_vi",
                table: "tin_tucs",
                column: "pham_vi");

            migrationBuilder.CreateIndex(
                name: "ix_tin_tucs_trang_thai",
                table: "tin_tucs",
                column: "trang_thai");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chi_tiet_tin_tucs");

            migrationBuilder.DropTable(
                name: "medias");

            migrationBuilder.DropTable(
                name: "nhan_sus");

            migrationBuilder.DropTable(
                name: "tin_tucs");
        }
    }
}
