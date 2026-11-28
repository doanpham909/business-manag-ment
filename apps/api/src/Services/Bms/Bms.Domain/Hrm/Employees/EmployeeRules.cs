using BuildingBlocks.Contracts.Domain.DDD;
using BuildingBlocks.Contracts.Domain.Exceptions;

namespace Bms.Domain.Hrm.Employees;

public sealed class AssignmentMustStartAfterLatestRule(DateOnly? latest, DateOnly effectiveFrom) : IBusinessRule
{
    public bool IsBroken() => latest.HasValue && effectiveFrom <= latest.Value;

    public string Message => "Ngày hiệu lực của phân công mới phải sau ngày hiệu lực của phân công gần nhất.";

    public string FieldName => "EffectiveFrom";
}

public sealed class StatusDateMustNotBeBeforeLatestRule(DateOnly? latest, DateOnly effectiveFrom) : IBusinessRule
{
    public bool IsBroken() => latest.HasValue && effectiveFrom < latest.Value;

    public string Message => "Ngày hiệu lực không được trước ngày của trạng thái gần nhất.";

    public string FieldName => "EffectiveFrom";
}

/// <summary>Đang làm việc ↔ Tạm nghỉ; Đang làm việc / Tạm nghỉ → Nghỉ việc; Nghỉ việc → Đang làm việc (nhận lại).</summary>
public sealed class EmployeeStatusTransitionMustBeValidRule(EmploymentStatus? from, EmploymentStatus to) : IBusinessRule
{
    public bool IsBroken() => from == to || (from, to) is (EmploymentStatus.Left, EmploymentStatus.Suspended);

    public string Message => "Không chuyển được sang trạng thái này từ trạng thái hiện tại.";

    public string FieldName => "Status";
}

public sealed class EmployeeNotFoundException(Guid id) : NotFoundException($"Không tìm thấy nhân viên (Id = {id}).");

public sealed class EmployeeCodeAlreadyExistsException(string code)
    : ConflictException($"Mã nhân viên \"{code}\" đã tồn tại.");

public sealed class EmployeeInUseException()
    : ConflictException("Nhân viên đã có dữ liệu liên quan, không xóa được. Hãy đổi trạng thái sang Nghỉ việc.");

public sealed class DepartmentHasEmployeesException()
    : ConflictException("Đơn vị còn nhân viên đang công tác, không ngừng hoạt động hoặc xóa được.");
