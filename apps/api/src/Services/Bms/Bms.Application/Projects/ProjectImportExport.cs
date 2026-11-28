using Bms.Application.Authorization;
using Bms.Application.Common.Excel;
using Bms.Domain.Hrm.Departments;
using Bms.Domain.Projects;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Projects;

public sealed record ImportProjectsCommand(byte[] Content, bool Commit) : ICommand<ImportResult>;

public sealed record ExportProjectsQuery : IQuery<ExportFile>;

internal sealed class ProjectImportExportHandlers(
    IRepositoryBase<Project, Guid> projects, IRepositoryBase<Department, Guid> departments, IExcelService excel, DataScopeService scopes)
    : ICommandHandler<ImportProjectsCommand, ImportResult>, IQueryHandler<ExportProjectsQuery, ExportFile>
{
    private static readonly string[] Headers =
    [
        "Mã dự án", "Tên dự án", "Mã dự án cha", "Loại dự án", "Loại công trình", "Mã đơn vị phụ trách",
        "Địa điểm", "Ngày bắt đầu", "Ngày kết thúc", "Mô tả",
    ];

    public async Task<Result<ImportResult>> Handle(ImportProjectsCommand r, CancellationToken ct)
    {
        var rows = ImportHelper.ReadRows(excel, r.Content);
        var errors = new List<ImportError>();
        var known = await projects.FindAll().ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase, ct);
        var departmentIds = await departments.FindAll(d => d.IsActive).ToDictionaryAsync(d => d.Code, d => d.Id, StringComparer.OrdinalIgnoreCase, ct);
        var valid = new List<Project>();

        foreach (var row in rows)
        {
            var reader = new ImportRowReader(row, errors);
            var code = reader.Required(Headers[0]);
            var name = reader.Required(Headers[1]);
            var start = reader.Date(Headers[7]);
            var end = reader.Date(Headers[8]);
            if (code.Length > 0 && known.ContainsKey(code))
                reader.Error(Headers[0], "Mã dự án đã tồn tại hoặc bị trùng trong tệp.");
            if (start.HasValue && end.HasValue && end < start)
                reader.Error(Headers[8], "Ngày kết thúc không được trước ngày bắt đầu.");

            // Dự án cha phải đã có trong hệ thống hoặc nằm ở dòng phía trên
            Guid? parentId = null;
            if (reader.Optional(Headers[2]) is { } parentCode)
            {
                if (known.TryGetValue(parentCode, out var id))
                    parentId = id;
                else
                    reader.Error(Headers[2], $"Không có dự án mã \"{parentCode}\".");
            }

            Guid? departmentId = null;
            if (reader.Optional(Headers[5]) is { } departmentCode)
            {
                if (departmentIds.TryGetValue(departmentCode, out var id))
                    departmentId = id;
                else
                    reader.Error(Headers[5], $"Không có đơn vị đang hoạt động mã \"{departmentCode}\".");
            }

            if (!reader.IsValid)
                continue;

            var project = Project.Create(code, new ProjectInfo(name, parentId, reader.Optional(Headers[3]), reader.Optional(Headers[4]),
                reader.Optional(Headers[6]), departmentId, null, null, start, end, reader.Optional(Headers[9])));
            known[code] = project.Id;
            valid.Add(project);
        }

        if (r.Commit)
            await projects.AddRangeAsync(valid, ct);
        return new ImportResult(rows.Count, valid.Count, r.Commit ? valid.Count : 0, errors);
    }

    public async Task<Result<ExportFile>> Handle(ExportProjectsQuery r, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(ProjectPermissions.Module, ct);
        var data = await projects.FindAll().InScope(scope).OrderBy(p => p.Code).ToListAsync(ct);
        var codes = data.ToDictionary(p => p.Id, p => p.Code);
        var departmentCodes = await departments.FindAll().ToDictionaryAsync(d => d.Id, d => d.Code, ct);

        var rows = data.Select(p => (IReadOnlyList<object?>)
        [
            p.Code, p.Name, p.ParentProjectId is { } parent ? codes.GetValueOrDefault(parent) : null, p.ProjectTypeCode,
            p.ConstructionTypeCode, p.DepartmentId is { } d ? departmentCodes.GetValueOrDefault(d) : null, p.Location,
            p.StartDate?.ToString("dd/MM/yyyy"), p.EndDate?.ToString("dd/MM/yyyy"), p.Description,
        ]);
        return new ExportFile(excel.Write("Dự án", Headers, rows), "du-an.xlsx");
    }
}
