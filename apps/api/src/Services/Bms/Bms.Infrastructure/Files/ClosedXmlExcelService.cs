using BuildingBlocks.Contracts.Abstractions;
using ClosedXML.Excel;

namespace Bms.Infrastructure.Files;

/// <summary>Đọc / ghi Excel bằng ClosedXML (license MIT).</summary>
internal sealed class ClosedXmlExcelService : IExcelService
{
    public IReadOnlyList<ExcelRow> Read(byte[] content)
    {
        using var stream = new MemoryStream(content);
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new FormatException("Tệp không phải Excel hợp lệ.", ex);
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.First();
            var range = sheet.RangeUsed();
            if (range is null)
                return [];

            var headers = range.FirstRow().Cells()
                .Select(c => (Column: c.Address.ColumnNumber, Name: c.GetString().Trim()))
                .Where(h => h.Name.Length > 0)
                .ToList();

            var rows = new List<ExcelRow>();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                var values = headers.ToDictionary(h => h.Name, h => CellText(sheet.Cell(row.RowNumber(), h.Column)));
                if (values.Values.Any(v => v.Length > 0))
                    rows.Add(new ExcelRow(row.RowNumber(), values));
            }

            return rows;
        }
    }

    public byte[] Write(string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(sheetName);
        for (var c = 0; c < headers.Count; c++)
            sheet.Cell(1, c + 1).Value = headers[c];
        sheet.Row(1).Style.Font.Bold = true;

        var rowNumber = 2;
        foreach (var row in rows)
        {
            for (var c = 0; c < row.Count; c++)
                sheet.Cell(rowNumber, c + 1).Value = row[c]?.ToString() ?? string.Empty;
            rowNumber++;
        }

        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string CellText(IXLCell cell) =>
        cell.DataType == XLDataType.DateTime
            ? cell.GetDateTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : cell.GetFormattedString().Trim();
}
