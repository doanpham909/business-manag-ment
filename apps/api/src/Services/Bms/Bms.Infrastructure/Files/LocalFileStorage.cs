using BuildingBlocks.Contracts.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Bms.Infrastructure.Files;

/// <summary>
/// Lưu tệp trên đĩa (giai đoạn prototype). Thư mục: cấu hình "Storage:RootPath", mặc định {ContentRoot}/App_Data/files.
/// Khóa lưu do hệ thống sinh; kiểm tra lại đường dẫn để không đọc được tệp ngoài thư mục gốc.
/// </summary>
internal sealed class LocalFileStorage(IConfiguration configuration, IHostEnvironment environment) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(
        configuration["Storage:RootPath"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "files"));

    public async Task<string> SaveAsync(Guid tenantId, Guid companyId, byte[] content, CancellationToken cancellationToken)
    {
        var key = $"{tenantId:N}/{companyId:N}/{Guid.CreateVersion7():N}";
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, cancellationToken);
        return key;
    }

    public Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken) =>
        File.ReadAllBytesAsync(Resolve(storageKey), cancellationToken);

    public void Delete(string storageKey)
    {
        var path = Resolve(storageKey);
        if (File.Exists(path))
            File.Delete(path);
    }

    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key));
        if (!path.StartsWith(_root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage key.");
        return path;
    }
}
