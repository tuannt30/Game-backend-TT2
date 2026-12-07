using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game_backend_Thithu2.Migrations
{
    /// <inheritdoc />
    public partial class JoinRequestSetNullOnGuildDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JoinRequests_Guilds_GuildId",
                table: "JoinRequests");

            migrationBuilder.AlterColumn<int>(
                name: "GuildId",
                table: "JoinRequests",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_JoinRequests_Guilds_GuildId",
                table: "JoinRequests",
                column: "GuildId",
                principalTable: "Guilds",
                principalColumn: "GuildId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JoinRequests_Guilds_GuildId",
                table: "JoinRequests");

            migrationBuilder.AlterColumn<int>(
                name: "GuildId",
                table: "JoinRequests",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_JoinRequests_Guilds_GuildId",
                table: "JoinRequests",
                column: "GuildId",
                principalTable: "Guilds",
                principalColumn: "GuildId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
