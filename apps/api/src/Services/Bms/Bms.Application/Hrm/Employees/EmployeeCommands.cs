using Bms.Application.Admin.Users;
using Bms.Application.Authorization;
using Bms.Domain.Admin.Users;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using Bms.Domain.Projects;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Hrm.Employees;

public sealed record CreateEmployeeCommand(
    string Code, string FullName, DateOnly? DateOfBirth, string? Gender, string? Phone, string? Email, string? Address,
    string EmploymentType, string? IdentityNumber, string? PersonalTaxCode, string? InsuranceNumber, string? BankCode,
    string? BankAccountNumber, Guid DepartmentId, Guid? PositionId, Guid? ProjectId, DateOnly EffectiveFrom) : ICommand<Guid>;

/// <summary>Sửa hồ sơ. Không có quyền xem nhạy cảm thì các trường nhạy cảm được giữ nguyên, bỏ qua giá trị gửi lên.</summary>
public sealed record UpdateEmployeeCommand(
    Guid Id, string FullName, DateOnly? DateOfBirth, string? Gender, string? Phone, string? Email, string? Address,
    string EmploymentType, string? IdentityNumber, string? PersonalTaxCode, string? InsuranceNumber, string? BankCode,
    string? BankAccountNumber, uint? Version) : ICommand;

public sealed record AssignEmployeeCommand(Guid Id, Guid DepartmentId, Guid? PositionId, Guid? ProjectId, DateOnly EffectiveFrom) : ICommand;

public sealed record ChangeEmployeeStatusCommand(Guid Id, string Status, DateOnly EffectiveFrom, string? Note) : ICommand;

public sealed record DeleteEmployeeCommand(Guid Id) : ICommand;

/// <summary>Kiểm tra đơn vị, vị trí, dự án của một phân công còn dùng được ở công ty hiện hành.</summary>
internal sealed class EmployeeReferenceGuard(
    IRepositoryBase<Department, Guid> departments, IRepositoryBase<Position, Guid> positions, IRepositoryBase<Project, Guid> projects)
{
    public async Task EnsureValidAsync(Guid departmentId, Guid? positionId, Guid? projectId, CancellationToken ct)
    {
        if (!await departments.FindAll(d => d.Id == departmentId && d.IsActive).AnyAsync(ct))
            throw new DepartmentNotFoundException(departmentId);
        if (positionId is { } p && !await positions.FindAll(x => x.Id == p && x.IsActive).AnyAsync(ct))
            throw new PositionNotFoundException(p);
        if (projectId is { } id && !await projects.FindAll(x => x.Id == id && x.Status == ProjectStatus.InProgress).AnyAsync(ct))
            throw new ProjectNotFoundException(id);
    }
}

internal sealed class EmployeeCommandHandlers(
    IRepositoryBase<Employee, Guid> employees,
    IRepositoryBase<User, Guid> users,
    IRepositoryBase<Project, Guid> projects,
    EmployeeReferenceGuard references,
    UserAdminGuard adminGuard,
    DataScopeService scopes,
    ICurrentUser currentUser)
    : ICommandHandler<CreateEmployeeCommand, Guid>, ICommandHandler<UpdateEmployeeCommand>, ICommandHandler<AssignEmployeeCommand>,
      ICommandHandler<ChangeEmployeeStatusCommand>, ICommandHandler<DeleteEmployeeCommand>
{
    public async Task<Result<Guid>> Handle(CreateEmployeeCommand r, CancellationToken ct)
    {
        var code = r.Code.Trim();
        // Mã nhân viên không trùng trong khách hàng (BR-HRM-04): kiểm tra cả công ty khác
        if (await employees.FindAll().IgnoreQueryFilters([QueryFilterNames.Company]).AnyAsync(e => e.Code == code, ct))
            throw new EmployeeCodeAlreadyExistsException(code);
        await references.EnsureValidAsync(r.DepartmentId, r.PositionId, r.ProjectId, ct);

        var employee = Employee.Create(code,
            new EmployeeProfile(r.FullName, r.DateOfBirth, r.Gender, r.Phone, r.Email, r.Address, Enum.Parse<EmploymentType>(r.EmploymentType, true)),
            new EmployeeSensitiveInfo(r.IdentityNumber, r.PersonalTaxCode, r.InsuranceNumber, r.BankCode, r.BankAccountNumber),
            new EmployeeAssignmentInfo(r.DepartmentId, r.PositionId, r.ProjectId, r.EffectiveFrom));
        await employees.AddAsync(employee, ct);
        return employee.Id;
    }

    public async Task<Result> Handle(UpdateEmployeeCommand r, CancellationToken ct)
    {
        var employee = await LoadInScopeAsync(r.Id, ct);
        employee.EnsureVersion(r.Version);
        employee.UpdateProfile(new EmployeeProfile(r.FullName, r.DateOfBirth, r.Gender, r.Phone, r.Email, r.Address,
            Enum.Parse<EmploymentType>(r.EmploymentType, true)));
        if (currentUser.HasPermission(HrmPermissions.EmployeeViewSensitive))
            employee.UpdateSensitive(new EmployeeSensitiveInfo(r.IdentityNumber, r.PersonalTaxCode, r.InsuranceNumber, r.BankCode, r.BankAccountNumber));
        return Result.Success();
    }

    public async Task<Result> Handle(AssignEmployeeCommand r, CancellationToken ct)
    {
        var employee = await LoadInScopeAsync(r.Id, ct);
        await references.EnsureValidAsync(r.DepartmentId, r.PositionId, r.ProjectId, ct);
        employee.Assign(new EmployeeAssignmentInfo(r.DepartmentId, r.PositionId, r.ProjectId, r.EffectiveFrom));
        return Result.Success();
    }

    /// <summary>
    /// Đổi trạng thái; nghỉ việc thì lên lịch khóa tài khoản liên kết vào ngày hiệu lực (DEC-018), nhận lại thì huỷ lịch.
    /// Ngoại lệ "một command một aggregate": nhân viên và tài khoản phải đổi cùng một giao dịch.
    /// </summary>
    public async Task<Result> Handle(ChangeEmployeeStatusCommand r, CancellationToken ct)
    {
        var employee = await LoadInScopeAsync(r.Id, ct);
        var status = Enum.Parse<EmploymentStatus>(r.Status, true);
        employee.ChangeStatus(status, r.EffectiveFrom, r.Note);

        if (status == EmploymentStatus.Left)
            await adminGuard.ScheduleLockForEmployeeAsync(employee.Id, r.EffectiveFrom, ct);
        else if (status == EmploymentStatus.Working)
            await adminGuard.CancelLockForEmployeeAsync(employee.Id, ct);
        return Result.Success();
    }

    public async Task<Result> Handle(DeleteEmployeeCommand r, CancellationToken ct)
    {
        var employee = await LoadInScopeAsync(r.Id, ct);
        // BR-HRM-07: mở rộng kiểm tra chấm công, bảng lương, tạm ứng khi các phân hệ đó tham chiếu nhân viên
        var linked = await users.FindAll(u => u.EmployeeId == r.Id).AnyAsync(ct)
                     || await projects.FindAll(p => p.ManagerEmployeeId == r.Id).AnyAsync(ct);
        if (linked)
            throw new EmployeeInUseException();
        employees.Remove(employee);
        return Result.Success();
    }

    private async Task<Employee> LoadInScopeAsync(Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(HrmPermissions.Module, ct);
        return await employees.FindAllTracking(e => e.Id == id, e => e.Assignments, e => e.StatusHistory)
                   .InScope(scope, scopes.Today).AsSplitQuery().SingleOrDefaultAsync(ct)
               ?? throw new EmployeeNotFoundException(id);
    }
}

internal sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Vui lòng nhập mã nhân viên.").MaximumLength(50);
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Vui lòng nhập họ tên.").MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().WithMessage("Email không đúng định dạng.").When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.EmploymentType).Must(v => Enum.TryParse<EmploymentType>(v, true, out _)).WithMessage("Loại nhân sự không hợp lệ.");
        RuleFor(x => x.DepartmentId).NotEmpty().WithMessage("Vui lòng chọn đơn vị.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Vui lòng chọn ngày hiệu lực.");
    }
}

internal sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Vui lòng nhập họ tên.").MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().WithMessage("Email không đúng định dạng.").When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.EmploymentType).Must(v => Enum.TryParse<EmploymentType>(v, true, out _)).WithMessage("Loại nhân sự không hợp lệ.");
    }
}

internal sealed class AssignEmployeeCommandValidator : AbstractValidator<AssignEmployeeCommand>
{
    public AssignEmployeeCommandValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty().WithMessage("Vui lòng chọn đơn vị.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Vui lòng chọn ngày hiệu lực.");
    }
}

internal sealed class ChangeEmployeeStatusCommandValidator : AbstractValidator<ChangeEmployeeStatusCommand>
{
    public ChangeEmployeeStatusCommandValidator()
    {
        RuleFor(x => x.Status).Must(v => Enum.TryParse<EmploymentStatus>(v, true, out _)).WithMessage("Trạng thái không hợp lệ.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Vui lòng chọn ngày hiệu lực.");
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
