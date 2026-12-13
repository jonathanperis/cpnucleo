using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213171300_HardenConstraintsAndIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_Assignments_AssignmentId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_Users_UserId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_AssignmentImpediments_Assignments_AssignmentId",
            table: "AssignmentImpediments");

        migrationBuilder.DropForeignKey(
            name: "FK_AssignmentImpediments_Impediments_ImpedimentId",
            table: "AssignmentImpediments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_AssignmentTypes_AssignmentTypeId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Projects_ProjectId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Users_UserId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Workflows_WorkflowId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Projects_Organizations_OrganizationId",
            table: "Projects");

        migrationBuilder.DropForeignKey(
            name: "FK_UserAssignments_Assignments_AssignmentId",
            table: "UserAssignments");

        migrationBuilder.DropForeignKey(
            name: "FK_UserAssignments_Users_UserId",
            table: "UserAssignments");

        migrationBuilder.DropForeignKey(
            name: "FK_UserProjects_Projects_ProjectId",
            table: "UserProjects");

        migrationBuilder.DropForeignKey(
            name: "FK_UserProjects_Users_UserId",
            table: "UserProjects");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Workflows",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Salt",
            table: "Users",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Password",
            table: "Users",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Users",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.Sql("""DROP TRIGGER "Users_LoginIntegrity" ON "Users";""");

        migrationBuilder.AlterColumn<string>(
            name: "Login",
            table: "Users",
            type: "character varying(256)",
            maxLength: 256,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.Sql("""
            CREATE TRIGGER "Users_LoginIntegrity" BEFORE INSERT OR UPDATE OF "Login", "Active" ON "Users"
                FOR EACH ROW EXECUTE FUNCTION cpnucleo_check_login();
            """);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Projects",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Organizations",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Organizations",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Impediments",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "AssignmentTypes",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Assignments",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Assignments",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "AssignmentImpediments",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Appointments",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Assignments_StartDate_EndDate_Active",
            table: "Assignments",
            columns: new[] { "StartDate", "EndDate" },
            filter: "\"Active\"");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_KeepDate_Active",
            table: "Appointments",
            column: "KeepDate",
            filter: "\"Active\"");

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_Assignments_AssignmentId",
            table: "Appointments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_Users_UserId",
            table: "Appointments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_AssignmentImpediments_Assignments_AssignmentId",
            table: "AssignmentImpediments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_AssignmentImpediments_Impediments_ImpedimentId",
            table: "AssignmentImpediments",
            column: "ImpedimentId",
            principalTable: "Impediments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_AssignmentTypes_AssignmentTypeId",
            table: "Assignments",
            column: "AssignmentTypeId",
            principalTable: "AssignmentTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Projects_ProjectId",
            table: "Assignments",
            column: "ProjectId",
            principalTable: "Projects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Users_UserId",
            table: "Assignments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Workflows_WorkflowId",
            table: "Assignments",
            column: "WorkflowId",
            principalTable: "Workflows",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Projects_Organizations_OrganizationId",
            table: "Projects",
            column: "OrganizationId",
            principalTable: "Organizations",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserAssignments_Assignments_AssignmentId",
            table: "UserAssignments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserAssignments_Users_UserId",
            table: "UserAssignments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserProjects_Projects_ProjectId",
            table: "UserProjects",
            column: "ProjectId",
            principalTable: "Projects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserProjects_Users_UserId",
            table: "UserProjects",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_Assignments_AssignmentId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_Users_UserId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_AssignmentImpediments_Assignments_AssignmentId",
            table: "AssignmentImpediments");

        migrationBuilder.DropForeignKey(
            name: "FK_AssignmentImpediments_Impediments_ImpedimentId",
            table: "AssignmentImpediments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_AssignmentTypes_AssignmentTypeId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Projects_ProjectId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Users_UserId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Assignments_Workflows_WorkflowId",
            table: "Assignments");

        migrationBuilder.DropForeignKey(
            name: "FK_Projects_Organizations_OrganizationId",
            table: "Projects");

        migrationBuilder.DropForeignKey(
            name: "FK_UserAssignments_Assignments_AssignmentId",
            table: "UserAssignments");

        migrationBuilder.DropForeignKey(
            name: "FK_UserAssignments_Users_UserId",
            table: "UserAssignments");

        migrationBuilder.DropForeignKey(
            name: "FK_UserProjects_Projects_ProjectId",
            table: "UserProjects");

        migrationBuilder.DropForeignKey(
            name: "FK_UserProjects_Users_UserId",
            table: "UserProjects");

        migrationBuilder.DropIndex(
            name: "IX_Assignments_StartDate_EndDate_Active",
            table: "Assignments");

        migrationBuilder.DropIndex(
            name: "IX_Appointments_KeepDate_Active",
            table: "Appointments");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Workflows",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Salt",
            table: "Users",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "Password",
            table: "Users",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Users",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.Sql("""DROP TRIGGER "Users_LoginIntegrity" ON "Users";""");

        migrationBuilder.AlterColumn<string>(
            name: "Login",
            table: "Users",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(256)",
            oldMaxLength: 256);

        migrationBuilder.Sql("""
            CREATE TRIGGER "Users_LoginIntegrity" BEFORE INSERT OR UPDATE OF "Login", "Active" ON "Users"
                FOR EACH ROW EXECUTE FUNCTION cpnucleo_check_login();
            """);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Projects",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Organizations",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Organizations",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Impediments",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "AssignmentTypes",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            table: "Assignments",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Assignments",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "AssignmentImpediments",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Appointments",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000);

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_Assignments_AssignmentId",
            table: "Appointments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_Users_UserId",
            table: "Appointments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_AssignmentImpediments_Assignments_AssignmentId",
            table: "AssignmentImpediments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_AssignmentImpediments_Impediments_ImpedimentId",
            table: "AssignmentImpediments",
            column: "ImpedimentId",
            principalTable: "Impediments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_AssignmentTypes_AssignmentTypeId",
            table: "Assignments",
            column: "AssignmentTypeId",
            principalTable: "AssignmentTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Projects_ProjectId",
            table: "Assignments",
            column: "ProjectId",
            principalTable: "Projects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Users_UserId",
            table: "Assignments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Assignments_Workflows_WorkflowId",
            table: "Assignments",
            column: "WorkflowId",
            principalTable: "Workflows",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Projects_Organizations_OrganizationId",
            table: "Projects",
            column: "OrganizationId",
            principalTable: "Organizations",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserAssignments_Assignments_AssignmentId",
            table: "UserAssignments",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserAssignments_Users_UserId",
            table: "UserAssignments",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserProjects_Projects_ProjectId",
            table: "UserProjects",
            column: "ProjectId",
            principalTable: "Projects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserProjects_Users_UserId",
            table: "UserProjects",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
