using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bms.Persistence.Migrations;

/// <inheritdoc />
public partial class AddHrmEmployeesPositionsAttachments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "auto_lock_on",
            schema: "admin",
            table: "users",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "manager_employee_id",
            schema: "projects",
            table: "projects",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "attachments",
            schema: "system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                company_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                content_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                size = table.Column<long>(type: "bigint", nullable: false),
                storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_attachments", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "employees",
            schema: "hrm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                company_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                full_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                gender = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                employment_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                identity_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                personal_tax_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                insurance_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                bank_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                bank_account_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_employees", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "positions",
            schema: "hrm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_positions", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "user_project_accesses",
            schema: "admin",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                company_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_project_accesses", x => x.id);
                table.ForeignKey(
                    name: "fk_user_project_accesses_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "admin",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "employee_assignments",
            schema: "hrm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: false),
                position_id = table.Column<Guid>(type: "uuid", nullable: true),
                project_id = table.Column<Guid>(type: "uuid", nullable: true),
                effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                effective_to = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_employee_assignments", x => x.id);
                table.ForeignKey(
                    name: "fk_employee_assignments_employee_employee_id",
                    column: x => x.employee_id,
                    principalSchema: "hrm",
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "employee_status_entries",
            schema: "hrm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_employee_status_entries", x => x.id);
                table.ForeignKey(
                    name: "fk_employee_status_entries_employees_employee_id",
                    column: x => x.employee_id,
                    principalSchema: "hrm",
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_attachments_tenant_id",
            schema: "system",
            table: "attachments",
            column: "tenant_id");

        migrationBuilder.CreateIndex(
            name: "ix_attachments_tenant_id_company_id",
            schema: "system",
            table: "attachments",
            columns: new[] { "tenant_id", "company_id" });

        migrationBuilder.CreateIndex(
            name: "ix_attachments_tenant_id_company_id_owner_type_owner_id",
            schema: "system",
            table: "attachments",
            columns: new[] { "tenant_id", "company_id", "owner_type", "owner_id" });

        migrationBuilder.CreateIndex(
            name: "ix_employee_assignments_department_id",
            schema: "hrm",
            table: "employee_assignments",
            column: "department_id");

        migrationBuilder.CreateIndex(
            name: "ix_employee_assignments_employee_id",
            schema: "hrm",
            table: "employee_assignments",
            column: "employee_id");

        migrationBuilder.CreateIndex(
            name: "ix_employee_assignments_project_id",
            schema: "hrm",
            table: "employee_assignments",
            column: "project_id");

        migrationBuilder.CreateIndex(
            name: "ix_employee_status_entries_employee_id",
            schema: "hrm",
            table: "employee_status_entries",
            column: "employee_id");

        migrationBuilder.CreateIndex(
            name: "ix_employees_tenant_id",
            schema: "hrm",
            table: "employees",
            column: "tenant_id");

        migrationBuilder.CreateIndex(
            name: "ix_employees_tenant_id_code",
            schema: "hrm",
            table: "employees",
            columns: new[] { "tenant_id", "code" },
            unique: true,
            filter: "is_deleted = false");

        migrationBuilder.CreateIndex(
            name: "ix_employees_tenant_id_company_id",
            schema: "hrm",
            table: "employees",
            columns: new[] { "tenant_id", "company_id" });

        migrationBuilder.CreateIndex(
            name: "ix_positions_tenant_id",
            schema: "hrm",
            table: "positions",
            column: "tenant_id");

        migrationBuilder.CreateIndex(
            name: "ix_positions_tenant_id_code",
            schema: "hrm",
            table: "positions",
            columns: new[] { "tenant_id", "code" },
            unique: true,
            filter: "is_deleted = false");

        migrationBuilder.CreateIndex(
            name: "ix_user_project_accesses_user_id_company_id_project_id",
            schema: "admin",
            table: "user_project_accesses",
            columns: new[] { "user_id", "company_id", "project_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "attachments",
            schema: "system");

        migrationBuilder.DropTable(
            name: "employee_assignments",
            schema: "hrm");

        migrationBuilder.DropTable(
            name: "employee_status_entries",
            schema: "hrm");

        migrationBuilder.DropTable(
            name: "positions",
            schema: "hrm");

        migrationBuilder.DropTable(
            name: "user_project_accesses",
            schema: "admin");

        migrationBuilder.DropTable(
            name: "employees",
            schema: "hrm");

        migrationBuilder.DropColumn(
            name: "auto_lock_on",
            schema: "admin",
            table: "users");

        migrationBuilder.DropColumn(
            name: "manager_employee_id",
            schema: "projects",
            table: "projects");
    }
}
