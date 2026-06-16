using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduTaskVLE.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CommentedAt",
                table: "Submissions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TeacherComment",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommentedAt",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "TeacherComment",
                table: "Submissions");
        }
    }
}
