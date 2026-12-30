using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Storeasy.Domain.JsonModels;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261230221413_MarketingSites : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MarketingSites",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: true),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ProjectId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ProjectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ProjectOrganizationId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                SearchLatestDate = table.Column<DateOnly>(type: "date", nullable: true),
                SyncedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                SyncError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Highlights = table.Column<SiteHighlights>(type: "jsonb", nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MarketingSites", x => x.Id);
                table.ForeignKey(
                    name: "FK_MarketingSites_Apps_AppId",
                    column: x => x.AppId,
                    principalTable: "Apps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "OpenPanelConnections",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                BaseUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ClientId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                EncryptedSecret = table.Column<byte[]>(type: "bytea", nullable: true),
                EncryptedDataKey = table.Column<byte[]>(type: "bytea", nullable: true),
                KeyVersion = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<byte>(type: "smallint", nullable: false),
                LastVerifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastVerifyError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenPanelConnections", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SiteTrafficDays",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                SiteId = table.Column<int>(type: "integer", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Visits = table.Column<long>(type: "bigint", nullable: false),
                PageViews = table.Column<long>(type: "bigint", nullable: false),
                BounceRate = table.Column<double>(type: "double precision", nullable: false),
                VisitSeconds = table.Column<double>(type: "double precision", nullable: false),
                SearchClicks = table.Column<long>(type: "bigint", nullable: true),
                SearchImpressions = table.Column<long>(type: "bigint", nullable: true),
                SearchPosition = table.Column<double>(type: "double precision", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SiteTrafficDays", x => x.Id);
                table.ForeignKey(
                    name: "FK_SiteTrafficDays_MarketingSites_SiteId",
                    column: x => x.SiteId,
                    principalTable: "MarketingSites",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MarketingSites_AppId",
            table: "MarketingSites",
            column: "AppId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketingSites_OrganizationId_ProjectId",
            table: "MarketingSites",
            columns: new[] { "OrganizationId", "ProjectId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OpenPanelConnections_OrganizationId",
            table: "OpenPanelConnections",
            column: "OrganizationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SiteTrafficDays_OrganizationId_Date",
            table: "SiteTrafficDays",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_SiteTrafficDays_SiteId_Date",
            table: "SiteTrafficDays",
            columns: new[] { "SiteId", "Date" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OpenPanelConnections");

        migrationBuilder.DropTable(
            name: "SiteTrafficDays");

        migrationBuilder.DropTable(
            name: "MarketingSites");
    }
}
