using System.Text.Json;
using Platform.Contracts;
using Platform.ControlPlane;
using Platform.Database;

// Offline operator tooling. No public registration/bootstrap endpoint; no password/connection in argv or logs.
try
{
    if (args.ElementAtOrDefault(0) == "export-ducksoup")
    {
        string output = args.ElementAtOrDefault(1) ?? throw new ArgumentException("Explicit new output .sql path required.");
        global::Database.DuckContext.ConnectionStrings[typeof(API.Database.Context.DuckSoup)] = "Server=unused.invalid;Database=DuckSoup_SourceOnly;Integrated Security=True;Encrypt=True;TrustServerCertificate=False";
        using var context = new API.Database.Context.DuckSoup();
        // Generates SQL from checked-out EF migrations; DOES NOT connect or execute.
        var migrator = Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(context);
        string sql = migrator.GenerateScript(options: Microsoft.EntityFrameworkCore.Migrations.MigrationsSqlGenerationOptions.Idempotent);
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(file, new System.Text.UTF8Encoding(false));
        writer.Write("-- SOURCE GENERATED / NOT EXECUTED. For a NEW isolated DuckSoup ProxyDb only.\n-- WARNING: original 202308 migration drops Blacklist/Whitelist; never apply blindly to an existing DB.\n");
        writer.Write(sql); Console.WriteLine("DuckSoup EF SQL exported; no database connection or migration execution.");
        return;
    }
    string connection = Environment.GetEnvironmentVariable("KITOFILTER_TOOL_FILTER_DB")
        ?? throw new InvalidOperationException("Set KITOFILTER_TOOL_FILTER_DB via a secret manager.");
    connection = SharedProductDatabaseConnection.ForStandalone(connection,
        Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_SERVER"), Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_DATABASE"));
    var executor = new SqlServerMigrationExecutor(connection);
    string command = args.ElementAtOrDefault(0) ?? "plan";
    string directory = args.ElementAtOrDefault(1) ?? Path.Combine(Environment.CurrentDirectory, "migrations");
    if (command == "provision-operator")
    {
        string login = Environment.GetEnvironmentVariable("KITOFILTER_OPERATOR_LOGIN") ?? throw new ArgumentException("Operator login required.");
        _ = ControlSecrets.NormalizeLogin(login);
        string password = Environment.GetEnvironmentVariable("KITOFILTER_OPERATOR_PASSWORD") ?? throw new ArgumentException("Operator password required.");
        var (salt, hash) = ControlSecrets.HashPassword(password);
        Environment.SetEnvironmentVariable("KITOFILTER_OPERATOR_PASSWORD", null);
        string roleText = Environment.GetEnvironmentVariable("KITOFILTER_OPERATOR_ROLE") ?? throw new ArgumentException("Role required.");
        if (!Enum.TryParse<PanelRole>(roleText, false, out var role) || !Enum.IsDefined(role)) throw new ArgumentException("Invalid role.");
        int? customer = int.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_CUSTOMER_ID"), out int c) ? c : null;
        Guid? installation = Guid.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_INSTALLATION_ID"), out Guid id) ? id : null;
        bool customerRole = role is PanelRole.CustomerAdmin or PanelRole.CustomerOperator or PanelRole.CustomerViewer;
        if (customerRole && customer is not > 0 || !customerRole && (customer is not null || installation is not null)) throw new ArgumentException("Role/scope mismatch.");
        var credential = new OperatorCredential(Guid.NewGuid(), login, true, 1, salt, hash, ControlSecrets.PasswordIterations);
        await new SqlControlStore(connection).ProvisionOperatorAsync(credential, [new OperatorGrant(role, customer, installation)], default);
        Console.WriteLine("Operator provisioned: " + credential.PrincipalId); // never prints password/hash/token
        return;
    }
    var catalog = MigrationCatalog.LoadFromDirectory(directory);
    var runner = new MigrationRunner(executor);
    switch (command)
    {
        case "plan": Console.WriteLine(JsonSerializer.Serialize(await runner.PlanAsync(catalog), new JsonSerializerOptions { WriteIndented = true })); break;
        case "apply": Console.WriteLine("Applied migrations: " + await runner.ApplyAsync(catalog)); break;
        case "rollback":
            if (args.Length < 4 || !int.TryParse(args[2], out int target) || args[3] != "--confirm-product-data-rollback")
                throw new ArgumentException("Rollback requires target and explicit --confirm-product-data-rollback; back up the product DB first.");
            Console.WriteLine("Rolled back migrations: " + await runner.RollbackToAsync(catalog, target)); break;
        default: throw new ArgumentException("Commands: plan, apply, rollback, provision-operator, export-ducksoup.");
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine("Operation failed (" + ex.GetType().Name + "). Check configuration/staging DB; secrets and SQL details are not printed.");
    Environment.ExitCode = 1;
}
