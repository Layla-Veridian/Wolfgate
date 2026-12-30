using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class WolfgatePsionGrowth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "astral",
                table: "wolfgate_psion",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "practice",
                table: "wolfgate_psion",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "wolfgate_psion_bond",
                columns: table => new
                {
                    first_id = table.Column<int>(type: "integer", nullable: false),
                    second_id = table.Column<int>(type: "integer", nullable: false),
                    strength = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wolfgate_psion_bond", x => new { x.first_id, x.second_id });
                    table.ForeignKey(
                        name: "FK_wolfgate_psion_bond_profile_first_id",
                        column: x => x.first_id,
                        principalTable: "profile",
                        principalColumn: "profile_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_wolfgate_psion_bond_profile_second_id",
                        column: x => x.second_id,
                        principalTable: "profile",
                        principalColumn: "profile_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wolfgate_psion_bond_second_id",
                table: "wolfgate_psion_bond",
                column: "second_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wolfgate_psion_bond");

            migrationBuilder.DropColumn(
                name: "astral",
                table: "wolfgate_psion");

            migrationBuilder.DropColumn(
                name: "practice",
                table: "wolfgate_psion");
        }
    }
}
