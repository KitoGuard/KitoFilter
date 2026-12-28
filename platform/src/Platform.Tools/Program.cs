using System.Text.Json;
using Platform.Contracts;
using Platform.ControlPlane;
using Platform.Database;

// Offline operator tooling. No public registration/bootstrap endpoint; no password/connection in argv or logs.
try
{
    string connection = Environment.GetEnvironmentVariable("KITOFILTER_TOOL_FILTER_DB")
        ?? throw new InvalidOperationException("Set KITOFILTER_TOOL_FILTER_DB via a secret manager.");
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
        default: throw new ArgumentException("Commands: plan, apply, rollback, provision-operator.");
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine("Operation failed (" + ex.GetType().Name + "). Check configuration/staging DB; secrets and SQL details are not printed.");
    Environment.ExitCode = 1;
}
