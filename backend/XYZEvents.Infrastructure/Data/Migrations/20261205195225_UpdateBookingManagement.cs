using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace XYZEvents.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBookingManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_AspNetUsers_UserId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_EventId_UserId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_Status",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "Bookings",
                newName: "ParticipantId");

            migrationBuilder.RenameColumn(
                name: "CancelledAt",
                table: "Bookings",
                newName: "CancellationDate");

            migrationBuilder.RenameColumn(
                name: "BookedAt",
                table: "Bookings",
                newName: "BookingDate");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_UserId",
                table: "Bookings",
                newName: "IX_Bookings_ParticipantId");

            migrationBuilder.AlterColumn<int>(
                name: "TicketQuantity",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EventId_ParticipantId_Active",
                table: "Bookings",
                columns: new[] { "EventId", "ParticipantId" },
                unique: true,
                filter: "[Status] IN (1, 2, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EventId_Status_BookingDate",
                table: "Bookings",
                columns: new[] { "EventId", "Status", "BookingDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_AspNetUsers_ParticipantId",
                table: "Bookings",
                column: "ParticipantId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_AspNetUsers_ParticipantId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_EventId_ParticipantId_Active",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_EventId_Status_BookingDate",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "ParticipantId",
                table: "Bookings",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "CancellationDate",
                table: "Bookings",
                newName: "CancelledAt");

            migrationBuilder.RenameColumn(
                name: "BookingDate",
                table: "Bookings",
                newName: "BookedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_ParticipantId",
                table: "Bookings",
                newName: "IX_Bookings_UserId");

            migrationBuilder.AlterColumn<int>(
                name: "TicketQuantity",
                table: "Bookings",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EventId_UserId",
                table: "Bookings",
                columns: new[] { "EventId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Status",
                table: "Bookings",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_AspNetUsers_UserId",
                table: "Bookings",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
