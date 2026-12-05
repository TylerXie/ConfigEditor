using System.Text.Json;

namespace TransformHarness.Tests.Framework;

public static class TestCaseLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    public static IReadOnlyList<TestCase> Discover()
    {
        var root = Environment.GetEnvironmentVariable("TRANSFORM_TESTCASES") ?? Path.Combine(AppContext.BaseDirectory, "TestCases");
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"Test-case root not found: {root}");
        return Directory.GetFiles(root, "test-config.json", SearchOption.AllDirectories)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path => new TestCase(Path.GetDirectoryName(path)!, JsonSerializer.Deserialize<TestCaseConfig>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException($"Invalid JSON: {path}")))
            .ToArray();
    }
}
