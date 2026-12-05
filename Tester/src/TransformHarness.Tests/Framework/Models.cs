using System.Text.Json;

namespace TransformHarness.Tests.Framework;

public sealed class TestCaseConfig
{
    public string Name { get; set; } = "";
    public string InputFile { get; set; } = "";
    public string ExpectedOutputFile { get; set; } = "";
    public string OutputFile { get; set; } = "output.dat";
    public int TimeoutSeconds { get; set; } = 120;
    public string[] Arguments { get; set; } = [];
    public ExcelOptions? Excel { get; set; }
    public FixedWidthOptions? FixedWidth { get; set; }
    public string? SetupSqlFile { get; set; }
    public string? CleanupSqlFile { get; set; }
    public List<DatabaseExpectation> Database { get; set; } = [];
}

public sealed class ExcelOptions { public string? Worksheet { get; set; } public bool CompareFormulas { get; set; } }
public sealed class FixedWidthOptions { public int? RecordLength { get; set; } public List<FixedWidthField> Fields { get; set; } = []; }
public sealed class FixedWidthField { public string Name { get; set; } = ""; public int Start { get; set; } public int Length { get; set; } }
public sealed class DatabaseExpectation
{
    public string Name { get; set; } = "";
    public string Query { get; set; } = "";
    public List<Dictionary<string, JsonElement>> Rows { get; set; } = [];
}
public sealed record TestCase(string Directory, TestCaseConfig Config);
