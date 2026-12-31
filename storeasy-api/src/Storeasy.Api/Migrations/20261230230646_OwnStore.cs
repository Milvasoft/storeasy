using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261230230646_OwnStore : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StorefrontDownloadDays",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: false),
                VersionCode = table.Column<long>(type: "bigint", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Downloads = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StorefrontDownloadDays", x => x.Id);
                table.ForeignKey(
                    name: "FK_StorefrontDownloadDays_Apps_AppId",
                    column: x => x.AppId,
                    principalTable: "Apps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Storefronts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                Slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Storefronts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Storefronts_Organizations_OrganizationId",
                    column: x => x.OrganizationId,
                    principalTable: "Organizations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StorefrontApps",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StorefrontId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: false),
                Slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Summary = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Visibility = table.Column<byte>(type: "smallint", nullable: false),
                ShareKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                IconKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                ScreenshotAssetIds = table.Column<List<long>>(type: "bigint[]", nullable: true),
                PackageName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                CurrentReleaseId = table.Column<int>(type: "integer", nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StorefrontApps", x => x.Id);
                table.ForeignKey(
                    name: "FK_StorefrontApps_Apps_AppId",
                    column: x => x.AppId,
                    principalTable: "Apps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StorefrontApps_Storefronts_StorefrontId",
                    column: x => x.StorefrontId,
                    principalTable: "Storefronts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StorefrontReleases",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StorefrontAppId = table.Column<int>(type: "integer", nullable: false),
                ArtifactSessionId = table.Column<long>(type: "bigint", nullable: false),
                VersionName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                VersionCode = table.Column<long>(type: "bigint", nullable: false),
                MinSdk = table.Column<int>(type: "integer", nullable: true),
                Signers = table.Column<List<string>>(type: "text[]", nullable: true),
                Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                PublishedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                PublishedByUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StorefrontReleases", x => x.Id);
                table.ForeignKey(
                    name: "FK_StorefrontReleases_ArtifactSessions_ArtifactSessionId",
                    column: x => x.ArtifactSessionId,
                    principalTable: "ArtifactSessions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StorefrontReleases_StorefrontApps_StorefrontAppId",
                    column: x => x.StorefrontAppId,
                    principalTable: "StorefrontApps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontApps_AppId",
            table: "StorefrontApps",
            column: "AppId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontApps_OrganizationId",
            table: "StorefrontApps",
            column: "OrganizationId");

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontApps_StorefrontId_Slug",
            table: "StorefrontApps",
            columns: new[] { "StorefrontId", "Slug" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontDownloadDays_AppId_VersionCode_Date",
            table: "StorefrontDownloadDays",
            columns: new[] { "AppId", "VersionCode", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontDownloadDays_OrganizationId_Date",
            table: "StorefrontDownloadDays",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontReleases_ArtifactSessionId",
            table: "StorefrontReleases",
            column: "ArtifactSessionId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontReleases_OrganizationId",
            table: "StorefrontReleases",
            column: "OrganizationId");

        migrationBuilder.CreateIndex(
            name: "IX_StorefrontReleases_StorefrontAppId_VersionCode",
            table: "StorefrontReleases",
            columns: new[] { "StorefrontAppId", "VersionCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Storefronts_OrganizationId",
            table: "Storefronts",
            column: "OrganizationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Storefronts_Slug",
            table: "Storefronts",
            column: "Slug",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StorefrontDownloadDays");

        migrationBuilder.DropTable(
            name: "StorefrontReleases");

        migrationBuilder.DropTable(
            name: "StorefrontApps");

        migrationBuilder.DropTable(
            name: "Storefronts");
    }
}
