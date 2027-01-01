using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TutorPupil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTranslationVariants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DictionaryEntryTranslations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DictionaryEntryId = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DictionaryEntryTranslations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DictionaryEntryTranslations_DictionaryEntries_DictionaryEnt~",
                        column: x => x.DictionaryEntryId,
                        principalTable: "DictionaryEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyItemTranslations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VocabularyItemId = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyItemTranslations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyItemTranslations_VocabularyItems_VocabularyItemId",
                        column: x => x.VocabularyItemId,
                        principalTable: "VocabularyItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DictionaryEntryTranslations_DictionaryEntryId_Ordinal",
                table: "DictionaryEntryTranslations",
                columns: new[] { "DictionaryEntryId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyItemTranslations_VocabularyItemId_Ordinal",
                table: "VocabularyItemTranslations",
                columns: new[] { "VocabularyItemId", "Ordinal" },
                unique: true);

            // Backfill existing single translations as the first variant.
            migrationBuilder.Sql(
                """
                INSERT INTO "DictionaryEntryTranslations" ("DictionaryEntryId", "Text", "Ordinal")
                SELECT "Id", "Translation", 1
                FROM "DictionaryEntries"
                WHERE btrim("Translation") <> '';
                """);

            migrationBuilder.Sql(
                """
                INSERT INTO "VocabularyItemTranslations" ("VocabularyItemId", "Text", "Ordinal")
                SELECT "Id", "Translation", 1
                FROM "VocabularyItems"
                WHERE btrim("Translation") <> '';
                """);

            migrationBuilder.DropColumn(
                name: "Translation",
                table: "VocabularyItems");

            migrationBuilder.DropColumn(
                name: "Translation",
                table: "DictionaryEntries");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Translation",
                table: "VocabularyItems",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Translation",
                table: "DictionaryEntries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE "DictionaryEntries" AS d
                SET "Translation" = (
                    SELECT t."Text"
                    FROM "DictionaryEntryTranslations" AS t
                    WHERE t."DictionaryEntryId" = d."Id"
                    ORDER BY t."Ordinal"
                    LIMIT 1)
                WHERE EXISTS (
                    SELECT 1 FROM "DictionaryEntryTranslations" AS t
                    WHERE t."DictionaryEntryId" = d."Id");
                """);

            migrationBuilder.Sql(
                """
                UPDATE "VocabularyItems" AS v
                SET "Translation" = (
                    SELECT t."Text"
                    FROM "VocabularyItemTranslations" AS t
                    WHERE t."VocabularyItemId" = v."Id"
                    ORDER BY t."Ordinal"
                    LIMIT 1)
                WHERE EXISTS (
                    SELECT 1 FROM "VocabularyItemTranslations" AS t
                    WHERE t."VocabularyItemId" = v."Id");
                """);

            migrationBuilder.DropTable(
                name: "DictionaryEntryTranslations");

            migrationBuilder.DropTable(
                name: "VocabularyItemTranslations");
        }
    }
}
