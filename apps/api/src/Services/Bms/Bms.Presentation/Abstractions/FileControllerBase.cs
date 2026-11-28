using Bms.Application.Common.Excel;
using BuildingBlocks.Shared.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Bms.Presentation.Abstractions;

/// <summary>Controller có nhập / xuất tệp: đọc tệp tải lên thành byte[] và trả tệp tải xuống.</summary>
public abstract class FileControllerBase(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Giới hạn tệp nhập Excel.</summary>
    protected const long ImportMaxBytes = 5 * 1024 * 1024;

    protected const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    protected static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken ct)
    {
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);
        return stream.ToArray();
    }

    /// <summary>Thành công → tệp tải xuống; thất bại → envelope lỗi như các endpoint khác.</summary>
    protected async Task<IActionResult> SendFileAsync(IRequest<Result<ExportFile>> request, string contentType, CancellationToken ct)
    {
        var result = await Sender.Send(request, ct);
        if (result.IsFailure)
            return HandleFailure(result);

        var file = result.GetValueOrThrow();
        return File(file.Content, contentType, file.FileName);
    }
}
