using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProjectChveniTema.Data;

#nullable disable

namespace ProjectChveniTema.Migrations;

[DbContext(typeof(DataBase))]
[Migration("20261129181000_AddSupportConversations")]
public partial class AddSupportConversations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupportConversations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                LastMessageAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportConversations", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupportConversations_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupportMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SenderUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SenderFirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SenderLastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SenderEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                SenderRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Message = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupportMessages_SupportConversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "SupportConversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SupportMessages_Users_SenderUserId",
                    column: x => x.SenderUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SupportConversations_UserId_LastMessageAt",
            table: "SupportConversations",
            columns: new[] { "UserId", "LastMessageAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SupportConversations_LastMessageAt",
            table: "SupportConversations",
            column: "LastMessageAt");

        migrationBuilder.CreateIndex(
            name: "IX_SupportMessages_ConversationId_CreatedAt",
            table: "SupportMessages",
            columns: new[] { "ConversationId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SupportMessages_SenderUserId",
            table: "SupportMessages",
            column: "SenderUserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SupportMessages");
        migrationBuilder.DropTable(name: "SupportConversations");
    }
}
