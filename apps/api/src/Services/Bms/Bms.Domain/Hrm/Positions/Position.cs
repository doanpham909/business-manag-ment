using Bms.Domain.Common.Rules;
using BuildingBlocks.Contracts.Domain.DDD;
using BuildingBlocks.Contracts.Domain.Entities;
using BuildingBlocks.Contracts.Domain.Exceptions;
using BuildingBlocks.Contracts.Persistence;

namespace Bms.Domain.Hrm.Positions;

/// <summary>Vị trí / chức danh dùng chung cả tập đoàn (HRM-03, cấp tenant — DEC-008). Đã gán thì chỉ ngừng sử dụng.</summary>
public sealed class Position : EventEntityAuditBase<Guid>, IAggregateRoot, ITenantEntity, IVersioned
{
    public uint Version { get; private set; }
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    private Position() { }

    public static Position Create(string code, string name, string? description, Guid tenantId = default)
    {
        CheckRule(new TextMustNotBeEmptyRule(code, nameof(Code), "Mã vị trí"));
        var position = new Position { Id = Guid.CreateVersion7(), TenantId = tenantId, Code = code.Trim(), IsActive = true };
        position.Update(name, description);
        return position;
    }

    public void Update(string name, string? description)
    {
        CheckRule(new TextMustNotBeEmptyRule(name, nameof(Name), "Tên vị trí"));
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}

public sealed class PositionNotFoundException(Guid id) : NotFoundException($"Không tìm thấy vị trí (Id = {id}).");

public sealed class PositionCodeAlreadyExistsException(string code)
    : ConflictException($"Mã vị trí \"{code}\" đã tồn tại.");

public sealed class PositionInUseException()
    : ConflictException("Vị trí đã được gán cho nhân viên, chỉ ngừng sử dụng được.");
