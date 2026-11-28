namespace Bms.Application.Hrm;

/// <summary>Mã quyền module Tổ chức – Nhân sự (khớp PermissionCatalog).</summary>
public static class HrmPermissions
{
    public const string Module = "hrm";

    public const string DepartmentView = "hrm.department.view";
    public const string DepartmentCreate = "hrm.department.create";
    public const string DepartmentUpdate = "hrm.department.update";
    public const string DepartmentDelete = "hrm.department.delete";
    public const string DepartmentImport = "hrm.department.import";
    public const string DepartmentExport = "hrm.department.export";

    public const string PositionView = "hrm.position.view";
    public const string PositionCreate = "hrm.position.create";
    public const string PositionUpdate = "hrm.position.update";
    public const string PositionDelete = "hrm.position.delete";
    public const string PositionImport = "hrm.position.import";
    public const string PositionExport = "hrm.position.export";

    public const string EmployeeView = "hrm.employee.view";
    public const string EmployeeCreate = "hrm.employee.create";
    public const string EmployeeUpdate = "hrm.employee.update";
    public const string EmployeeDelete = "hrm.employee.delete";
    public const string EmployeeImport = "hrm.employee.import";
    public const string EmployeeExport = "hrm.employee.export";
    public const string EmployeeViewSensitive = "hrm.employee.view-sensitive";
}
