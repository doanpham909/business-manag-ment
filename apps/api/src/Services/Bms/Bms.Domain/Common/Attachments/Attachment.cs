using BuildingBlocks.Contracts.Domain.DDD;
using BuildingBlocks.Contracts.Domain.Entities;
using BuildingBlocks.Contracts.Domain.Exceptions;

namespace Bms.Domain.Common.Attachments;

/// <summary>Tệp đính kèm của một bản ghi nghiệp vụ (CMN-05). OwnerType: "employee", sau này thêm chứng từ.</summary>
public sealed class Attachment : EventEntityAuditBase<Guid>, IAggregateRoot, ICompanyEntity
{
    public Guid TenantId { get; private set; }
    public Guid CompanyId { get; private set; }
    public string OwnerType { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long Size { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;

    private Attachment() { }

    public static Attachment Create(string ownerType, Guid ownerId, string fileName, string contentType, long size, string storageKey) => new()
    {
        Id = Guid.CreateVersion7(),
        OwnerType = ownerType,
        OwnerId = ownerId,
        FileName = fileName,
        ContentType = contentType,
        Size = size,
        StorageKey = storageKey,
    };
}

public sealed class AttachmentNotFoundException(Guid id) : NotFoundException($"Không tìm thấy tệp đính kèm (Id = {id}).");

public sealed class AttachmentRejectedException(string message) : BadRequestException(message);
