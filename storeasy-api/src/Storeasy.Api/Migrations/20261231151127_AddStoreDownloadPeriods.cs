using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261231151127_AddStoreDownloadPeriods : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "DownloadsReadThrough",
            table: "StoreMetricFeeds",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "DownloadsReadThrough",
            table: "RevenueFeeds",
            type: "date",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StoreDownloadPeriods",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                Store = table.Column<byte>(type: "smallint", nullable: false),
                AppExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                From = table.Column<DateOnly>(type: "date", nullable: false),
                To = table.Column<DateOnly>(type: "date", nullable: false),
                Downloads = table.Column<long>(type: "bigint", nullable: false),
                UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StoreDownloadPeriods", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StoreDownloadPeriods_OrganizationId_Store_AppExternalId_From",
            table: "StoreDownloadPeriods",
            columns: new[] { "OrganizationId", "Store", "AppExternalId", "From" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StoreDownloadPeriods");

        migrationBuilder.DropColumn(
            name: "DownloadsReadThrough",
            table: "StoreMetricFeeds");

        migrationBuilder.DropColumn(
            name: "DownloadsReadThrough",
            table: "RevenueFeeds");
    }
}
