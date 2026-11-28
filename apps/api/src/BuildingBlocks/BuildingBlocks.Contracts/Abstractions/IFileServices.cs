namespace BuildingBlocks.Contracts.Abstractions;

/// <summary>Một dòng dữ liệu đọc từ Excel: số dòng trong tệp và giá trị theo tiêu đề cột.</summary>
public sealed record ExcelRow(int RowNumber, IReadOnlyDictionary<string, string> Values)
{
    public string Get(string header) => Values.TryGetValue(header, out var value) ? value.Trim() : string.Empty;

    public string? GetOrNull(string header) => Get(header) is { Length: > 0 } value ? value : null;
}

/// <summary>Đọc / ghi tệp Excel (CMN-06, CMN-07).</summary>
public interface IExcelService
{
    /// <summary>Đọc sheet đầu tiên: dòng 1 là tiêu đề, bỏ qua dòng trống. Tệp không đọc được → FormatException.</summary>
    IReadOnlyList<ExcelRow> Read(byte[] content);

    byte[] Write(string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows);
}

/// <summary>Lưu tệp đính kèm (CMN-05). Khóa lưu do hệ thống sinh, không dùng tên tệp người dùng.</summary>
public interface IFileStorage
{
    Task<string> SaveAsync(Guid tenantId, Guid companyId, byte[] content, CancellationToken cancellationToken);

    Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken);

    void Delete(string storageKey);
}
