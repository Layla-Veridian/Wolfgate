using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class WolfgatePsions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wolfgate_psion",
                columns: table => new
                {
                    profile_id = table.Column<int>(type: "INTEGER", nullable: false),
                    rank = table.Column<int>(type: "INTEGER", nullable: false),
                    primary_discipline = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    secondary_discipline = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    experience = table.Column<float>(type: "REAL", nullable: false),
                    colour = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    keystones = table.Column<string>(type: "TEXT", nullable: false),
                    undercurrent_barred = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wolfgate_psion", x => x.profile_id);
                    table.ForeignKey(
                        name: "FK_wolfgate_psion_profile_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profile",
                        principalColumn: "profile_id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wolfgate_psion");
        }
    }
}
