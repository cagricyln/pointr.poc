using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pointr.poc.Migrations
{
    public partial class ChangeSiteIdToGuid : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pages_SiteId_IsArchived",
                schema: "public",
                table: "Pages");

            migrationBuilder.DropIndex(
                name: "IX_Pages_SiteId_Slug",
                schema: "public", 
                table: "Pages");

            migrationBuilder.Sql("DELETE FROM \"public\".\"Pages\";");
            
            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "public",
                table: "Pages");
                
            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "public",
                table: "Pages",
                type: "uuid",
                nullable: false);
                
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

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pages_SiteId_IsArchived",
                schema: "public",
                table: "Pages");

            migrationBuilder.DropIndex(
                name: "IX_Pages_SiteId_Slug",
                schema: "public",
                table: "Pages");

            migrationBuilder.Sql("DELETE FROM \"public\".\"Pages\";");
            
            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "public",
                table: "Pages");
                
            migrationBuilder.AddColumn<int>(
                name: "SiteId",
                schema: "public",
                table: "Pages",
                type: "integer",
                nullable: false);
                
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
    }
}
