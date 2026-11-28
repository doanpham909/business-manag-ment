using Bms.Application.Common.Excel;
using Bms.Application.Common.Paging;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Hrm.Positions;

public sealed record PositionResponse(Guid Id, string Code, string Name, string? Description, bool IsActive, uint Version);

public sealed record GetPositionsQuery(int PageIndex = 1, int PageSize = 20, string? SearchTerm = null, bool ActiveOnly = false)
    : IQuery<PagedResult<PositionResponse>>;

public sealed record CreatePositionCommand(string Code, string Name, string? Description) : ICommand<Guid>;

public sealed record UpdatePositionCommand(Guid Id, string Name, string? Description, uint? Version) : ICommand;

public sealed record SetPositionActiveCommand(Guid Id, bool IsActive) : ICommand;

public sealed record DeletePositionCommand(Guid Id) : ICommand;

public sealed record ImportPositionsCommand(byte[] Content, bool Commit) : ICommand<ImportResult>;

public sealed record ExportPositionsQuery : IQuery<ExportFile>;

internal sealed class PositionHandlers(
    IRepositoryBase<Position, Guid> positions, IRepositoryBase<Employee, Guid> employees, IExcelService excel)
    : IQueryHandler<GetPositionsQuery, PagedResult<PositionResponse>>, ICommandHandler<CreatePositionCommand, Guid>,
      ICommandHandler<UpdatePositionCommand>, ICommandHandler<SetPositionActiveCommand>, ICommandHandler<DeletePositionCommand>,
      ICommandHandler<ImportPositionsCommand, ImportResult>, IQueryHandler<ExportPositionsQuery, ExportFile>
{
    private const string CodeColumn = "Mã";
    private const string NameColumn = "Tên";
    private const string DescriptionColumn = "Mô tả";

    public async Task<Result<PagedResult<PositionResponse>>> Handle(GetPositionsQuery r, CancellationToken ct)
    {
        var query = positions.FindAll();
        if (r.ActiveOnly)
            query = query.Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(r.SearchTerm))
        {
            var term = $"%{r.SearchTerm.Trim()}%";
            query = query.Where(p => EF.Functions.ILike(p.Code, term) || EF.Functions.ILike(p.Name, term));
        }

        return await query.OrderBy(p => p.Name)
            .Select(p => new PositionResponse(p.Id, p.Code, p.Name, p.Description, p.IsActive, p.Version))
            .ToPagedResultAsync(r.PageIndex, r.PageSize, ct);
    }

    public async Task<Result<Guid>> Handle(CreatePositionCommand r, CancellationToken ct)
    {
        var code = r.Code.Trim();
        if (await positions.FindAll(p => p.Code == code).AnyAsync(ct))
            throw new PositionCodeAlreadyExistsException(code);
        var position = Position.Create(code, r.Name, r.Description);
        await positions.AddAsync(position, ct);
        return position.Id;
    }

    public async Task<Result> Handle(UpdatePositionCommand r, CancellationToken ct)
    {
        var position = await positions.FindByIdAsync(r.Id, ct) ?? throw new PositionNotFoundException(r.Id);
        position.EnsureVersion(r.Version);
        position.Update(r.Name, r.Description);
        return Result.Success();
    }

    public async Task<Result> Handle(SetPositionActiveCommand r, CancellationToken ct)
    {
        var position = await positions.FindByIdAsync(r.Id, ct) ?? throw new PositionNotFoundException(r.Id);
        position.SetActive(r.IsActive);
        return Result.Success();
    }

    public async Task<Result> Handle(DeletePositionCommand r, CancellationToken ct)
    {
        var position = await positions.FindByIdAsync(r.Id, ct) ?? throw new PositionNotFoundException(r.Id);
        // Vị trí dùng chung: kiểm tra phân công ở mọi công ty
        if (await employees.FindAll().IgnoreQueryFilters([QueryFilterNames.Company]).AnyAsync(e => e.Assignments.Any(a => a.PositionId == r.Id), ct))
            throw new PositionInUseException();
        positions.Remove(position);
        return Result.Success();
    }

    public async Task<Result<ImportResult>> Handle(ImportPositionsCommand r, CancellationToken ct)
    {
        var rows = ImportHelper.ReadRows(excel, r.Content);
        var errors = new List<ImportError>();
        var used = (await positions.FindAll().Select(p => p.Code).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var valid = new List<Position>();
        foreach (var row in rows)
        {
            var reader = new ImportRowReader(row, errors);
            var code = reader.Required(CodeColumn);
            var name = reader.Required(NameColumn);
            if (code.Length > 0 && !used.Add(code))
                reader.Error(CodeColumn, "Mã đã tồn tại hoặc bị trùng trong tệp.");
            if (reader.IsValid)
                valid.Add(Position.Create(code, name, reader.Optional(DescriptionColumn)));
        }

        if (r.Commit)
            await positions.AddRangeAsync(valid, ct);
        return new ImportResult(rows.Count, valid.Count, r.Commit ? valid.Count : 0, errors);
    }

    public async Task<Result<ExportFile>> Handle(ExportPositionsQuery r, CancellationToken ct)
    {
        var data = await positions.FindAll().OrderBy(p => p.Code).Select(p => new { p.Code, p.Name, p.Description }).ToListAsync(ct);
        return new ExportFile(excel.Write("Vị trí", [CodeColumn, NameColumn, DescriptionColumn],
            data.Select(p => (IReadOnlyList<object?>)[p.Code, p.Name, p.Description])), "vi-tri.xlsx");
    }
}

internal sealed class CreatePositionCommandValidator : AbstractValidator<CreatePositionCommand>
{
    public CreatePositionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Vui lòng nhập mã vị trí.").MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().WithMessage("Vui lòng nhập tên vị trí.").MaximumLength(255);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

internal sealed class UpdatePositionCommandValidator : AbstractValidator<UpdatePositionCommand>
{
    public UpdatePositionCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Vui lòng nhập tên vị trí.").MaximumLength(255);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
