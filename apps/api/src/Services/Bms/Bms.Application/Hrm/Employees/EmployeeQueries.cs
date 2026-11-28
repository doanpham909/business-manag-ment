using Bms.Application.Authorization;
using Bms.Application.Common.Paging;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Hrm.Employees;

public sealed record EmployeeListItem(
    Guid Id, string Code, string FullName, string? Phone, string? Email, EmploymentType EmploymentType,
    EmploymentStatus? Status, string? DepartmentName, string? PositionName);

public sealed record EmployeeAssignmentResponse(
    Guid Id, Guid DepartmentId, string? DepartmentName, Guid? PositionId, string? PositionName, Guid? ProjectId,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo);

public sealed record EmployeeStatusResponse(Guid Id, EmploymentStatus Status, DateOnly EffectiveFrom, string? Note);

/// <summary>Chi tiết hồ sơ. Các trường nhạy cảm là null khi người xem không có quyền và không phải chính mình (BR-SEC-04).</summary>
public sealed record EmployeeDetail(
    Guid Id, string Code, string FullName, DateOnly? DateOfBirth, string? Gender, string? Phone, string? Email,
    string? Address, EmploymentType EmploymentType, EmploymentStatus? Status, bool CanViewSensitive,
    string? IdentityNumber, string? PersonalTaxCode, string? InsuranceNumber, string? BankCode, string? BankAccountNumber,
    IReadOnlyList<EmployeeAssignmentResponse> Assignments, IReadOnlyList<EmployeeStatusResponse> StatusHistory, uint Version);

public sealed record GetEmployeesQuery(
    int PageIndex = 1, int PageSize = 20, string? SearchTerm = null, EmploymentStatus? Status = null, Guid? DepartmentId = null)
    : IQuery<PagedResult<EmployeeListItem>>;

public sealed record GetEmployeeQuery(Guid Id) : IQuery<EmployeeDetail>;

internal sealed class EmployeeQueryHandlers(
    IRepositoryBase<Employee, Guid> employees,
    IRepositoryBase<Department, Guid> departments,
    IRepositoryBase<Position, Guid> positions,
    DataScopeService scopes,
    ICurrentUser currentUser)
    : IQueryHandler<GetEmployeesQuery, PagedResult<EmployeeListItem>>, IQueryHandler<GetEmployeeQuery, EmployeeDetail>
{
    public async Task<Result<PagedResult<EmployeeListItem>>> Handle(GetEmployeesQuery request, CancellationToken ct)
    {
        var today = scopes.Today;
        var scope = await scopes.GetAsync(HrmPermissions.Module, ct);
        var query = employees.FindAll().InScope(scope, today);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(e.Code, term) || EF.Functions.ILike(e.FullName, term));
        }

        var rows = query.Select(e => new
        {
            Employee = e,
            Status = e.StatusHistory.Where(h => h.EffectiveFrom <= today)
                .OrderByDescending(h => h.EffectiveFrom).ThenByDescending(h => h.Id)
                .Select(h => (EmploymentStatus?)h.Status).FirstOrDefault(),
            Assignment = e.Assignments.Where(a => a.EffectiveFrom <= today && (a.EffectiveTo == null || a.EffectiveTo >= today))
                .OrderByDescending(a => a.EffectiveFrom).FirstOrDefault(),
        });

        if (request.Status.HasValue)
            rows = rows.Where(r => r.Status == request.Status);
        if (request.DepartmentId.HasValue)
            rows = rows.Where(r => r.Assignment != null && r.Assignment.DepartmentId == request.DepartmentId);

        return await rows.OrderBy(r => r.Employee.Code)
            .Select(r => new EmployeeListItem(
                r.Employee.Id, r.Employee.Code, r.Employee.FullName, r.Employee.Phone, r.Employee.Email,
                r.Employee.EmploymentType, r.Status,
                departments.FindAll(null).Where(d => r.Assignment != null && d.Id == r.Assignment.DepartmentId).Select(d => d.Name).FirstOrDefault(),
                positions.FindAll(null).Where(p => r.Assignment != null && p.Id == r.Assignment.PositionId).Select(p => p.Name).FirstOrDefault()))
            .ToPagedResultAsync(request.PageIndex, request.PageSize, ct);
    }

    public async Task<Result<EmployeeDetail>> Handle(GetEmployeeQuery request, CancellationToken ct)
    {
        var today = scopes.Today;
        var scope = await scopes.GetAsync(HrmPermissions.Module, ct);
        var e = await employees.FindAll(x => x.Id == request.Id, x => x.Assignments, x => x.StatusHistory)
                    .InScope(scope, today).AsSplitQuery().SingleOrDefaultAsync(ct)
                ?? throw new EmployeeNotFoundException(request.Id);

        var departmentIds = e.Assignments.Select(a => a.DepartmentId).Distinct().ToList();
        var positionIds = e.Assignments.Where(a => a.PositionId != null).Select(a => a.PositionId!.Value).Distinct().ToList();
        var departmentNames = await departments.FindAll(d => departmentIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, ct);
        var positionNames = await positions.FindAll(p => positionIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name, ct);

        var canSee = currentUser.HasPermission(HrmPermissions.EmployeeViewSensitive) || e.Id == scope.EmployeeId;
        var status = e.StatusHistory.Where(h => h.EffectiveFrom <= today)
            .OrderByDescending(h => h.EffectiveFrom).ThenByDescending(h => h.Id).FirstOrDefault()?.Status;

        return new EmployeeDetail(
            e.Id, e.Code, e.FullName, e.DateOfBirth, e.Gender, e.Phone, e.Email, e.Address, e.EmploymentType, status, canSee,
            canSee ? e.IdentityNumber : null, canSee ? e.PersonalTaxCode : null, canSee ? e.InsuranceNumber : null,
            canSee ? e.BankCode : null, canSee ? e.BankAccountNumber : null,
            e.Assignments.OrderByDescending(a => a.EffectiveFrom).Select(a => new EmployeeAssignmentResponse(
                a.Id, a.DepartmentId, departmentNames.GetValueOrDefault(a.DepartmentId), a.PositionId,
                a.PositionId is { } p ? positionNames.GetValueOrDefault(p) : null, a.ProjectId, a.EffectiveFrom, a.EffectiveTo)).ToList(),
            e.StatusHistory.OrderByDescending(h => h.EffectiveFrom).ThenByDescending(h => h.Id)
                .Select(h => new EmployeeStatusResponse(h.Id, h.Status, h.EffectiveFrom, h.Note)).ToList(),
            e.Version);
    }
}
