using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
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
                    profile_id = table.Column<int>(type: "integer", nullable: false),
                    rank = table.Column<int>(type: "integer", nullable: false),
                    primary_discipline = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    secondary_discipline = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    experience = table.Column<float>(type: "real", nullable: false),
                    colour = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    keystones = table.Column<string>(type: "text", nullable: false),
                    undercurrent_barred = table.Column<bool>(type: "boolean", nullable: false)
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
