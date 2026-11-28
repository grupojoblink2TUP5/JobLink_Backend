using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkNotificationToApplicationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApplicationHistoryId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ApplicationHistoryId",
                table: "Notifications",
                column: "ApplicationHistoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_ApplicationHistories_ApplicationHistoryId",
                table: "Notifications",
                column: "ApplicationHistoryId",
                principalTable: "ApplicationHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_ApplicationHistories_ApplicationHistoryId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ApplicationHistoryId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ApplicationHistoryId",
                table: "Notifications");
        }
    }
}
