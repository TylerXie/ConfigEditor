using System.Text.Json;
using TransformHarness.Tests.Framework;
using Xunit;

namespace TransformHarness.Tests;

public sealed class TransformationTests
{
    public static IEnumerable<object[]> Cases() => TestCaseLoader.Discover().Select(c => new object[] { c });

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Transformation_matches_expected(TestCase testCase)
    {
        var config = testCase.Config; var dir = testCase.Directory;
        var exe = Environment.GetEnvironmentVariable("TRANSFORM_EXE") ?? throw new InvalidOperationException("Set TRANSFORM_EXE to the transformation executable path.");
        var connection = Environment.GetEnvironmentVariable("TRANSFORM_SQL") ?? throw new InvalidOperationException("Set TRANSFORM_SQL to a dedicated test database connection string.");
        var work = Path.Combine(Path.GetTempPath(), "transform-tests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(work);
        try
        {
            var inputPath = Path.Combine(dir, config.InputFile); var outputPath = Path.Combine(work, config.OutputFile);
            await DatabaseAssertions.ExecuteScriptAsync(config.SetupSqlFile, dir, connection);
            var args = config.Arguments.Select(x => x.Replace("{input}", inputPath).Replace("{output}", outputPath).Replace("{caseDir}", dir));
            var result = await ProcessRunner.RunAsync(exe, args, work, config.TimeoutSeconds);
            Assert.True(result.ExitCode == 0, $"{config.Name} exited {result.ExitCode}\nstdout:\n{result.StandardOutput}\nstderr:\n{result.StandardError}");
            Assert.True(File.Exists(outputPath), $"Output file not found: {outputPath}\nstdout:\n{result.StandardOutput}\nstderr:\n{result.StandardError}");
            var expected = Path.Combine(dir, config.ExpectedOutputFile);
            var ext = Path.GetExtension(expected).ToLowerInvariant();
            if (ext == ".xlsx") FileComparers.Excel(expected, outputPath, config.Excel);
            else FileComparers.FixedWidth(expected, outputPath, config.FixedWidth);
            await DatabaseAssertions.AssertAsync(config.Database, connection);
        }
        finally
        {
            try { await DatabaseAssertions.ExecuteScriptAsync(config.CleanupSqlFile, dir, connection); }
            finally { Directory.Delete(work, recursive: true); }
        }
    }
}
