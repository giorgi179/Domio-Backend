using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProjectChveniTema.Migrations
{
    /// <inheritdoc />
    public partial class AddListingVipWallet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Balances_Users_UserId",
                table: "Balances");

            migrationBuilder.AddColumn<DateTime>(
                name: "ListingVipExpiresAt",
                table: "Products",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListingVipLevel",
                table: "Products",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListingVipPackageCode",
                table: "Products",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListingVipPlacement",
                table: "Products",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BalanceTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BalanceTransactions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ListingVipPackages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    BenefitDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Placement = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsOrderable = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ListingVipPackages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WalletTopUps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WalletTopUps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WalletTopUps_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ListingPackageOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageCodeSnapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PackageNameSnapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    BenefitDescriptionSnapshot = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PlacementSnapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ListingPackageOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ListingPackageOrders_ListingVipPackages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "ListingVipPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ListingPackageOrders_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ListingPackageOrders_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ListingVipPackages",
                columns: new[] { "Id", "BenefitDescription", "Code", "Currency", "DurationDays", "IsActive", "IsOrderable", "Level", "Name", "Placement", "Price", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9001"), "Standard listing publication with no promotion benefit.", "basic", "GEL", 0, true, true, "Basic", "Basic", "Standard listing", 0.20m, 0 },
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9002"), "Bronze promotion for this listing.", "bronze", "GEL", 30, true, true, "Bronze", "Bronze", "Standard listings", 15m, 1 },
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9003"), "Silver promotion for this listing.", "silver", "GEL", 30, true, true, "Silver", "Silver", "Standard listings", 30m, 2 },
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9004"), "Gold promotion for this listing.", "gold", "GEL", 30, true, true, "Gold", "Gold", "Standard listings", 60m, 3 },
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9005"), "Featured near the bottom of the homepage.", "platinum", "GEL", 30, true, true, "Platinum", "Platinum", "Homepage bottom", 120m, 4 },
                    { new Guid("96d8cb37-7d09-4a47-8998-8ee2a3ae9006"), "Featured at the top of the homepage, directly under filters.", "diamond", "GEL", 30, true, true, "Diamond", "Diamond", "Homepage top below filters", 250m, 5 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Status_ListingVipLevel_ListingVipExpiresAt_PublishedAt",
                table: "Products",
                columns: new[] { "Status", "ListingVipLevel", "ListingVipExpiresAt", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransactions_OrderId",
                table: "BalanceTransactions",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransactions_UserId_CreatedAt",
                table: "BalanceTransactions",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ListingPackageOrders_PackageId",
                table: "ListingPackageOrders",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "IX_ListingPackageOrders_ProductId_Status",
                table: "ListingPackageOrders",
                columns: new[] { "ProductId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ListingPackageOrders_ProviderReference",
                table: "ListingPackageOrders",
                column: "ProviderReference");

            migrationBuilder.CreateIndex(
                name: "IX_ListingPackageOrders_UserId_IdempotencyKey",
                table: "ListingPackageOrders",
                columns: new[] { "UserId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ListingPackageOrders_UserId_Status",
                table: "ListingPackageOrders",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ListingVipPackages_Code",
                table: "ListingVipPackages",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ListingVipPackages_IsActive_SortOrder",
                table: "ListingVipPackages",
                columns: new[] { "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WalletTopUps_ProviderReference",
                table: "WalletTopUps",
                column: "ProviderReference");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTopUps_UserId_IdempotencyKey",
                table: "WalletTopUps",
                columns: new[] { "UserId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WalletTopUps_UserId_Status",
                table: "WalletTopUps",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_Balances_Users_UserId",
                table: "Balances",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Balances_Users_UserId",
                table: "Balances");

            migrationBuilder.DropTable(
                name: "BalanceTransactions");

            migrationBuilder.DropTable(
                name: "ListingPackageOrders");

            migrationBuilder.DropTable(
                name: "WalletTopUps");

            migrationBuilder.DropTable(
                name: "ListingVipPackages");

            migrationBuilder.DropIndex(
                name: "IX_Products_Status_ListingVipLevel_ListingVipExpiresAt_PublishedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ListingVipExpiresAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ListingVipLevel",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ListingVipPackageCode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ListingVipPlacement",
                table: "Products");

            migrationBuilder.AddForeignKey(
                name: "FK_Balances_Users_UserId",
                table: "Balances",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
