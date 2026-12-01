using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Storeasy.Domain.JsonModels;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261201114314_AddDashboardRevenue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "VendorNumber",
            table: "StoreConnections",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ReportingCurrency",
            table: "Organizations",
            type: "character varying(3)",
            maxLength: 3,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ExchangeRates",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                PerEuro = table.Column<decimal>(type: "numeric(18,6)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExchangeRates", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueCatConnections",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                Fingerprint = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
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
                table.PrimaryKey("PK_RevenueCatConnections", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueCatProjectLinks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: false),
                ProjectId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ProjectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                SyncedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                SyncError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueCatProjectLinks", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueCatSnapshots",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                Revenue = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                HasOverview = table.Column<bool>(type: "boolean", nullable: false),
                Mrr = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                Revenue28Days = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                ActiveSubscriptions = table.Column<long>(type: "bigint", nullable: true),
                ActiveTrials = table.Column<long>(type: "bigint", nullable: true),
                NewCustomers = table.Column<long>(type: "bigint", nullable: true),
                Metrics = table.Column<List<RevenueCatMetric>>(type: "jsonb", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueCatSnapshots", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueDays",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StoreConnectionId = table.Column<int>(type: "integer", nullable: false),
                Store = table.Column<byte>(type: "smallint", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: true),
                StoreAppId = table.Column<int>(type: "integer", nullable: true),
                AppExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Sku = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ProductType = table.Column<byte>(type: "smallint", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                Units = table.Column<long>(type: "bigint", nullable: false),
                CustomerCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                CustomerAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                ProceedsCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                ProceedsAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                Estimated = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueDays", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueFeeds",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StoreConnectionId = table.Column<int>(type: "integer", nullable: false),
                Store = table.Column<byte>(type: "smallint", nullable: false),
                Status = table.Column<byte>(type: "smallint", nullable: false),
                LastFetchedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastSucceededDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EarliestDataDate = table.Column<DateOnly>(type: "date", nullable: true),
                LatestDataDate = table.Column<DateOnly>(type: "date", nullable: true),
                LastError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                LastJobId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueFeeds", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeRates_Date_Currency",
            table: "ExchangeRates",
            columns: new[] { "Date", "Currency" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatConnections_OrganizationId",
            table: "RevenueCatConnections",
            column: "OrganizationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatProjectLinks_AppId",
            table: "RevenueCatProjectLinks",
            column: "AppId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatProjectLinks_OrganizationId",
            table: "RevenueCatProjectLinks",
            column: "OrganizationId");

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatSnapshots_AppId_Date",
            table: "RevenueCatSnapshots",
            columns: new[] { "AppId", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatSnapshots_OrganizationId_Date",
            table: "RevenueCatSnapshots",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueDays_AppId_Date",
            table: "RevenueDays",
            columns: new[] { "AppId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueDays_OrganizationId_Date",
            table: "RevenueDays",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueDays_StoreConnectionId_Date",
            table: "RevenueDays",
            columns: new[] { "StoreConnectionId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueDays_StoreConnectionId_Date_Country_ProductType_AppE~",
            table: "RevenueDays",
            columns: new[] { "StoreConnectionId", "Date", "Country", "ProductType", "AppExternalId", "Sku", "CustomerCurrency", "ProceedsCurrency", "Estimated" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueFeeds_OrganizationId",
            table: "RevenueFeeds",
            column: "OrganizationId");

        migrationBuilder.CreateIndex(
            name: "IX_RevenueFeeds_StoreConnectionId",
            table: "RevenueFeeds",
            column: "StoreConnectionId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExchangeRates");

        migrationBuilder.DropTable(
            name: "RevenueCatConnections");

        migrationBuilder.DropTable(
            name: "RevenueCatProjectLinks");

        migrationBuilder.DropTable(
            name: "RevenueCatSnapshots");

        migrationBuilder.DropTable(
            name: "RevenueDays");

        migrationBuilder.DropTable(
            name: "RevenueFeeds");

        migrationBuilder.DropColumn(
            name: "VendorNumber",
            table: "StoreConnections");

        migrationBuilder.DropColumn(
            name: "ReportingCurrency",
            table: "Organizations");
    }
}
