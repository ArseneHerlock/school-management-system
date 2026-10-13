using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActivityService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""Activities"" (
    ""Id"" uuid NOT NULL,
    ""Code"" character varying(64) NOT NULL,
    ""Name"" character varying(200) NOT NULL,
    ""Description"" text,
    ""Instructions"" text,
    ""MinAgeMonths"" integer,
    ""MaxAgeMonths"" integer,
    ""IsActive"" boolean NOT NULL,
    ""CreatedAt"" timestamp with time zone NOT NULL,
    CONSTRAINT ""PK_Activities"" PRIMARY KEY (""Id"")
);

CREATE TABLE IF NOT EXISTS ""ActivityDevelopmentCriteria"" (
    ""Id"" uuid NOT NULL,
    ""ActivityId"" uuid NOT NULL,
    ""DevelopmentCriterionId"" uuid NOT NULL,
    ""ObservationGuide"" text,
    CONSTRAINT ""PK_ActivityDevelopmentCriteria"" PRIMARY KEY (""Id""),
    CONSTRAINT ""FK_ActivityDevelopmentCriteria_Activities_ActivityId"" FOREIGN KEY (""ActivityId"") REFERENCES ""Activities"" (""Id"") ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Activities_Code"" ON ""Activities"" (""Code"");

CREATE UNIQUE INDEX IF NOT EXISTS ""IX_ActivityDevelopmentCriteria_ActivityId_DevelopmentCriterion~"" ON ""ActivityDevelopmentCriteria"" (""ActivityId"", ""DevelopmentCriterionId"");
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityDevelopmentCriteria");

            migrationBuilder.DropTable(
                name: "Activities");
        }
    }
}
