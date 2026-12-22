using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThaiX.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222143414_AddQuickLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "QuickLinks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "char(36)", nullable: false),
                Title = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                Url = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: false),
                Description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                RowVersion = table.Column<DateTime>(type: "timestamp(6)", rowVersion: true, nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6)"),
                CreatedBy = table.Column<Guid>(type: "char(36)", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "char(36)", nullable: true),
                IsDeleted = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                DeletedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                DeletedBy = table.Column<Guid>(type: "char(36)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuickLinks", x => x.Id);
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_QuickLinks_IsActive",
            table: "QuickLinks",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_QuickLinks_SortOrder",
            table: "QuickLinks",
            column: "SortOrder");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QuickLinks");
    }
}
