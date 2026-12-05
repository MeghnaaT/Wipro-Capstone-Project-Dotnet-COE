using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace XYZEvents.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEventManagementFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Events_StartDateTime",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_Dates",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_MaxCapacity",
                table: "Events");

            migrationBuilder.RenameColumn(
                name: "StartDateTime",
                table: "Events",
                newName: "RegistrationStartDate");

            migrationBuilder.RenameColumn(
                name: "MaxCapacity",
                table: "Events",
                newName: "TotalCapacity");

            migrationBuilder.RenameColumn(
                name: "EndDateTime",
                table: "Events",
                newName: "RegistrationEndDate");

            migrationBuilder.AddColumn<TimeSpan>(
                name: "EndTime",
                table: "Events",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<DateTime>(
                name: "EventDate",
                table: "Events",
                type: "date",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "StartTime",
                table: "Events",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.CreateIndex(
                name: "IX_Events_EventDate",
                table: "Events",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Title",
                table: "Events",
                column: "Title");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_RegistrationDates",
                table: "Events",
                sql: "[RegistrationEndDate] >= [RegistrationStartDate]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_Times",
                table: "Events",
                sql: "[EndTime] > [StartTime]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_TotalCapacity",
                table: "Events",
                sql: "[TotalCapacity] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Events_EventDate",
                table: "Events");

            migrationBuilder.DropIndex(
                name: "IX_Events_Title",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_RegistrationDates",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_Times",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_TotalCapacity",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "EventDate",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "Events");

            migrationBuilder.RenameColumn(
                name: "TotalCapacity",
                table: "Events",
                newName: "MaxCapacity");

            migrationBuilder.RenameColumn(
                name: "RegistrationStartDate",
                table: "Events",
                newName: "StartDateTime");

            migrationBuilder.RenameColumn(
                name: "RegistrationEndDate",
                table: "Events",
                newName: "EndDateTime");

            migrationBuilder.CreateIndex(
                name: "IX_Events_StartDateTime",
                table: "Events",
                column: "StartDateTime");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_Dates",
                table: "Events",
                sql: "[EndDateTime] > [StartDateTime]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_MaxCapacity",
                table: "Events",
                sql: "[MaxCapacity] > 0");
        }
    }
}
