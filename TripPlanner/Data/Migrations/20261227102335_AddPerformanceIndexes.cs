using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripPlanner.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MediaItems_ActivityId",
                table: "MediaItems");

            migrationBuilder.DropIndex(
                name: "IX_Comments_ActivityId",
                table: "Comments");

            migrationBuilder.DropIndex(
                name: "IX_Activities_AssignedUserId",
                table: "Activities");

            migrationBuilder.DropIndex(
                name: "IX_Activities_TripId",
                table: "Activities");

            migrationBuilder.CreateIndex(
                name: "IX_Trips_StartDate",
                table: "Trips",
                column: "StartDate");

            migrationBuilder.CreateIndex(
                name: "IX_MediaItems_ActivityId_MediaType",
                table: "MediaItems",
                columns: new[] { "ActivityId", "MediaType" });

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ActivityId_CreatedAt",
                table: "Comments",
                columns: new[] { "ActivityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_AssignedUserId_Status_EndDate",
                table: "Activities",
                columns: new[] { "AssignedUserId", "Status", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_TripId_StartDate",
                table: "Activities",
                columns: new[] { "TripId", "StartDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Trips_StartDate",
                table: "Trips");

            migrationBuilder.DropIndex(
                name: "IX_MediaItems_ActivityId_MediaType",
                table: "MediaItems");

            migrationBuilder.DropIndex(
                name: "IX_Comments_ActivityId_CreatedAt",
                table: "Comments");

            migrationBuilder.DropIndex(
                name: "IX_Activities_AssignedUserId_Status_EndDate",
                table: "Activities");

            migrationBuilder.DropIndex(
                name: "IX_Activities_TripId_StartDate",
                table: "Activities");

            migrationBuilder.CreateIndex(
                name: "IX_MediaItems_ActivityId",
                table: "MediaItems",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ActivityId",
                table: "Comments",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_AssignedUserId",
                table: "Activities",
                column: "AssignedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_TripId",
                table: "Activities",
                column: "TripId");
        }
    }
}
