using System.Globalization;
using BuildingBlocks.Contracts.Abstractions;
using BuildingBlocks.Contracts.Domain.Exceptions;

namespace Bms.Application.Common.Excel;

/// <summary>Một lỗi nhập Excel: số dòng trong tệp, cột và lý do.</summary>
public sealed record ImportError(int Row, string Column, string Message);

/// <summary>
/// Kết quả nhập (DEC-021). Commit = false: chỉ kiểm tra toàn bộ tệp. Có dòng lỗi thì người dùng chọn
/// ghi các dòng hợp lệ (gửi lại với Commit = true) hoặc huỷ.
/// </summary>
public sealed record ImportResult(int TotalRows, int ValidRows, int WrittenRows, IReadOnlyList<ImportError> Errors);

/// <summary>Tệp trả về cho người dùng tải.</summary>
public sealed record ExportFile(byte[] Content, string FileName);

public sealed class ImportFileInvalidException(string message) : BadRequestException(message);

/// <summary>Gom lỗi khi đọc từng dòng; đọc giá trị kèm kiểm tra định dạng.</summary>
public sealed class ImportRowReader(ExcelRow row, List<ImportError> errors)
{
    private bool _hasError;

    public int Row => row.RowNumber;

    public bool IsValid => !_hasError;

    public void Error(string column, string message)
    {
        _hasError = true;
        errors.Add(new ImportError(row.RowNumber, column, message));
    }

    public string? Optional(string column) => row.GetOrNull(column);

    public string Required(string column)
    {
        var value = row.Get(column);
        if (value.Length == 0)
            Error(column, "Không được để trống.");
        return value;
    }

    public DateOnly? Date(string column, bool required = false)
    {
        var value = row.Get(column);
        if (value.Length == 0)
        {
            if (required)
                Error(column, "Không được để trống.");
            return null;
        }

        string[] formats = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"];
        if (DateOnly.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;

        Error(column, "Ngày không đúng định dạng (dd/MM/yyyy).");
        return null;
    }
}

public static class ImportHelper
{
    public static IReadOnlyList<ExcelRow> ReadRows(IExcelService excel, byte[] content)
    {
        try
        {
            return excel.Read(content);
        }
        catch (FormatException ex)
        {
            throw new ImportFileInvalidException(ex.Message);
        }
    }
}
