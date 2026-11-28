using Bms.Domain.Admin.Roles;
using Bms.Domain.Admin.Users;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Projects;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Authorization;

/// <summary>Phạm vi dữ liệu đã tính cho người dùng hiện tại tại một phân hệ.</summary>
public sealed record DataScopeFilter(bool All, Guid[] DepartmentIds, Guid[] ProjectIds, Guid? UserId, Guid? EmployeeId);

/// <summary>
/// Tính phạm vi dữ liệu (multi-tenancy-and-security.md): hợp phạm vi của các vai trò tại công ty được đọc,
/// theo từng phân hệ. Vai trò không khai báo phạm vi cho phân hệ thì coi là "của mình".
/// Bản ghi của chính mình (do mình tạo / mình phụ trách) luôn nằm trong phạm vi.
/// </summary>
public sealed class DataScopeService(
    IRepositoryBase<User, Guid> users,
    IRepositoryBase<Role, Guid> roles,
    IRepositoryBase<Employee, Guid> employees,
    IRepositoryBase<Department, Guid> departments,
    ICurrentUser currentUser,
    ICompanyContext companyContext,
    TimeProvider timeProvider)
{
    private readonly Dictionary<string, DataScopeFilter> _cache = [];

    public DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    public async Task<DataScopeFilter> GetAsync(string module, CancellationToken ct)
    {
        if (_cache.TryGetValue(module, out var cached))
            return cached;

        var filter = await BuildAsync(module, ct);
        _cache[module] = filter;
        return filter;
    }

    private async Task<DataScopeFilter> BuildAsync(string module, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var user = userId is null ? null
            : await users.FindAll(u => u.Id == userId, u => u.RoleAssignments, u => u.ProjectAccesses).SingleOrDefaultAsync(ct);
        if (user is null)
            return new DataScopeFilter(false, [], [], null, null);

        var readable = companyContext.ReadableCompanyIds;
        var roleIds = user.RoleAssignments.Where(a => readable.Contains(a.CompanyId)).Select(a => a.RoleId).ToList();
        var assigned = await roles.FindAll(r => roleIds.Contains(r.Id), r => r.DataScopes).ToListAsync(ct);
        var scopes = assigned.SelectMany(r => r.DataScopes.Where(s => s.Module == module).Select(s => s.Scope)).ToHashSet();

        if (assigned.Any(r => r.IsSystem) || scopes.Contains(DataScope.All))
            return new DataScopeFilter(true, [], [], user.Id, user.EmployeeId);

        var projectIds = scopes.Contains(DataScope.Project)
            ? user.ProjectAccesses.Where(p => readable.Contains(p.CompanyId)).Select(p => p.ProjectId).ToArray()
            : [];
        var departmentIds = await GetDepartmentIdsAsync(user.EmployeeId, scopes, ct);
        return new DataScopeFilter(false, departmentIds, projectIds, user.Id, user.EmployeeId);
    }

    /// <summary>Đơn vị của phân công hiện hành; chưa liên kết nhân viên → rỗng.</summary>
    private async Task<Guid[]> GetDepartmentIdsAsync(Guid? employeeId, HashSet<DataScope> scopes, CancellationToken ct)
    {
        var useTree = scopes.Contains(DataScope.DepartmentTree);
        if (employeeId is null || (!useTree && !scopes.Contains(DataScope.Department)))
            return [];

        var today = Today;
        var departmentId = await employees.FindAll(e => e.Id == employeeId)
            .SelectMany(e => e.Assignments)
            .Where(a => a.EffectiveFrom <= today && (a.EffectiveTo == null || a.EffectiveTo >= today))
            .OrderByDescending(a => a.EffectiveFrom)
            .Select(a => (Guid?)a.DepartmentId)
            .FirstOrDefaultAsync(ct);
        if (departmentId is null)
            return [];
        if (!useTree)
            return [departmentId.Value];

        var path = await departments.FindAll(d => d.Id == departmentId).Select(d => d.Path).SingleOrDefaultAsync(ct);
        return path is null ? [departmentId.Value]
            : await departments.FindAll(d => d.Path.StartsWith(path)).Select(d => d.Id).ToArrayAsync(ct);
    }
}

/// <summary>Áp phạm vi ở tầng query (không lọc sau khi đã lấy dữ liệu). Dùng như nhau cho danh sách, chi tiết, xuất.</summary>
public static class DataScopeQueryExtensions
{
    /// <summary>Dự án thuộc phạm vi khi khớp MỘT thuộc tính: đơn vị phụ trách, dự án được gán (kể cả dự án con), người tạo / phụ trách.</summary>
    public static IQueryable<Project> InScope(this IQueryable<Project> query, DataScopeFilter f) =>
        f.All ? query : query.Where(p =>
            (p.DepartmentId != null && f.DepartmentIds.Contains(p.DepartmentId.Value))
            || f.ProjectIds.Contains(p.Id)
            || (p.ParentProjectId != null && f.ProjectIds.Contains(p.ParentProjectId.Value))
            || p.CreatedBy == f.UserId
            || (f.EmployeeId != null && p.ManagerEmployeeId == f.EmployeeId));

    /// <summary>Nhân viên thuộc phạm vi theo phân công hiện hành (đơn vị hoặc dự án), hoặc là chính mình / do mình tạo.</summary>
    public static IQueryable<Employee> InScope(this IQueryable<Employee> query, DataScopeFilter f, DateOnly today) =>
        f.All ? query : query.Where(e =>
            e.Id == f.EmployeeId
            || e.CreatedBy == f.UserId
            || e.Assignments.Any(a => a.EffectiveFrom <= today && (a.EffectiveTo == null || a.EffectiveTo >= today)
                && (f.DepartmentIds.Contains(a.DepartmentId)
                    || (a.ProjectId != null && f.ProjectIds.Contains(a.ProjectId.Value)))));
}
