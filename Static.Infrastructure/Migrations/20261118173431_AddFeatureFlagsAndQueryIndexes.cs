using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Static.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFeatureFlagsAndQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserNotification_UserId",
                table: "UserNotification");

            migrationBuilder.CreateTable(
                name: "FeatureFlag",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Feature = table.Column<int>(type: "integer", nullable: false),
                    StudentEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    TeacherEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DeleterUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureFlag", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WbsDocument_IsPublished_IsTeacherContent",
                table: "WbsDocument",
                columns: new[] { "IsPublished", "IsTeacherContent" });

            migrationBuilder.CreateIndex(
                name: "IX_WbsDocument_OwnerId",
                table: "WbsDocument",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserNotification_UserId_IsSeen_CreationTime",
                table: "UserNotification",
                columns: new[] { "UserId", "IsSeen", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_UserLoginAttempt_CreationTime",
                table: "UserLoginAttempt",
                column: "CreationTime");

            migrationBuilder.CreateIndex(
                name: "IX_User_Role",
                table: "User",
                column: "Role");

            migrationBuilder.CreateIndex(
                name: "IX_UmlDiagram_IsPublished_IsTeacherContent",
                table: "UmlDiagram",
                columns: new[] { "IsPublished", "IsTeacherContent" });

            migrationBuilder.CreateIndex(
                name: "IX_UmlDiagram_OwnerId",
                table: "UmlDiagram",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_SrsDocument_IsPublished_IsTeacherContent",
                table: "SrsDocument",
                columns: new[] { "IsPublished", "IsTeacherContent" });

            migrationBuilder.CreateIndex(
                name: "IX_SrsDocument_OwnerId",
                table: "SrsDocument",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Lesson_Category_OrderIndex",
                table: "Lesson",
                columns: new[] { "Category", "OrderIndex" });

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFlag_Feature",
                table: "FeatureFlag",
                column: "Feature",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFlag_IsNotDeleted",
                table: "FeatureFlag",
                column: "IsDeleted",
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeatureFlag");

            migrationBuilder.DropIndex(
                name: "IX_WbsDocument_IsPublished_IsTeacherContent",
                table: "WbsDocument");

            migrationBuilder.DropIndex(
                name: "IX_WbsDocument_OwnerId",
                table: "WbsDocument");

            migrationBuilder.DropIndex(
                name: "IX_UserNotification_UserId_IsSeen_CreationTime",
                table: "UserNotification");

            migrationBuilder.DropIndex(
                name: "IX_UserLoginAttempt_CreationTime",
                table: "UserLoginAttempt");

            migrationBuilder.DropIndex(
                name: "IX_User_Role",
                table: "User");

            migrationBuilder.DropIndex(
                name: "IX_UmlDiagram_IsPublished_IsTeacherContent",
                table: "UmlDiagram");

            migrationBuilder.DropIndex(
                name: "IX_UmlDiagram_OwnerId",
                table: "UmlDiagram");

            migrationBuilder.DropIndex(
                name: "IX_SrsDocument_IsPublished_IsTeacherContent",
                table: "SrsDocument");

            migrationBuilder.DropIndex(
                name: "IX_SrsDocument_OwnerId",
                table: "SrsDocument");

            migrationBuilder.DropIndex(
                name: "IX_Lesson_Category_OrderIndex",
                table: "Lesson");

            migrationBuilder.CreateIndex(
                name: "IX_UserNotification_UserId",
                table: "UserNotification",
                column: "UserId");
        }
    }
}
