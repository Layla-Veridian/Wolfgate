using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class WolfgateEsperFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wolfgate_esper_file",
                columns: table => new
                {
                    profile_id = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    species = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    seen = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    certificate = table.Column<int>(type: "integer", nullable: false),
                    signer = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    signed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    withdrawn_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    withdrawn_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    withdrawn_with = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    asked_by_id = table.Column<int>(type: "integer", nullable: true),
                    asked_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    asked_why = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    written_up = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wolfgate_esper_file", x => x.profile_id);
                    table.ForeignKey(
                        name: "FK_wolfgate_esper_file_profile_profile_id",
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
                name: "wolfgate_esper_file");
        }
    }
}
