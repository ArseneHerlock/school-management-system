using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevelopmentService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialDevelopment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""DevelopmentDomains"" (
    ""Id"" uuid NOT NULL,
    ""Code"" character varying(64) NOT NULL,
    ""Name"" character varying(200) NOT NULL,
    ""Description"" text,
    ""IsActive"" boolean NOT NULL,
    CONSTRAINT ""PK_DevelopmentDomains"" PRIMARY KEY (""Id"")
);

CREATE TABLE IF NOT EXISTS ""DevelopmentCriteria"" (
    ""Id"" uuid NOT NULL,
    ""DevelopmentDomainId"" uuid NOT NULL,
    ""Code"" text NOT NULL,
    ""Name"" character varying(300) NOT NULL,
    ""Description"" text,
    ""IsActive"" boolean NOT NULL,
    CONSTRAINT ""PK_DevelopmentCriteria"" PRIMARY KEY (""Id""),
    CONSTRAINT ""FK_DevelopmentCriteria_DevelopmentDomains_DevelopmentDomainId"" FOREIGN KEY (""DevelopmentDomainId"") REFERENCES ""DevelopmentDomains"" (""Id"") ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS ""ChildDevelopmentAssessments"" (
    ""Id"" uuid NOT NULL,
    ""ChildId"" uuid NOT NULL,
    ""DevelopmentCriterionId"" uuid NOT NULL,
    ""Result"" boolean NOT NULL,
    ""AssessmentMethod"" character varying(64) NOT NULL,
    ""ActivityId"" uuid,
    ""Evidence"" text,
    ""Comment"" text,
    ""AssessedBy"" uuid NOT NULL,
    ""AssessedAt"" timestamp with time zone NOT NULL,
    CONSTRAINT ""PK_ChildDevelopmentAssessments"" PRIMARY KEY (""Id"")
);

CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DevelopmentDomains_Code"" ON ""DevelopmentDomains"" (""Code"");

CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DevelopmentCriteria_Code"" ON ""DevelopmentCriteria"" (""Code"");

CREATE INDEX IF NOT EXISTS ""IX_DevelopmentCriteria_DevelopmentDomainId"" ON ""DevelopmentCriteria"" (""DevelopmentDomainId"");

CREATE INDEX IF NOT EXISTS ""IX_ChildDevelopmentAssessments_ChildId_DevelopmentCriterionId_~"" ON ""ChildDevelopmentAssessments"" (""ChildId"", ""DevelopmentCriterionId"", ""AssessedAt"");
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChildDevelopmentAssessments");

            migrationBuilder.DropTable(
                name: "DevelopmentCriteria");

            migrationBuilder.DropTable(
                name: "DevelopmentDomains");
        }
    }
}
