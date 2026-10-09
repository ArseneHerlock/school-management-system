using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LearningService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialLearning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "good_child_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    TeacherComment = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    ParentFeedback = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_good_child_records", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "learning_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityId = table.Column<Guid>(type: "uuid", nullable: true),
                    MediaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_learning_products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "good_child_flowers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GoodChildRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    FlowerDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FlowerType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AwardedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RevokedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RedemptionKey = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_good_child_flowers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_good_child_flowers_good_child_records_GoodChildRecordId",
                        column: x => x.GoodChildRecordId,
                        principalTable: "good_child_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_good_child_flowers_GoodChildRecordId_FlowerDate_FlowerType",
                table: "good_child_flowers",
                columns: new[] { "GoodChildRecordId", "FlowerDate", "FlowerType" });

            migrationBuilder.CreateIndex(
                name: "IX_good_child_flowers_RedemptionKey",
                table: "good_child_flowers",
                column: "RedemptionKey",
                unique: true,
                filter: "\"RedemptionKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_good_child_records_ChildId_Year_Month",
                table: "good_child_records",
                columns: new[] { "ChildId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_learning_products_ChildId_CreatedAtUtc",
                table: "learning_products",
                columns: new[] { "ChildId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_learning_products_MediaId",
                table: "learning_products",
                column: "MediaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "good_child_flowers");

            migrationBuilder.DropTable(
                name: "learning_products");

            migrationBuilder.DropTable(
                name: "good_child_records");
        }
    }
}
