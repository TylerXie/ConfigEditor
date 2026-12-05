using ClosedXML.Excel;
using Xunit;

namespace TransformHarness.Tests.Framework;

public static class FileComparers
{
    public static void Excel(string expected, string actual, ExcelOptions? options)
    {
        using var e = new XLWorkbook(expected); using var a = new XLWorkbook(actual);
        var eSheets = Select(e, options?.Worksheet); var aSheets = Select(a, options?.Worksheet);
        Assert.Equal(eSheets.Select(x => x.Name), aSheets.Select(x => x.Name));
        foreach (var es in eSheets)
        {
            var actualSheet = a.Worksheet(es.Name);
            var er = es.RangeUsed(); var ar = actualSheet.RangeUsed();
            Assert.Equal(er?.RowCount() ?? 0, ar?.RowCount() ?? 0);
            Assert.Equal(er?.ColumnCount() ?? 0, ar?.ColumnCount() ?? 0);
            if (er is null) continue;
            for (var r = 1; r <= er.RowCount(); r++) for (var c = 1; c <= er.ColumnCount(); c++)
            {
                var ec = er.Cell(r, c); var ac = ar!.Cell(r, c);
                var ev = options?.CompareFormulas == true ? ec.FormulaA1 : ec.GetFormattedString();
                var av = options?.CompareFormulas == true ? ac.FormulaA1 : ac.GetFormattedString();
                Assert.True(StringComparer.Ordinal.Equals(ev, av), $"Sheet '{es.Name}', cell {ec.Address}: expected '{ev}', actual '{av}'");
            }
        }
    }
    private static IEnumerable<IXLWorksheet> Select(XLWorkbook workbook, string? name) => name is null ? workbook.Worksheets : [workbook.Worksheet(name)];

    public static void FixedWidth(string expected, string actual, FixedWidthOptions? options)
    {
        var e = File.ReadAllLines(expected); var a = File.ReadAllLines(actual);
        Assert.Equal(e.Length, a.Length);
        if (options?.RecordLength is int len)
        {
            foreach (var (line, i) in e.Select((line, i) => (line, i))) Assert.True(line.Length == len, $"Expected record {i + 1} length {len}, got {line.Length}");
            foreach (var (line, i) in a.Select((line, i) => (line, i))) Assert.True(line.Length == len, $"Actual record {i + 1} length {len}, got {line.Length}");
        }
        for (var i = 0; i < e.Length; i++)
        {
            if (options?.Fields.Count > 0)
            {
                foreach (var f in options.Fields)
                {
                    Assert.True(f.Start >= 0 && f.Length > 0 && f.Start + f.Length <= e[i].Length && f.Start + f.Length <= a[i].Length, $"Field '{f.Name}' out of range on record {i + 1}");
                    Assert.True(e[i].Substring(f.Start, f.Length) == a[i].Substring(f.Start, f.Length), $"Record {i + 1}, field '{f.Name}' differs: expected '{e[i].Substring(f.Start, f.Length)}', actual '{a[i].Substring(f.Start, f.Length)}'");
                }
            }
            else Assert.True(e[i] == a[i], $"Record {i + 1} differs. Expected '{e[i]}', actual '{a[i]}'");
        }
    }
}
