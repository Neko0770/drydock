using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drydock.Data.Database.Migrations;

/// <inheritdoc />
public partial class _20261220170759_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "QueueItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Position = table.Column<int>(type: "INTEGER", nullable: false),
                PackageId = table.Column<string>(type: "TEXT", nullable: false),
                CatalogName = table.Column<string>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                TargetVersion = table.Column<string>(type: "TEXT", nullable: true),
                State = table.Column<string>(type: "TEXT", nullable: false),
                Message = table.Column<string>(type: "TEXT", nullable: true),
                Attempts = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QueueItems", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "UpdateRules",
            columns: table => new
            {
                PackageId = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                PackageName = table.Column<string>(type: "TEXT", nullable: false),
                Kind = table.Column<string>(type: "TEXT", nullable: false),
                Version = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UpdateRules", x => x.PackageId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_QueueItems_Position",
            table: "QueueItems",
            column: "Position");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QueueItems");

        migrationBuilder.DropTable(
            name: "UpdateRules");
    }
}
