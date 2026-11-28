using Bms.Domain.Admin.Users;
using Bms.Domain.Hrm.Employees;
using BuildingBlocks.Contracts.Domain.DDD;

namespace Bms.UnitTests.Admin;

public sealed class EmployeeDomainTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static Employee NewEmployee() => Employee.Create("NV1",
        new EmployeeProfile("Nguyễn Văn A", null, null, null, null, null, EmploymentType.Official),
        new EmployeeSensitiveInfo("001", null, null, null, null),
        new EmployeeAssignmentInfo(Guid.CreateVersion7(), null, null, Start));

    [Fact]
    public void Create_StartsWorkingWithOneOpenAssignment()
    {
        var employee = NewEmployee();

        Assert.Equal(EmploymentStatus.Working, Assert.Single(employee.StatusHistory).Status);
        Assert.Null(Assert.Single(employee.Assignments).EffectiveTo);
    }

    [Fact]
    public void Assign_ClosesPreviousAssignmentTheDayBefore()
    {
        var employee = NewEmployee();
        employee.Assign(new EmployeeAssignmentInfo(Guid.CreateVersion7(), null, null, new DateOnly(2026, 6, 1)));

        var first = employee.Assignments.MinBy(a => a.EffectiveFrom)!;
        Assert.Equal(new DateOnly(2026, 5, 31), first.EffectiveTo);
        Assert.Equal(2, employee.Assignments.Count);
    }

    [Fact]
    public void Assign_NotAfterLatest_ThrowsBusinessRuleException()
    {
        var employee = NewEmployee();
        Assert.Throws<BusinessRuleValidationException>(() =>
            employee.Assign(new EmployeeAssignmentInfo(Guid.CreateVersion7(), null, null, Start)));
    }

    [Fact]
    public void ChangeStatus_LeftThenSuspended_ThrowsBusinessRuleException()
    {
        var employee = NewEmployee();
        employee.ChangeStatus(EmploymentStatus.Left, new DateOnly(2026, 3, 1), null);

        Assert.Throws<BusinessRuleValidationException>(() =>
            employee.ChangeStatus(EmploymentStatus.Suspended, new DateOnly(2026, 4, 1), null));
    }

    [Fact]
    public void ChangeStatus_DateBeforeLatest_ThrowsBusinessRuleException()
    {
        var employee = NewEmployee();
        employee.ChangeStatus(EmploymentStatus.Suspended, new DateOnly(2026, 3, 1), null);

        Assert.Throws<BusinessRuleValidationException>(() =>
            employee.ChangeStatus(EmploymentStatus.Working, new DateOnly(2026, 2, 1), null));
    }

    [Fact]
    public void User_AutoLock_TakesEffectOnScheduledDate()
    {
        var user = User.Create("a", "A", null, null, "hash");
        user.ScheduleAutoLock(new DateOnly(2026, 3, 1));

        Assert.False(user.IsLockedOn(new DateOnly(2026, 2, 28)));
        Assert.True(user.IsLockedOn(new DateOnly(2026, 3, 1)));

        user.Unlock();
        Assert.False(user.IsLockedOn(new DateOnly(2026, 3, 1)));
    }
}
