using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordImposter.Web.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WordPairs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    SecretWord = table.Column<string>(type: "TEXT", nullable: false),
                    HintWord = table.Column<string>(type: "TEXT", nullable: true),
                    LastUsedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordPairs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordPairs_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GameSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Phase = table.Column<string>(type: "TEXT", nullable: false),
                    PlayerCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ImposterCount = table.Column<int>(type: "INTEGER", nullable: false),
                    HintEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    CurrentRound = table.Column<int>(type: "INTEGER", nullable: false),
                    WordPairId = table.Column<int>(type: "INTEGER", nullable: false),
                    WinnerSide = table.Column<string>(type: "TEXT", nullable: true),
                    WinReason = table.Column<string>(type: "TEXT", nullable: true),
                    PendingGuessPlayerId = table.Column<int>(type: "INTEGER", nullable: true),
                    PendingGuessTrigger = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameSessions_WordPairs_WordPairId",
                        column: x => x.WordPairId,
                        principalTable: "WordPairs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GameSessionPlayers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GameSessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    TurnOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    IsImposter = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasRevealedRole = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsEliminated = table.Column<bool>(type: "INTEGER", nullable: false),
                    EliminatedInRound = table.Column<int>(type: "INTEGER", nullable: true),
                    EliminationReason = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameSessionPlayers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameSessionPlayers_GameSessions_GameSessionId",
                        column: x => x.GameSessionId,
                        principalTable: "GameSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Votes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GameSessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Round = table.Column<int>(type: "INTEGER", nullable: false),
                    VoterPlayerId = table.Column<int>(type: "INTEGER", nullable: false),
                    VotedForPlayerId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Votes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Votes_GameSessions_GameSessionId",
                        column: x => x.GameSessionId,
                        principalTable: "GameSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameSessionPlayers_GameSessionId",
                table: "GameSessionPlayers",
                column: "GameSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_GameSessions_WordPairId",
                table: "GameSessions",
                column: "WordPairId");

            migrationBuilder.CreateIndex(
                name: "IX_Votes_GameSessionId_Round_VoterPlayerId",
                table: "Votes",
                columns: new[] { "GameSessionId", "Round", "VoterPlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WordPairs_CategoryId",
                table: "WordPairs",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GameSessionPlayers");

            migrationBuilder.DropTable(
                name: "Votes");

            migrationBuilder.DropTable(
                name: "GameSessions");

            migrationBuilder.DropTable(
                name: "WordPairs");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
