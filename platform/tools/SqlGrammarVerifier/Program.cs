// Offline grammar only. No SqlConnection, native/SQL/game acceptance, secret or customer data access.
using System.Reflection;
using System.Text.Json;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using Platform.Database;

string root = Path.GetFullPath(args.ElementAtOrDefault(0) ?? "../../../..");
var parser = new TSql160Parser(true);
var inputs = new List<(string Label, string Sql)>();
foreach (string directory in new[] { "platform/migrations", "platform/installation", "Documentation/Testing/runbooks/sql" })
    foreach (string file in Directory.GetFiles(Path.Combine(root, directory), "*.sql").Order())
        inputs.Add((Path.GetRelativePath(root, file), File.ReadAllText(file)));
// Parse actual compiled expressions/SQL, not copies extracted by a brittle source regex.
foreach (Type type in new[] { typeof(DuckSoupDatabaseContract), typeof(SqlControlStore), typeof(FilterDbPersistence), typeof(SqlServerMigrationExecutor) })
    foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
        if (field.FieldType == typeof(string) && field.Name.EndsWith("Sql", StringComparison.Ordinal) && (field.IsLiteral || field.IsInitOnly))
            inputs.Add(($"{type.Name}.{field.Name}", (string)field.GetValue(null)!));
if (args.ElementAtOrDefault(1) is string generated) inputs.Add(("checked-out EF source generated (NOT EXECUTED)", File.ReadAllText(generated)));
var results = new List<object>();
int failures = 0;
foreach (var input in inputs)
{
    // SQLCMD identifiers are reviewed operator fixture tokens, not arbitrary client SQL.
    string sql = System.Text.RegularExpressions.Regex.Replace(input.Sql, @"^\s*:\w+[^\r\n]*$", "", System.Text.RegularExpressions.RegexOptions.Multiline);
    using var reader = new StringReader(sql);
    parser.Parse(reader, out IList<ParseError> errors);
    failures += errors.Count;
    results.Add(new { input = input.Label, errors = errors.Select(e => new { e.Number, e.Line, e.Column, e.Message }).ToArray() });
}
var powershell = new List<object>();
int psFailures = 0;
string handoff = File.ReadAllText(Path.Combine(root, "Documentation/Database/SHARED_DATABASE_STAGING.md"));
foreach (System.Text.RegularExpressions.Match fence in System.Text.RegularExpressions.Regex.Matches(handoff, @"```(?:powershell|ps1)\r?\n([\s\S]*?)```"))
{
    System.Management.Automation.Language.Parser.ParseInput(fence.Groups[1].Value, out _, out System.Management.Automation.Language.ParseError[] errors);
    psFailures += errors.Length;
    powershell.Add(new { errors = errors.Select(e => new { e.ErrorId, e.Message, line = e.Extent.StartLineNumber }).ToArray() });
}
Console.WriteLine(JsonSerializer.Serialize(new { powershell_fences = powershell.Count, powershell_errors = psFailures, powershell, scope = "GRAMMAR_ONLY_NOT_SQL_ENGINE_OR_PERMISSIONS", parser = "ScriptDom 180.154.0 / TSql160", inputs = inputs.Count, files = inputs.Count(i => i.Label.EndsWith(".sql")), compiled_sql = inputs.Count(i => i.Label.Contains('.' ) && !i.Label.EndsWith(".sql")), errors = failures + psFailures, sql_errors = failures, results }, new JsonSerializerOptions { WriteIndented = true }));
return failures + psFailures == 0 ? 0 : 1;
