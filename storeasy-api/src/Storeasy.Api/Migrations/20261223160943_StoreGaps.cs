using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261223160943_StoreGaps : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RevenueCatConnections_OrganizationId",
            table: "RevenueCatConnections");

        migrationBuilder.AddColumn<string>(
            name: "SubscriptionError",
            table: "RevenueFeeds",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "SubscriptionLatestDate",
            table: "RevenueFeeds",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "SubscriptionReadDate",
            table: "RevenueFeeds",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ConnectionId",
            table: "RevenueCatProjectLinks",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "KeyHash",
            table: "RevenueCatConnections",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Name",
            table: "RevenueCatConnections",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        // An organization had one RevenueCat key: it gets a name, and its project links point to it.
        migrationBuilder.Sql("""
            UPDATE "RevenueCatConnections" SET "Name" = 'RevenueCat' WHERE "Name" = '';
            UPDATE "RevenueCatProjectLinks" l SET "ConnectionId" = c."Id" FROM "RevenueCatConnections" c WHERE c."OrganizationId" = l."OrganizationId";
            """);

        migrationBuilder.CreateTable(
            name: "EasSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                BlockPaidBuilds = table.Column<bool>(type: "boolean", nullable: false),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EasSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "MsSavedDrafts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StoreAppId = table.Column<int>(type: "integer", nullable: false),
                Target = table.Column<byte>(type: "smallint", nullable: false),
                FlightId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                AddonStoreId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                OldSubmissionId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                NewSubmissionId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                StoreJobId = table.Column<long>(type: "bigint", nullable: false),
                State = table.Column<byte>(type: "smallint", nullable: false),
                EncryptedContent = table.Column<byte[]>(type: "bytea", nullable: true),
                EncryptedDataKey = table.Column<byte[]>(type: "bytea", nullable: true),
                KeyVersion = table.Column<int>(type: "integer", nullable: false),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MsSavedDrafts", x => x.Id);
                table.ForeignKey(
                    name: "FK_MsSavedDrafts_StoreApps_StoreAppId",
                    column: x => x.StoreAppId,
                    principalTable: "StoreApps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RevenueSubscriptionDays",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StoreConnectionId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: true),
                StoreAppId = table.Column<int>(type: "integer", nullable: true),
                AppExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SubscriptionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SubscriptionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Duration = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                CustomerCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                ProceedsCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                ActiveSubscriptions = table.Column<long>(type: "bigint", nullable: false),
                ActiveTrials = table.Column<long>(type: "bigint", nullable: false),
                PaidOffers = table.Column<long>(type: "bigint", nullable: false),
                MarketingOptIns = table.Column<long>(type: "bigint", nullable: false),
                BillingRetry = table.Column<long>(type: "bigint", nullable: false),
                GracePeriod = table.Column<long>(type: "bigint", nullable: false),
                PricedSubscriptions = table.Column<long>(type: "bigint", nullable: false),
                MonthlyProceeds = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                MonthlySales = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueSubscriptionDays", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevenueSubscriptionEvents",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                StoreConnectionId = table.Column<int>(type: "integer", nullable: false),
                AppId = table.Column<int>(type: "integer", nullable: true),
                StoreAppId = table.Column<int>(type: "integer", nullable: true),
                AppExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SubscriptionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SubscriptionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Event = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                OfferType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Paid = table.Column<bool>(type: "boolean", nullable: false),
                Quantity = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevenueSubscriptionEvents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatProjectLinks_ConnectionId",
            table: "RevenueCatProjectLinks",
            column: "ConnectionId");

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatConnections_OrganizationId_KeyHash",
            table: "RevenueCatConnections",
            columns: new[] { "OrganizationId", "KeyHash" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatConnections_OrganizationId_Name",
            table: "RevenueCatConnections",
            columns: new[] { "OrganizationId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EasSettings_OrganizationId",
            table: "EasSettings",
            column: "OrganizationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MsSavedDrafts_OrganizationId",
            table: "MsSavedDrafts",
            column: "OrganizationId");

        migrationBuilder.CreateIndex(
            name: "IX_MsSavedDrafts_StoreAppId_State",
            table: "MsSavedDrafts",
            columns: new[] { "StoreAppId", "State" });

        migrationBuilder.CreateIndex(
            name: "IX_MsSavedDrafts_StoreJobId",
            table: "MsSavedDrafts",
            column: "StoreJobId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueSubscriptionDays_OrganizationId_Date",
            table: "RevenueSubscriptionDays",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueSubscriptionDays_StoreConnectionId_Date_AppExternalI~",
            table: "RevenueSubscriptionDays",
            columns: new[] { "StoreConnectionId", "Date", "AppExternalId", "SubscriptionId", "CustomerCurrency", "ProceedsCurrency" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevenueSubscriptionEvents_OrganizationId_Date",
            table: "RevenueSubscriptionEvents",
            columns: new[] { "OrganizationId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_RevenueSubscriptionEvents_StoreConnectionId_Date_AppExterna~",
            table: "RevenueSubscriptionEvents",
            columns: new[] { "StoreConnectionId", "Date", "AppExternalId", "SubscriptionId", "Event", "OfferType", "Paid" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EasSettings");

        migrationBuilder.DropTable(
            name: "MsSavedDrafts");

        migrationBuilder.DropTable(
            name: "RevenueSubscriptionDays");

        migrationBuilder.DropTable(
            name: "RevenueSubscriptionEvents");

        migrationBuilder.DropIndex(
            name: "IX_RevenueCatProjectLinks_ConnectionId",
            table: "RevenueCatProjectLinks");

        migrationBuilder.DropIndex(
            name: "IX_RevenueCatConnections_OrganizationId_KeyHash",
            table: "RevenueCatConnections");

        migrationBuilder.DropIndex(
            name: "IX_RevenueCatConnections_OrganizationId_Name",
            table: "RevenueCatConnections");

        migrationBuilder.DropColumn(
            name: "SubscriptionError",
            table: "RevenueFeeds");

        migrationBuilder.DropColumn(
            name: "SubscriptionLatestDate",
            table: "RevenueFeeds");

        migrationBuilder.DropColumn(
            name: "SubscriptionReadDate",
            table: "RevenueFeeds");

        migrationBuilder.DropColumn(
            name: "ConnectionId",
            table: "RevenueCatProjectLinks");

        migrationBuilder.DropColumn(
            name: "KeyHash",
            table: "RevenueCatConnections");

        migrationBuilder.DropColumn(
            name: "Name",
            table: "RevenueCatConnections");

        migrationBuilder.CreateIndex(
            name: "IX_RevenueCatConnections_OrganizationId",
            table: "RevenueCatConnections",
            column: "OrganizationId",
            unique: true);
    }
}
