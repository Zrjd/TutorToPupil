using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TutorPupil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTutorProfilesInvitesAndStudentRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bio",
                table: "Tutors",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsAvailable",
                table: "Tutors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "TutorInvites",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TutorId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Token = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UsedByPupilId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorInvites", x => x.Id);
                    table.CheckConstraint("CK_TutorInvites_Type", "\"Type\" IN ('Shared', 'Personal')");
                    table.ForeignKey(
                        name: "FK_TutorInvites_Pupils_UsedByPupilId",
                        column: x => x.UsedByPupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TutorInvites_Tutors_TutorId",
                        column: x => x.TutorId,
                        principalTable: "Tutors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TutorLevels",
                columns: table => new
                {
                    TutorId = table.Column<int>(type: "integer", nullable: false),
                    LevelCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorLevels", x => new { x.TutorId, x.LevelCode });
                    table.CheckConstraint("CK_TutorLevels_Code", "\"LevelCode\" IN ('A1', 'A2', 'B1', 'B2', 'C1', 'C2')");
                    table.ForeignKey(
                        name: "FK_TutorLevels_Tutors_TutorId",
                        column: x => x.TutorId,
                        principalTable: "Tutors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TutorStudentLinks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TutorId = table.Column<int>(type: "integer", nullable: false),
                    PupilId = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorStudentLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TutorStudentLinks_Pupils_PupilId",
                        column: x => x.PupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TutorStudentLinks_Tutors_TutorId",
                        column: x => x.TutorId,
                        principalTable: "Tutors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TutorStudentRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TutorId = table.Column<int>(type: "integer", nullable: false),
                    PupilId = table.Column<int>(type: "integer", nullable: false),
                    Goal = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    LevelCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ConversationId = table.Column<int>(type: "integer", nullable: false),
                    InviteId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorStudentRequests", x => x.Id);
                    table.CheckConstraint("CK_TutorStudentRequests_Level", "\"LevelCode\" IN ('A1', 'A2', 'B1', 'B2', 'C1', 'C2')");
                    table.CheckConstraint("CK_TutorStudentRequests_Status", "\"Status\" IN ('Pending', 'Declined', 'Accepted')");
                    table.ForeignKey(
                        name: "FK_TutorStudentRequests_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "Conversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TutorStudentRequests_Pupils_PupilId",
                        column: x => x.PupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TutorStudentRequests_TutorInvites_InviteId",
                        column: x => x.InviteId,
                        principalTable: "TutorInvites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TutorStudentRequests_Tutors_TutorId",
                        column: x => x.TutorId,
                        principalTable: "Tutors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TutorInvites_Code",
                table: "TutorInvites",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TutorInvites_Token",
                table: "TutorInvites",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TutorInvites_TutorId_IsRevoked_CreatedAt",
                table: "TutorInvites",
                columns: new[] { "TutorId", "IsRevoked", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TutorInvites_UsedByPupilId",
                table: "TutorInvites",
                column: "UsedByPupilId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentLinks_PupilId_IsActive",
                table: "TutorStudentLinks",
                columns: new[] { "PupilId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentLinks_TutorId_PupilId",
                table: "TutorStudentLinks",
                columns: new[] { "TutorId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentRequests_ConversationId",
                table: "TutorStudentRequests",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentRequests_InviteId",
                table: "TutorStudentRequests",
                column: "InviteId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentRequests_PupilId",
                table: "TutorStudentRequests",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentRequests_TutorId_PupilId",
                table: "TutorStudentRequests",
                columns: new[] { "TutorId", "PupilId" },
                unique: true,
                filter: "\"Status\" IN ('Pending', 'Declined')");

            migrationBuilder.CreateIndex(
                name: "IX_TutorStudentRequests_TutorId_Status_CreatedAt",
                table: "TutorStudentRequests",
                columns: new[] { "TutorId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TutorLevels");

            migrationBuilder.DropTable(
                name: "TutorStudentLinks");

            migrationBuilder.DropTable(
                name: "TutorStudentRequests");

            migrationBuilder.DropTable(
                name: "TutorInvites");

            migrationBuilder.DropColumn(
                name: "Bio",
                table: "Tutors");

            migrationBuilder.DropColumn(
                name: "IsAvailable",
                table: "Tutors");
        }
    }
}
