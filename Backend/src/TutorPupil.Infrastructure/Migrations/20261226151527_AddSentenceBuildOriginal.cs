using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPupil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSentenceBuildOriginal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Original",
                table: "SentenceBuildItems",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "SentenceBuildItems" AS i
                SET "Original" = COALESCE((
                    SELECT string_agg(w."Word", ' ' ORDER BY w."AnswerPosition")
                    FROM "SentenceBuildWords" AS w
                    WHERE w."ItemId" = i."Id" AND w."AnswerPosition" IS NOT NULL
                ), '');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Original",
                table: "SentenceBuildItems");
        }
    }
}
