using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using PsParser = System.Management.Automation.Language.Parser;

if (args.Length != 1) throw new ArgumentException("Expected repository root.");
string root = Path.GetFullPath(args[0]);
string report = File.ReadAllText(Path.Combine(root, "Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md"));
var checks = new List<object>();
int errors = 0, powershell = 0, sqlFiles = 0, sqlBlocks = 0, embeddedSql = 0;
foreach (Match block in Regex.Matches(report, @"```(?<language>powershell|sql)\r?\n(?<code>.*?)\r?\n```", RegexOptions.Singleline))
{
    string language = block.Groups["language"].Value, code = block.Groups["code"].Value;
    if (language == "powershell")
    {
        var ast = PsParser.ParseInput(code, out _, out var parseErrors);
        errors += parseErrors.Length; powershell++;
        checks.Add(new { language, block = powershell, errors = parseErrors.Select(e => new { e.ErrorId, e.Message, line = e.Extent.StartLineNumber, column = e.Extent.StartColumnNumber }) });
        foreach (var node in ast.FindAll(n => n is System.Management.Automation.Language.StringConstantExpressionAst or System.Management.Automation.Language.ExpandableStringExpressionAst, true))
        {
            string value = node switch
            {
                System.Management.Automation.Language.StringConstantExpressionAst text => text.Value,
                System.Management.Automation.Language.ExpandableStringExpressionAst text => text.Value,
                _ => ""
            };
            if (!Regex.IsMatch(value, @"^\s*(SET\s+NOCOUNT|IF\s+(COALESCE|\(SELECT|OBJECT_ID)|SELECT\s+@@VERSION|BACKUP\s+DATABASE|RESTORE\s+FILELISTONLY|CREATE\s+TABLE\s+filter\.)", RegexOptions.IgnoreCase)) continue;
            var sqlParser = new TSql160Parser(true);
            _ = sqlParser.Parse(new StringReader(value), out var sqlErrors);
            errors += sqlErrors.Count; embeddedSql++;
            checks.Add(new { language = "sql160-embedded-literal-no-evaluation", block = powershell, snippet = embeddedSql, errors = sqlErrors.Select(e => new { e.Number, e.Message, line = e.Line, column = e.Column }) });
        }
    }
    else
    {
        var parser = new TSql160Parser(true);
        _ = parser.Parse(new StringReader(code), out var parseErrors);
        errors += parseErrors.Count; sqlBlocks++;
        checks.Add(new { language, block = sqlBlocks, errors = parseErrors.Select(e => new { e.Number, e.Message, line = e.Line, column = e.Column }) });
    }
}
foreach (string file in Directory.GetFiles(Path.Combine(root, "Documentation/Testing/runbooks/sql"), "*.sql").Order())
{
    string code = File.ReadAllText(file).Replace("$(Phase)", "full", StringComparison.Ordinal);
    var parser = new TSql160Parser(true);
    _ = parser.Parse(new StringReader(code), out var parseErrors);
    errors += parseErrors.Count; sqlFiles++;
    checks.Add(new { language = "sql160", file = Path.GetRelativePath(root,file), errors = parseErrors.Select(e => new { e.Number, e.Message, line = e.Line, column = e.Column }) });
}
Console.WriteLine(JsonSerializer.Serialize(new { purpose = "OFFLINE GRAMMAR PARSING ONLY. No PowerShell script execution, SQL connection, DDL/DML or Windows native build.", powershell_package = "7.6.11", scriptdom_package = "180.154.0", tsql_dialect = "SQL Server 2022 / 160", powershell_blocks = powershell, sql_blocks = sqlBlocks, sql_files = sqlFiles, embedded_sql_literals = embeddedSql, parse_errors = errors, checks }, new JsonSerializerOptions { WriteIndented = true }));
return errors == 0 && powershell >= 8 && sqlFiles == 8 ? 0 : 1;
