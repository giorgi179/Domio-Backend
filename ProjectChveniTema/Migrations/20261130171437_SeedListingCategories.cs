using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectChveniTema.Migrations
{
    /// <inheritdoc />
    public partial class SeedListingCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "Categories"
                    ("Id", "CategoryName", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
                SELECT seed."Id", seed."CategoryName",
                    CURRENT_TIMESTAMP AT TIME ZONE 'UTC',
                    CURRENT_TIMESTAMP AT TIME ZONE 'UTC',
                    false, null
                FROM (VALUES
                    ('a0100000-0000-4000-8000-000000000001'::uuid, 'ბინა'),
                    ('a0100000-0000-4000-8000-000000000002'::uuid, 'კერძო სახლი'),
                    ('a0100000-0000-4000-8000-000000000003'::uuid, 'აგარაკი / კოტეჯი'),
                    ('a0100000-0000-4000-8000-000000000004'::uuid, 'მიწის ნაკვეთი'),
                    ('a0100000-0000-4000-8000-000000000005'::uuid, 'კომერციული ფართი'),
                    ('a0100000-0000-4000-8000-000000000006'::uuid, 'ოფისი'),
                    ('a0100000-0000-4000-8000-000000000007'::uuid, 'საწყობი'),
                    ('a0100000-0000-4000-8000-000000000008'::uuid, 'სასტუმრო'),
                    ('a0100000-0000-4000-8000-000000000009'::uuid, 'ავტოფარეხი / პარკინგი'),
                    ('a0100000-0000-4000-8000-000000000010'::uuid, 'სხვა')
                ) AS seed("Id", "CategoryName")
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM "Categories" existing
                    WHERE lower(btrim(existing."CategoryName")) = lower(seed."CategoryName")
                )
                ON CONFLICT ("CategoryName") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
