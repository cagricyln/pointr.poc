using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace pointr.poc.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgreSQLMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "Pages",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SiteId = table.Column<int>(type: "integer", nullable: false),
                    Slug = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false, comment: "URL-friendly identifier for the page"),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false, comment: "Soft delete flag for page archival"),
                    UpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "UpdatedUtc stored in UTC"),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PageDrafts",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PageId = table.Column<int>(type: "integer", nullable: false),
                    DraftNumber = table.Column<int>(type: "integer", nullable: false, comment: "Sequential version number within page scope"),
                    Content = table.Column<string>(type: "text", nullable: false, comment: "Draft content body"),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "CreatedUtc stored in UTC")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PageDrafts_Pages_PageId",
                        column: x => x.PageId,
                        principalSchema: "public",
                        principalTable: "Pages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PagePublished",
                schema: "public",
                columns: table => new
                {
                    PageId = table.Column<int>(type: "integer", nullable: false),
                    DraftId = table.Column<int>(type: "integer", nullable: false),
                    PublishedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "PublishedUtc stored in UTC")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagePublished", x => x.PageId);
                    table.ForeignKey(
                        name: "FK_PagePublished_PageDrafts_DraftId",
                        column: x => x.DraftId,
                        principalSchema: "public",
                        principalTable: "PageDrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagePublished_Pages_PageId",
                        column: x => x.PageId,
                        principalSchema: "public",
                        principalTable: "Pages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PageDrafts_PageId",
                schema: "public",
                table: "PageDrafts",
                column: "PageId");

            migrationBuilder.CreateIndex(
                name: "IX_PageDrafts_PageId_DraftNumber",
                schema: "public",
                table: "PageDrafts",
                columns: new[] { "PageId", "DraftNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagePublished_DraftId",
                schema: "public",
                table: "PagePublished",
                column: "DraftId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pages_SiteId_IsArchived",
                schema: "public",
                table: "Pages",
                columns: new[] { "SiteId", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_Pages_SiteId_Slug",
                schema: "public",
                table: "Pages",
                columns: new[] { "SiteId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PagePublished",
                schema: "public");

            migrationBuilder.DropTable(
                name: "PageDrafts",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Pages",
                schema: "public");
        }
    }
}
