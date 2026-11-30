using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProjectChveniTema.Data;

#nullable disable

namespace ProjectChveniTema.Migrations;

[DbContext(typeof(DataBase))]
[Migration("20261129164000_AddPublicListingIndexes")]
public partial class AddPublicListingIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Products_Status_City",
            table: "Products",
            columns: new[] { "Status", "City" });

        migrationBuilder.CreateIndex(
            name: "IX_Products_Status_PropertyType",
            table: "Products",
            columns: new[] { "Status", "PropertyType" });

        migrationBuilder.CreateIndex(
            name: "IX_Products_Status_IsPromoted_PromotedUntil_PublishedAt",
            table: "Products",
            columns: new[] { "Status", "IsPromoted", "PromotedUntil", "PublishedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Products_Status_City",
            table: "Products");

        migrationBuilder.DropIndex(
            name: "IX_Products_Status_PropertyType",
            table: "Products");

        migrationBuilder.DropIndex(
            name: "IX_Products_Status_IsPromoted_PromotedUntil_PublishedAt",
            table: "Products");
    }
}
