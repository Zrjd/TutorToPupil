using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorPupil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "Exercises",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSelfAssigned",
                table: "Assignments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_IsPublic_IsArchived_Type",
                table: "Exercises",
                columns: new[] { "IsPublic", "IsArchived", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ExerciseId_PupilId",
                table: "Assignments",
                columns: new[] { "ExerciseId", "PupilId" },
                unique: true,
                filter: "\"IsSelfAssigned\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Exercises_IsPublic_IsArchived_Type",
                table: "Exercises");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_ExerciseId_PupilId",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "IsSelfAssigned",
                table: "Assignments");
        }
    }
}
