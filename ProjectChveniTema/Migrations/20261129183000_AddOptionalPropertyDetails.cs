using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProjectChveniTema.Data;

#nullable disable

namespace ProjectChveniTema.Migrations;

[DbContext(typeof(DataBase))]
[Migration("20261129183000_AddOptionalPropertyDetails")]
public partial class AddOptionalPropertyDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Bathrooms",
            table: "Products",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "LandAreaM2",
            table: "Products",
            type: "decimal(10,2)",
            precision: 10,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "YearBuilt",
            table: "Products",
            type: "int",
            nullable: true);

        migrationBuilder.Sql("""
            INSERT INTO [Categories] ([Id], [CategoryName], [CreatedAt], [UpdatedAt], [IsDeleted])
            SELECT NEWID(), seed.[CategoryName], SYSUTCDATETIME(), SYSUTCDATETIME(), 0
            FROM (VALUES
                (N'Apartment'),
                (N'House'),
                (N'Cottage'),
                (N'Land'),
                (N'Commercial'),
                (N'Office'),
                (N'Warehouse'),
                (N'Hotel'),
                (N'Garage'),
                (N'Other')
            ) AS seed([CategoryName])
            WHERE NOT EXISTS (
                SELECT 1
                FROM [Categories] AS existing
                WHERE existing.[CategoryName] = seed.[CategoryName]
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Bathrooms", table: "Products");
        migrationBuilder.DropColumn(name: "LandAreaM2", table: "Products");
        migrationBuilder.DropColumn(name: "YearBuilt", table: "Products");
    }
}
