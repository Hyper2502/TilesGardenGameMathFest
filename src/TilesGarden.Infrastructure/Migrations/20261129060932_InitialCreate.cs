using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TilesGarden.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ArcadeRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProfileId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    PlayerName = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    Streak = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    AchievedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArcadeRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClassroomPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ActiveProfileId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    LockProfileCreation = table.Column<bool>(type: "INTEGER", nullable: false),
                    SingleStudentProfileMode = table.Column<bool>(type: "INTEGER", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomPolicies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlayerProfiles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    HighestStoryLevelUnlocked = table.Column<int>(type: "INTEGER", nullable: false),
                    LastPlayedStoryLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    StoryCompleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    BestEndlessStreak = table.Column<int>(type: "INTEGER", nullable: false),
                    BestEndlessLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalEndlessSolved = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByExternalId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    CreatedByExternalName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    OriginSource = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArcadeRecords_ProfileId",
                table: "ArcadeRecords",
                column: "ProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerProfiles_Name",
                table: "PlayerProfiles",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArcadeRecords");

            migrationBuilder.DropTable(
                name: "ClassroomPolicies");

            migrationBuilder.DropTable(
                name: "PlayerProfiles");
        }
    }
}
