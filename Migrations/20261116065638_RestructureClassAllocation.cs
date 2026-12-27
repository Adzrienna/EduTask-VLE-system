using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduTaskVLE.Migrations
{
    /// <inheritdoc />
    public partial class RestructureClassAllocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassEnrollments_StudentId",
                table: "ClassEnrollments");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Subjects",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "SubjectAllocationId",
                table: "Quizzes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SubjectAllocationId",
                table: "Notes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SubjectAllocationId",
                table: "Homework",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SubjectId",
                table: "Classes",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Classes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "FormLevel",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubjectAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    TeacherId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubjectAllocations_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SubjectAllocations_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SubjectAllocations_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_Name",
                table: "Subjects",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quizzes_SubjectAllocationId",
                table: "Quizzes",
                column: "SubjectAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_SubjectAllocationId",
                table: "Notes",
                column: "SubjectAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Homework_SubjectAllocationId",
                table: "Homework",
                column: "SubjectAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_FormLevel_ClassName",
                table: "Classes",
                columns: new[] { "FormLevel", "ClassName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassEnrollments_StudentId",
                table: "ClassEnrollments",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectAllocations_ClassId_SubjectId",
                table: "SubjectAllocations",
                columns: new[] { "ClassId", "SubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectAllocations_SubjectId",
                table: "SubjectAllocations",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SubjectAllocations_TeacherId",
                table: "SubjectAllocations",
                column: "TeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_Homework_SubjectAllocations_SubjectAllocationId",
                table: "Homework",
                column: "SubjectAllocationId",
                principalTable: "SubjectAllocations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_SubjectAllocations_SubjectAllocationId",
                table: "Notes",
                column: "SubjectAllocationId",
                principalTable: "SubjectAllocations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Quizzes_SubjectAllocations_SubjectAllocationId",
                table: "Quizzes",
                column: "SubjectAllocationId",
                principalTable: "SubjectAllocations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Homework_SubjectAllocations_SubjectAllocationId",
                table: "Homework");

            migrationBuilder.DropForeignKey(
                name: "FK_Notes_SubjectAllocations_SubjectAllocationId",
                table: "Notes");

            migrationBuilder.DropForeignKey(
                name: "FK_Quizzes_SubjectAllocations_SubjectAllocationId",
                table: "Quizzes");

            migrationBuilder.DropTable(
                name: "SubjectAllocations");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_Name",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Quizzes_SubjectAllocationId",
                table: "Quizzes");

            migrationBuilder.DropIndex(
                name: "IX_Notes_SubjectAllocationId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Homework_SubjectAllocationId",
                table: "Homework");

            migrationBuilder.DropIndex(
                name: "IX_Classes_FormLevel_ClassName",
                table: "Classes");

            migrationBuilder.DropIndex(
                name: "IX_ClassEnrollments_StudentId",
                table: "ClassEnrollments");

            migrationBuilder.DropColumn(
                name: "SubjectAllocationId",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "SubjectAllocationId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "SubjectAllocationId",
                table: "Homework");

            migrationBuilder.DropColumn(
                name: "FormLevel",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Subjects",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "SubjectId",
                table: "Classes",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Classes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_ClassEnrollments_StudentId",
                table: "ClassEnrollments",
                column: "StudentId");
        }
    }
}
