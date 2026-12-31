using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Storeasy.Domain.Analytics;

#nullable disable

namespace Storeasy.Api.Migrations;

/// <inheritdoc />
public partial class _20261230234228_MarketingProjects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "FollowProjects",
            table: "OpenPanelConnections",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "IgnoredProjectIds",
            table: "OpenPanelConnections",
            type: "jsonb",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "MarketingProjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrganizationId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Parts = table.Column<List<MarketingPart>>(type: "jsonb", nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatorUserName = table.Column<string>(type: "text", nullable: true),
                LastModificationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastModifierUserName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MarketingProjects", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MarketingProjects_OrganizationId_Name",
            table: "MarketingProjects",
            columns: new[] { "OrganizationId", "Name" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MarketingProjects");

        migrationBuilder.DropColumn(
            name: "FollowProjects",
            table: "OpenPanelConnections");

        migrationBuilder.DropColumn(
            name: "IgnoredProjectIds",
            table: "OpenPanelConnections");
    }
}
