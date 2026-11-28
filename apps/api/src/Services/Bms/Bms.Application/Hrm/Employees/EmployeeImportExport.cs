using Bms.Application.Authorization;
using Bms.Application.Common.Excel;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Hrm.Employees;

public sealed record ImportEmployeesCommand(byte[] Content, bool Commit) : ICommand<ImportResult>;

public sealed record ExportEmployeesQuery : IQuery<ExportFile>;

public sealed record GetEmployeeTemplateQuery : IQuery<ExportFile>;

internal static class EmployeeColumns
{
    public const string Code = "Mã nhân viên";
    public const string Name = "Họ tên";
    public const string Birth = "Ngày sinh";
    public const string Gender = "Giới tính";
    public const string Phone = "Điện thoại";
    public const string Email = "Email";
    public const string Address = "Địa chỉ";
    public const string Type = "Loại nhân sự";
    public const string Department = "Mã đơn vị";
    public const string Position = "Mã vị trí";
    public const string From = "Ngày hiệu lực";
    public const string Identity = "Số định danh";
    public const string Tax = "Mã số thuế cá nhân";
    public const string Insurance = "Số sổ bảo hiểm";
    public const string Bank = "Mã ngân hàng";
    public const string Account = "Số tài khoản";

    public static readonly string[] Basic = [Code, Name, Birth, Gender, Phone, Email, Address, Type, Department, Position, From];
    public static readonly string[] Sensitive = [Identity, Tax, Insurance, Bank, Account];

    public static readonly Dictionary<string, EmploymentType> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Chính thức"] = EmploymentType.Official,
        ["Thời vụ"] = EmploymentType.Seasonal,
        ["Khoán"] = EmploymentType.Contractor,
    };
}

internal sealed class EmployeeImportExportHandlers(
    IRepositoryBase<Employee, Guid> employees,
    IRepositoryBase<Department, Guid> departments,
    IRepositoryBase<Position, Guid> positions,
    IExcelService excel,
    DataScopeService scopes,
    ICurrentUser currentUser)
    : ICommandHandler<ImportEmployeesCommand, ImportResult>, IQueryHandler<ExportEmployeesQuery, ExportFile>,
      IQueryHandler<GetEmployeeTemplateQuery, ExportFile>
{
    public async Task<Result<ImportResult>> Handle(ImportEmployeesCommand request, CancellationToken ct)
    {
        var rows = ImportHelper.ReadRows(excel, request.Content);
        var errors = new List<ImportError>();
        // Lấy một lần để tra cứu, không query trong vòng lặp
        var departmentIds = await departments.FindAll(d => d.IsActive).ToDictionaryAsync(d => d.Code, d => d.Id, StringComparer.OrdinalIgnoreCase, ct);
        var positionIds = await positions.FindAll(p => p.IsActive).ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase, ct);
        var usedCodes = (await employees.FindAll().IgnoreQueryFilters([QueryFilterNames.Company]).Select(e => e.Code).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var canWriteSensitive = currentUser.HasPermission(HrmPermissions.EmployeeViewSensitive);

        var valid = new List<Employee>();
        foreach (var row in rows)
        {
            var reader = new ImportRowReader(row, errors);
            var employee = Parse(reader, departmentIds, positionIds, usedCodes, canWriteSensitive);
            if (reader.IsValid && employee is not null)
                valid.Add(employee);
        }

        if (request.Commit)
            await employees.AddRangeAsync(valid, ct);
        return new ImportResult(rows.Count, valid.Count, request.Commit ? valid.Count : 0, errors);
    }

    private static Employee? Parse(
        ImportRowReader r, Dictionary<string, Guid> departmentIds, Dictionary<string, Guid> positionIds,
        HashSet<string> usedCodes, bool canWriteSensitive)
    {
        var code = r.Required(EmployeeColumns.Code);
        var name = r.Required(EmployeeColumns.Name);
        var birth = r.Date(EmployeeColumns.Birth);
        var from = r.Date(EmployeeColumns.From, required: true);

        if (code.Length > 0 && !usedCodes.Add(code))
            r.Error(EmployeeColumns.Code, "Mã nhân viên đã tồn tại hoặc bị trùng trong tệp.");

        var departmentCode = r.Required(EmployeeColumns.Department);
        Guid departmentId = default;
        if (departmentCode.Length > 0 && !departmentIds.TryGetValue(departmentCode, out departmentId))
            r.Error(EmployeeColumns.Department, $"Không có đơn vị đang hoạt động mã \"{departmentCode}\".");

        Guid? positionId = null;
        if (r.Optional(EmployeeColumns.Position) is { } positionCode)
        {
            if (positionIds.TryGetValue(positionCode, out var id))
                positionId = id;
            else
                r.Error(EmployeeColumns.Position, $"Không có vị trí đang sử dụng mã \"{positionCode}\".");
        }

        var type = EmploymentType.Official;
        if (r.Optional(EmployeeColumns.Type) is { } typeText && !EmployeeColumns.Types.TryGetValue(typeText, out type))
            r.Error(EmployeeColumns.Type, "Loại nhân sự phải là Chính thức, Thời vụ hoặc Khoán.");

        if (!r.IsValid || from is null)
            return null;

        var sensitive = canWriteSensitive
            ? new EmployeeSensitiveInfo(r.Optional(EmployeeColumns.Identity), r.Optional(EmployeeColumns.Tax),
                r.Optional(EmployeeColumns.Insurance), r.Optional(EmployeeColumns.Bank), r.Optional(EmployeeColumns.Account))
            : new EmployeeSensitiveInfo(null, null, null, null, null);
        return Employee.Create(code,
            new EmployeeProfile(name, birth, r.Optional(EmployeeColumns.Gender), r.Optional(EmployeeColumns.Phone),
                r.Optional(EmployeeColumns.Email), r.Optional(EmployeeColumns.Address), type),
            sensitive, new EmployeeAssignmentInfo(departmentId, positionId, null, from.Value));
    }

    public async Task<Result<ExportFile>> Handle(ExportEmployeesQuery request, CancellationToken ct)
    {
        var today = scopes.Today;
        var scope = await scopes.GetAsync(HrmPermissions.Module, ct);
        var withSensitive = currentUser.HasPermission(HrmPermissions.EmployeeViewSensitive);

        var data = await employees.FindAll(null, e => e.Assignments).InScope(scope, today).OrderBy(e => e.Code).ToListAsync(ct);
        var departmentCodes = await departments.FindAll().ToDictionaryAsync(d => d.Id, d => d.Code, ct);
        var positionCodes = await positions.FindAll().ToDictionaryAsync(p => p.Id, p => p.Code, ct);
        var typeNames = EmployeeColumns.Types.ToDictionary(t => t.Value, t => t.Key);

        IReadOnlyList<string> headers = withSensitive ? [.. EmployeeColumns.Basic, .. EmployeeColumns.Sensitive] : EmployeeColumns.Basic;
        var rows = data.Select(e =>
        {
            var current = e.Assignments.Where(a => a.EffectiveFrom <= today && (a.EffectiveTo == null || a.EffectiveTo >= today))
                .MaxBy(a => a.EffectiveFrom);
            List<object?> row =
            [
                e.Code, e.FullName, e.DateOfBirth?.ToString("dd/MM/yyyy"), e.Gender, e.Phone, e.Email, e.Address, typeNames[e.EmploymentType],
                current is null ? null : departmentCodes.GetValueOrDefault(current.DepartmentId),
                current?.PositionId is { } p ? positionCodes.GetValueOrDefault(p) : null,
                current?.EffectiveFrom.ToString("dd/MM/yyyy"),
            ];
            if (withSensitive)
                row.AddRange([e.IdentityNumber, e.PersonalTaxCode, e.InsuranceNumber, e.BankCode, e.BankAccountNumber]);
            return (IReadOnlyList<object?>)row;
        });

        return new ExportFile(excel.Write("Nhân viên", headers, rows), "nhan-vien.xlsx");
    }

    public Task<Result<ExportFile>> Handle(GetEmployeeTemplateQuery request, CancellationToken ct) =>
        Task.FromResult<Result<ExportFile>>(new ExportFile(
            excel.Write("Nhân viên", [.. EmployeeColumns.Basic, .. EmployeeColumns.Sensitive], []), "mau-nhan-vien.xlsx"));
}
