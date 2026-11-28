using Bms.Application.Hrm;
using Bms.Application.Hrm.Employees;
using Bms.Application.Hrm.Positions;
using Bms.Presentation.Abstractions;
using BuildingBlocks.Shared;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Bms.Presentation.Controllers.V1.Hrm;

/// <summary>Hồ sơ nhân viên của công ty đang làm việc (HRM-02), lọc theo phạm vi dữ liệu.</summary>
[Route($"{AppConstants.ApiV1Prefix}/hrm/employees")]
public sealed class EmployeeController(ISender sender) : FileControllerBase(sender)
{
    public sealed record AssignRequest(Guid DepartmentId, Guid? PositionId, Guid? ProjectId, DateOnly EffectiveFrom);

    public sealed record StatusRequest(string Status, DateOnly EffectiveFrom, string? Note);

    [HttpGet, HasPermission(HrmPermissions.EmployeeView)]
    public Task<IActionResult> List([FromQuery] GetEmployeesQuery query, CancellationToken ct) => SendAsync(query, ct);

    [HttpGet("{id:guid}"), HasPermission(HrmPermissions.EmployeeView)]
    public Task<IActionResult> Get(Guid id, CancellationToken ct) => SendAsync(new GetEmployeeQuery(id), ct);

    [HttpPost, HasPermission(HrmPermissions.EmployeeCreate)]
    public Task<IActionResult> Create([FromBody] CreateEmployeeCommand command, CancellationToken ct) => SendAsync(command, ct);

    [HttpPut("{id:guid}"), HasPermission(HrmPermissions.EmployeeUpdate)]
    public Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeCommand command, CancellationToken ct) =>
        SendAsync(command with { Id = id }, ct);

    [HttpPost("{id:guid}/assignments"), HasPermission(HrmPermissions.EmployeeUpdate)]
    public Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest r, CancellationToken ct) =>
        SendAsync(new AssignEmployeeCommand(id, r.DepartmentId, r.PositionId, r.ProjectId, r.EffectiveFrom), ct);

    [HttpPost("{id:guid}/status"), HasPermission(HrmPermissions.EmployeeUpdate)]
    public Task<IActionResult> ChangeStatus(Guid id, [FromBody] StatusRequest r, CancellationToken ct) =>
        SendAsync(new ChangeEmployeeStatusCommand(id, r.Status, r.EffectiveFrom, r.Note), ct);

    [HttpDelete("{id:guid}"), HasPermission(HrmPermissions.EmployeeDelete)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => SendAsync(new DeleteEmployeeCommand(id), ct);

    /// <summary>Nhập Excel: commit=false chỉ kiểm tra; commit=true ghi các dòng hợp lệ (DEC-021).</summary>
    [HttpPost("import"), HasPermission(HrmPermissions.EmployeeImport), RequestSizeLimit(ImportMaxBytes)]
    public async Task<IActionResult> Import(IFormFile file, [FromQuery] bool commit, CancellationToken ct) =>
        await SendAsync(new ImportEmployeesCommand(await ReadAsync(file, ct), commit), ct);

    [HttpGet("import-template"), HasPermission(HrmPermissions.EmployeeImport)]
    public Task<IActionResult> Template(CancellationToken ct) => SendFileAsync(new GetEmployeeTemplateQuery(), ExcelContentType, ct);

    [HttpGet("export"), HasPermission(HrmPermissions.EmployeeExport)]
    public Task<IActionResult> Export(CancellationToken ct) => SendFileAsync(new ExportEmployeesQuery(), ExcelContentType, ct);
}

/// <summary>Vị trí / chức danh dùng chung cả tập đoàn (HRM-03).</summary>
[Route($"{AppConstants.ApiV1Prefix}/hrm/positions")]
public sealed class PositionController(ISender sender) : FileControllerBase(sender)
{
    public sealed record ActiveRequest(bool IsActive);

    [HttpGet, HasPermission(HrmPermissions.PositionView)]
    public Task<IActionResult> List([FromQuery] GetPositionsQuery query, CancellationToken ct) => SendAsync(query, ct);

    [HttpPost, HasPermission(HrmPermissions.PositionCreate)]
    public Task<IActionResult> Create([FromBody] CreatePositionCommand command, CancellationToken ct) => SendAsync(command, ct);

    [HttpPut("{id:guid}"), HasPermission(HrmPermissions.PositionUpdate)]
    public Task<IActionResult> Update(Guid id, [FromBody] UpdatePositionCommand command, CancellationToken ct) =>
        SendAsync(command with { Id = id }, ct);

    [HttpPost("{id:guid}/active"), HasPermission(HrmPermissions.PositionUpdate)]
    public Task<IActionResult> SetActive(Guid id, [FromBody] ActiveRequest request, CancellationToken ct) =>
        SendAsync(new SetPositionActiveCommand(id, request.IsActive), ct);

    [HttpDelete("{id:guid}"), HasPermission(HrmPermissions.PositionDelete)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => SendAsync(new DeletePositionCommand(id), ct);

    [HttpPost("import"), HasPermission(HrmPermissions.PositionImport), RequestSizeLimit(ImportMaxBytes)]
    public async Task<IActionResult> Import(IFormFile file, [FromQuery] bool commit, CancellationToken ct) =>
        await SendAsync(new ImportPositionsCommand(await ReadAsync(file, ct), commit), ct);

    [HttpGet("export"), HasPermission(HrmPermissions.PositionExport)]
    public Task<IActionResult> Export(CancellationToken ct) => SendFileAsync(new ExportPositionsQuery(), ExcelContentType, ct);
}
