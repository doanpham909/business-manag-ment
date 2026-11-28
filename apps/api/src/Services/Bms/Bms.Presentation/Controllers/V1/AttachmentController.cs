using Bms.Application.Common.Attachments;
using Bms.Presentation.Abstractions;
using BuildingBlocks.Shared;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Bms.Presentation.Controllers.V1;

/// <summary>Tệp đính kèm (CMN-05). Quyền kiểm tra theo bản ghi chủ trong handler, không theo một mã quyền chung.</summary>
[Route($"{AppConstants.ApiV1Prefix}/attachments")]
public sealed class AttachmentController(ISender sender) : FileControllerBase(sender)
{
    private const long MaxBytes = 21 * 1024 * 1024;

    [HttpGet]
    public Task<IActionResult> List([FromQuery] string ownerType, [FromQuery] Guid ownerId, CancellationToken ct) =>
        SendAsync(new GetAttachmentsQuery(ownerType, ownerId), ct);

    [HttpPost, RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> Upload(IFormFile file, [FromQuery] string ownerType, [FromQuery] Guid ownerId, CancellationToken ct) =>
        await SendAsync(new UploadAttachmentCommand(ownerType, ownerId, file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType, await ReadAsync(file, ct)), ct);

    [HttpGet("{id:guid}/download")]
    public Task<IActionResult> Download(Guid id, CancellationToken ct) =>
        SendFileAsync(new DownloadAttachmentQuery(id), "application/octet-stream", ct);

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => SendAsync(new DeleteAttachmentCommand(id), ct);
}
