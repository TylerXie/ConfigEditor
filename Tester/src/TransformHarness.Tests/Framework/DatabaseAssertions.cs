using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace TransformHarness.Tests.Framework;

public static class DatabaseAssertions
{
    public static async Task ExecuteScriptAsync(string? file, string directory, string connectionString)
    {
        if (file is null) return;
        var path = Path.Combine(directory, file);
        await using var connection = new SqlConnection(connectionString); await connection.OpenAsync();
        await using var command = connection.CreateCommand(); command.CommandText = await File.ReadAllTextAsync(path); command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync();
    }

    public static async Task AssertAsync(IEnumerable<DatabaseExpectation> expectations, string connectionString)
    {
        foreach (var expected in expectations)
        {
            await using var connection = new SqlConnection(connectionString); await connection.OpenAsync();
            await using var command = connection.CreateCommand(); command.CommandText = expected.Query; command.CommandTimeout = 60;
            await using var reader = await command.ExecuteReaderAsync();
            var actual = new List<Dictionary<string, string?>>();
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
                actual.Add(row);
            }
            Assert.Equal(expected.Rows.Count, actual.Count);
            for (var r = 0; r < expected.Rows.Count; r++) foreach (var (column, value) in expected.Rows[r])
            {
                Assert.True(actual[r].TryGetValue(column, out var valueActual), $"{expected.Name}: column '{column}' not returned");
                var valueExpected = value.ValueKind == JsonValueKind.Null ? null : value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
                Assert.Equal(valueExpected, valueActual);
            }
        }
    }
}
