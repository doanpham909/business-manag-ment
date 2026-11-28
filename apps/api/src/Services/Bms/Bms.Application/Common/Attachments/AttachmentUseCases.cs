using Bms.Application.Authorization;
using Bms.Application.Common.Excel;
using Bms.Application.Hrm;
using Bms.Domain.Common.Attachments;
using Bms.Domain.Hrm.Employees;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Domain.Exceptions;
using BuildingBlocks.Contracts.Messaging;
using BuildingBlocks.Contracts.Persistence;
using BuildingBlocks.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Bms.Application.Common.Attachments;

public sealed record AttachmentResponse(Guid Id, string FileName, string ContentType, long Size, DateTimeOffset CreatedAt);

public sealed record GetAttachmentsQuery(string OwnerType, Guid OwnerId) : IQuery<IReadOnlyList<AttachmentResponse>>;

public sealed record DownloadAttachmentQuery(Guid Id) : IQuery<ExportFile>;

public sealed record UploadAttachmentCommand(string OwnerType, Guid OwnerId, string FileName, string ContentType, byte[] Content)
    : ICommand<Guid>;

public sealed record DeleteAttachmentCommand(Guid Id) : ICommand;

public sealed class AttachmentAccessDeniedException()
    : AccessDeniedException("Bạn không có quyền với tệp đính kèm này.");

/// <summary>
/// Quyền trên tệp đi theo bản ghi chủ: có quyền xem / sửa bản ghi và bản ghi trong phạm vi dữ liệu.
/// Thêm loại chứng từ mới = thêm nhánh ở đây.
/// </summary>
internal sealed class AttachmentOwnerGuard(
    IRepositoryBase<Employee, Guid> employees, DataScopeService scopes, ICurrentUser currentUser)
{
    public async Task EnsureAsync(string ownerType, Guid ownerId, bool write, CancellationToken ct)
    {
        switch (ownerType)
        {
            case "employee":
                var permission = write ? HrmPermissions.EmployeeUpdate : HrmPermissions.EmployeeView;
                var scope = await scopes.GetAsync(HrmPermissions.Module, ct);
                if (!currentUser.HasPermission(permission)
                    || !await employees.FindAll(e => e.Id == ownerId).InScope(scope, scopes.Today).AnyAsync(ct))
                    throw new AttachmentAccessDeniedException();
                return;
            default:
                throw new AttachmentRejectedException("Loại bản ghi đính kèm không hợp lệ.");
        }
    }
}

internal sealed class AttachmentHandlers(
    IRepositoryBase<Attachment, Guid> attachments,
    AttachmentOwnerGuard guard,
    IFileStorage storage,
    ITenantContext tenant,
    ICompanyContext company)
    : IQueryHandler<GetAttachmentsQuery, IReadOnlyList<AttachmentResponse>>, IQueryHandler<DownloadAttachmentQuery, ExportFile>,
      ICommandHandler<UploadAttachmentCommand, Guid>, ICommandHandler<DeleteAttachmentCommand>
{
    private const long MaxSize = 20 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".jpg", ".jpeg", ".png", ".txt", ".zip",
    };

    public async Task<Result<IReadOnlyList<AttachmentResponse>>> Handle(GetAttachmentsQuery r, CancellationToken ct)
    {
        await guard.EnsureAsync(r.OwnerType, r.OwnerId, write: false, ct);
        IReadOnlyList<AttachmentResponse> items = await attachments.FindAll(a => a.OwnerType == r.OwnerType && a.OwnerId == r.OwnerId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AttachmentResponse(a.Id, a.FileName, a.ContentType, a.Size, a.CreatedAt))
            .ToListAsync(ct);
        return Result.Success(items);
    }

    public async Task<Result<ExportFile>> Handle(DownloadAttachmentQuery r, CancellationToken ct)
    {
        var attachment = await attachments.FindAll(a => a.Id == r.Id).SingleOrDefaultAsync(ct)
                         ?? throw new AttachmentNotFoundException(r.Id);
        await guard.EnsureAsync(attachment.OwnerType, attachment.OwnerId, write: false, ct);
        return new ExportFile(await storage.ReadAsync(attachment.StorageKey, ct), attachment.FileName);
    }

    public async Task<Result<Guid>> Handle(UploadAttachmentCommand r, CancellationToken ct)
    {
        await guard.EnsureAsync(r.OwnerType, r.OwnerId, write: true, ct);
        var fileName = Path.GetFileName(r.FileName);
        if (r.Content.Length == 0)
            throw new AttachmentRejectedException("Tệp rỗng.");
        if (r.Content.Length > MaxSize)
            throw new AttachmentRejectedException("Tệp vượt quá 20 MB.");
        if (fileName.Length is 0 or > 255 || !AllowedExtensions.Contains(Path.GetExtension(fileName)))
            throw new AttachmentRejectedException("Loại tệp hoặc tên tệp không được phép.");

        var tenantId = tenant.TenantId ?? throw new AttachmentAccessDeniedException();
        var companyId = company.ActiveCompanyId ?? throw new AttachmentAccessDeniedException();
        var key = await storage.SaveAsync(tenantId, companyId, r.Content, ct);
        var attachment = Attachment.Create(r.OwnerType, r.OwnerId, fileName, r.ContentType, r.Content.Length, key);
        await attachments.AddAsync(attachment, ct);
        return attachment.Id;
    }

    public async Task<Result> Handle(DeleteAttachmentCommand r, CancellationToken ct)
    {
        var attachment = await attachments.FindByIdAsync(r.Id, ct) ?? throw new AttachmentNotFoundException(r.Id);
        await guard.EnsureAsync(attachment.OwnerType, attachment.OwnerId, write: true, ct);
        // Xóa mềm bản ghi, giữ tệp trên đĩa để phục vụ tra cứu nhật ký
        attachments.Remove(attachment);
        return Result.Success();
    }
}
