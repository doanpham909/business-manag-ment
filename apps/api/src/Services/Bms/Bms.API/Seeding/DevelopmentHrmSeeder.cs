using System.Security.Claims;
using Bms.Domain.Admin.Companies;
using Bms.Domain.Admin.Users;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using Bms.Domain.Projects;
using Bms.Persistence;
using BuildingBlocks.Shared;
using Microsoft.EntityFrameworkCore;

namespace Bms.API.Seeding;

/// <summary>
/// CHỈ Development: bổ sung dữ liệu mẫu Nhân sự (GĐ 2.3) cho database đã có dữ liệu của GĐ trước —
/// vị trí, nhân viên của công ty XD01, liên kết tài khoản demo với nhân viên, gán dự án cho vai trò theo dự án.
/// Chạy một lần (bỏ qua khi đã có vị trí). Ghi trong ngữ cảnh tenant + công ty XD01 (như một request thật) để
/// interceptor chống ghi chéo tenant/công ty vẫn kiểm tra đầy đủ.
/// </summary>
public static class DevelopmentHrmSeeder
{
    private static readonly (string Code, string Name)[] Positions =
    [
        ("GD", "Giám đốc"), ("TP", "Trưởng phòng"), ("KT", "Kế toán viên"), ("KTT", "Kế toán trưởng"),
        ("CVNS", "Chuyên viên nhân sự"), ("CVTL", "Chuyên viên tiền lương"), ("CHT", "Chỉ huy trưởng"),
        ("TK", "Thủ kho"), ("MH", "Nhân viên mua hàng"), ("NV", "Nhân viên"),
    ];

    private static readonly (string Username, string Code, string Department, string Position, bool ProjectScoped)[] Links =
    [
        ("truongphong", "NV0001", "PKT", "TP", false),
        ("nhansu", "NV0002", "PNS", "CVNS", false),
        ("tienluong", "NV0003", "PNS", "CVTL", false),
        ("ketoan", "NV0004", "PKT", "KT", false),
        ("ketoantruong", "NV0005", "PKT", "KTT", false),
        ("muahang", "NV0006", "PKT", "MH", true),
        ("thukho", "NV0007", "BCH01", "TK", true),
        ("chihuy", "NV0008", "BCH01", "CHT", true),
        ("nhanvien", "NV0009", "PNS", "NV", false),
    ];

    public static async Task SeedDevelopmentHrmAsync(this WebApplication app)
    {
        (Guid TenantId, Guid CompanyId)? target;
        await using (var probe = app.Services.CreateAsyncScope())
        {
            var probeDb = probe.ServiceProvider.GetRequiredService<BmsDbContext>();
            if (await probeDb.Set<Position>().IgnoreQueryFilters().AnyAsync())
                return;
            target = await probeDb.Set<Company>().IgnoreQueryFilters().Where(c => c.Code == "XD01")
                .Select(c => new ValueTuple<Guid, Guid>(c.TenantId, c.Id)).FirstOrDefaultAsync();
        }

        if (target is not { } ids || ids.TenantId == Guid.Empty)
            return;

        await using var scope = app.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimNames.TenantId, ids.TenantId.ToString()), new Claim(ClaimNames.CompanyId, ids.CompanyId.ToString())],
                authenticationType: "development-seed")),
        };
        var db = scope.ServiceProvider.GetRequiredService<BmsDbContext>();
        var company = await db.Set<Company>().SingleAsync(c => c.Id == ids.CompanyId);

        var tenantId = company.TenantId;
        var positions = Positions.ToDictionary(p => p.Code, p => Position.Create(p.Code, p.Name, null, tenantId));
        db.AddRange(positions.Values);

        var departments = await db.Set<Department>().ToDictionaryAsync(d => d.Code, d => d.Id);
        var tower = await db.Set<Project>().FirstOrDefaultAsync(p => p.Code == "DA-TOA-A");
        var usernames = Links.Select(l => l.Username).ToList();
        var users = await db.Set<User>()
            .Include(u => u.CompanyAccesses).Include(u => u.ProjectAccesses)
            .Where(u => usernames.Contains(u.Username)).ToDictionaryAsync(u => u.Username);

        foreach (var link in Links)
        {
            if (!users.TryGetValue(link.Username, out var user) || !departments.TryGetValue(link.Department, out var departmentId))
                continue;

            var projectId = link.ProjectScoped ? tower?.Id : null;
            var employee = Employee.Create(link.Code,
                new EmployeeProfile(user.FullName, null, null, null, user.Email, null, EmploymentType.Official),
                new EmployeeSensitiveInfo($"0010900{link.Code[^4..]}", null, null, "VCB", $"00110000{link.Code[^4..]}"),
                new EmployeeAssignmentInfo(departmentId, positions[link.Position].Id, projectId, new DateOnly(2026, 1, 1)));
            db.Add(employee);

            user.LinkEmployee(employee.Id);
            if (projectId is { } id)
                user.SetProjects(company.Id, [id]);
        }

        await db.SaveChangesAsync();
        app.Logger.LogInformation("Seeded development HRM demo data");
    }
}
