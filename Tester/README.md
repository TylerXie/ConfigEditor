# .NET file transformation test harness

Data-driven xUnit integration harness for a console EXE. Each directory under `TestCases` with a `test-config.json` becomes one test; adding a case does not require a C# test class.

## Structure

```text
src/TransformHarness.Tests/
  Framework/                 discovery, process, comparison and SQL helpers
  TestCases/<case>/           input, expected output, config, optional SQL scripts
  TransformationTests.cs      one parameterized test for every discovered case
```

## Run

Install .NET 10 SDK (or retarget the project to your supported SDK), provide the path to your transformation EXE and a dedicated SQL Server test database, then run:

```powershell
$env:TRANSFORM_EXE = 'C:\path\to\YourTransformer.exe'
$env:TRANSFORM_SQL = 'Server=localhost;Database=TransformHarnessTest;Integrated Security=true;TrustServerCertificate=true'
dotnet test .\src\TransformHarness.Tests\TransformHarness.Tests.csproj
```

The included fixed-width case is a template: its command line and `dbo.Customer` schema are illustrative. Adapt it to your executable and tables before running. SQL scripts execute in the configured database. Use a dedicated database, unique test keys, and idempotent setup/cleanup scripts. For stronger isolation, provision a fresh database/container per test run and point `TRANSFORM_SQL` at it; tests should not share mutable rows when run in parallel.

Set `TRANSFORM_TESTCASES` to discover cases from another root. The EXE path and SQL connection are environment-specific and are not stored in case JSON.

## Case configuration

`Arguments` is an argument array, not a shell command string. Supported substitutions are `{input}`, `{output}`, and `{caseDir}`. The process runner uses `ArgumentList`, captures stdout/stderr, enforces the timeout, kills the process tree on timeout, and includes logs on failure.

```json
{
  "name": "Customer export",
  "inputFile": "input.xlsx",
  "expectedOutputFile": "expected.xlsx",
  "outputFile": "actual.xlsx",
  "timeoutSeconds": 90,
  "arguments": ["--source", "{input}", "--destination", "{output}"],
  "excel": { "worksheet": "Customers", "compareFormulas": false },
  "setupSqlFile": "setup.sql",
  "cleanupSqlFile": "cleanup.sql",
  "database": [
    { "name": "one result", "query": "SELECT Id, State FROM dbo.Customer WHERE Id = 7", "rows": [{ "Id": 7, "State": "Ready" }] }
  ]
}
```

For database assertions, each query's result row order must be deterministic (`ORDER BY`). Expected JSON numbers/strings/null are compared to SQL values converted to invariant strings. Keep expected query SQL and input data under source control; never put credentials in case folders.

## Comparisons

- `.xlsx`: worksheets and used-range dimensions are checked, then cell formatted values are compared (so numerically equivalent values with different display formats remain distinguishable). Set `compareFormulas` to compare formulas instead. Formatting styles themselves are not compared.
- Other output extensions: records are compared line by line. With `fixedWidth.fields`, only specified zero-based slices are compared; with no fields, complete lines are compared. `recordLength` optionally checks every line length. Change `Start` to one-based only if you also adjust the comparer.
- Database: the SQL query row count and listed columns are asserted. JSON may omit columns that do not matter.

## Adapting to your application

1. Set `TRANSFORM_EXE` to the published executable (or to `dotnet` and adjust the runner to add your DLL as the first argument).
2. Match `arguments` and output file naming to its CLI. Relative input paths resolve from the case folder in this template; substitutions currently produce absolute paths.
3. Add one folder per scenario with input, golden output, JSON config, and optional setup/cleanup SQL.
4. Replace sample SQL tables, keys, and expected queries with your schema. Keep test writes isolated and clean them up even after assertion failures.
5. For Excel inputs, the harness treats input as opaque and compares the generated output workbook. You can add another `ExcelOptions` field or a dedicated input preparer if the EXE requires copied/renamed input files.

### SQL concurrency

The sample xUnit theory may run cases in parallel. If cases use the same SQL rows/tables, disable parallel execution or make all setup, queries, and cleanup use unique case keys. A robust CI setup creates an isolated SQL Server database for the test job; Testcontainers for SQL Server can be added where Docker and an appropriate SQL Server image/license setup are available. This starter deliberately does not silently create or drop databases.
