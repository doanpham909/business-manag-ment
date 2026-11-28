using Bms.Domain.Common.Rules;
using BuildingBlocks.Contracts.Domain.DDD;
using BuildingBlocks.Contracts.Domain.Entities;
using BuildingBlocks.Contracts.Persistence;

namespace Bms.Domain.Hrm.Employees;

/// <summary>
/// Hồ sơ nhân viên (HRM-02). Thuộc đúng một công ty, không điều chuyển sang công ty khác (DEC-009, DEC-016).
/// Đổi đơn vị/vị trí bằng phân công mới có ngày hiệu lực; trạng thái làm việc lưu thành lịch sử có ngày hiệu lực,
/// nên trạng thái hiện hành là dòng lịch sử mới nhất đã tới ngày hiệu lực.
/// </summary>
public sealed class Employee : EventEntityAuditBase<Guid>, IAggregateRoot, ICompanyEntity, IVersioned
{
    private readonly List<EmployeeAssignment> _assignments = [];
    private readonly List<EmployeeStatusEntry> _statusHistory = [];

    public uint Version { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public EmploymentType EmploymentType { get; private set; }

    [Sensitive] public string? IdentityNumber { get; private set; }
    [Sensitive] public string? PersonalTaxCode { get; private set; }
    [Sensitive] public string? InsuranceNumber { get; private set; }
    [Sensitive] public string? BankCode { get; private set; }
    [Sensitive] public string? BankAccountNumber { get; private set; }

    public IReadOnlyCollection<EmployeeAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<EmployeeStatusEntry> StatusHistory => _statusHistory.AsReadOnly();

    private Employee() { }

    public static Employee Create(
        string code, EmployeeProfile profile, EmployeeSensitiveInfo sensitive, EmployeeAssignmentInfo assignment)
    {
        CheckRule(new TextMustNotBeEmptyRule(code, nameof(Code), "Mã nhân viên"));
        var employee = new Employee { Id = Guid.CreateVersion7(), Code = code.Trim() };
        employee.UpdateProfile(profile);
        employee.UpdateSensitive(sensitive);
        employee._assignments.Add(EmployeeAssignment.Create(employee.Id, assignment));
        employee._statusHistory.Add(EmployeeStatusEntry.Create(employee.Id, EmploymentStatus.Working, assignment.EffectiveFrom, null));
        return employee;
    }

    public void UpdateProfile(EmployeeProfile profile)
    {
        CheckRule(new TextMustNotBeEmptyRule(profile.FullName, nameof(FullName), "Họ tên"));
        FullName = profile.FullName.Trim();
        DateOfBirth = profile.DateOfBirth;
        Gender = profile.Gender?.Trim();
        Phone = profile.Phone?.Trim();
        Email = profile.Email?.Trim();
        Address = profile.Address?.Trim();
        EmploymentType = profile.EmploymentType;
    }

    public void UpdateSensitive(EmployeeSensitiveInfo info)
    {
        IdentityNumber = info.IdentityNumber?.Trim();
        PersonalTaxCode = info.PersonalTaxCode?.Trim();
        InsuranceNumber = info.InsuranceNumber?.Trim();
        BankCode = info.BankCode?.Trim();
        BankAccountNumber = info.BankAccountNumber?.Trim();
    }

    /// <summary>Tạo phân công mới; phân công đang mở kết thúc vào ngày liền trước (BR-HRM-06).</summary>
    public void Assign(EmployeeAssignmentInfo info)
    {
        var latest = _assignments.MaxBy(a => a.EffectiveFrom);
        CheckRule(new AssignmentMustStartAfterLatestRule(latest?.EffectiveFrom, info.EffectiveFrom));
        latest?.EndOn(info.EffectiveFrom.AddDays(-1));
        _assignments.Add(EmployeeAssignment.Create(Id, info));
    }

    /// <summary>Đổi trạng thái làm việc. Tính từ dòng lịch sử mới nhất, kể cả dòng có ngày hiệu lực trong tương lai.</summary>
    public void ChangeStatus(EmploymentStatus status, DateOnly effectiveFrom, string? note)
    {
        var latest = _statusHistory.MaxBy(s => s.Id);
        CheckRule(new EmployeeStatusTransitionMustBeValidRule(latest?.Status, status));
        CheckRule(new StatusDateMustNotBeBeforeLatestRule(latest?.EffectiveFrom, effectiveFrom));
        _statusHistory.Add(EmployeeStatusEntry.Create(Id, status, effectiveFrom, note));
    }
}

public sealed record EmployeeProfile(
    string FullName, DateOnly? DateOfBirth, string? Gender, string? Phone, string? Email, string? Address,
    EmploymentType EmploymentType);

public sealed record EmployeeSensitiveInfo(
    string? IdentityNumber, string? PersonalTaxCode, string? InsuranceNumber, string? BankCode, string? BankAccountNumber);

public sealed record EmployeeAssignmentInfo(Guid DepartmentId, Guid? PositionId, Guid? ProjectId, DateOnly EffectiveFrom);

public sealed class EmployeeAssignment : EntityBase<Guid>
{
    public Guid EmployeeId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid? PositionId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    private EmployeeAssignment() { }

    internal static EmployeeAssignment Create(Guid employeeId, EmployeeAssignmentInfo info) => new()
    {
        Id = Guid.CreateVersion7(),
        EmployeeId = employeeId,
        DepartmentId = info.DepartmentId,
        PositionId = info.PositionId,
        ProjectId = info.ProjectId,
        EffectiveFrom = info.EffectiveFrom,
    };

    internal void EndOn(DateOnly date) => EffectiveTo = date;
}

public sealed class EmployeeStatusEntry : EntityBase<Guid>
{
    public Guid EmployeeId { get; private set; }
    public EmploymentStatus Status { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public string? Note { get; private set; }

    private EmployeeStatusEntry() { }

    internal static EmployeeStatusEntry Create(Guid employeeId, EmploymentStatus status, DateOnly effectiveFrom, string? note) => new()
    {
        Id = Guid.CreateVersion7(),
        EmployeeId = employeeId,
        Status = status,
        EffectiveFrom = effectiveFrom,
        Note = note?.Trim(),
    };
}

public enum EmploymentStatus
{
    Working,
    Suspended,
    Left,
}

public enum EmploymentType
{
    Official,
    Seasonal,
    Contractor,
}
