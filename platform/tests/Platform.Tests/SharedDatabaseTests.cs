using Platform.Database;
using Xunit;

namespace Platform.Tests;

public class SharedDatabaseTests
{
    private const string Host = "Server=tcp:sql.example.invalid,14433;Database=DuckSoup;Integrated Security=True;Encrypt=True;TrustServerCertificate=False";
    [Fact]
    public void SharedDatabaseUsesIndependentCredentialsAndSameIdentity_NotCorePasswordFallback()
    {
        string role="Server=tcp:sql.example.invalid,14433;Database=DuckSoup;User ID=cmp-test-only;Password=public-test-value;Encrypt=True";
        Assert.Equal(FilterDatabaseConnection.Validate(role),SharedProductDatabaseConnection.ForDuckSoupHost(role,Host));
        Assert.DoesNotContain("Integrated Security=True",SharedProductDatabaseConnection.ForDuckSoupHost(role,Host));
    }
    [Theory]
    [InlineData("Other","tcp:sql.example.invalid,14433")]
    [InlineData("DuckSoup","different.example.invalid")]
    [InlineData("SRO_VT_ACCOUNT","tcp:sql.example.invalid,14433")]
    [InlineData("SRO_VT_SHARD","tcp:sql.example.invalid,14433")]
    [InlineData("SRO_VT_LOG","tcp:sql.example.invalid,14433")]
    [InlineData(" master ","tcp:sql.example.invalid,14433")]
    public void WrongPhysicalDatabaseOrGameSystemDatabaseFailsBeforeAnyConnection(string db,string server)
    {
        Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.ForDuckSoupHost($"Server={server};Database={db};Integrated Security=True;Encrypt=True",Host));
    }
    [Theory] [InlineData(null)] [InlineData("")] [InlineData(" ")]
    public void MissingCoreRegistrationNeverBecomesStandaloneFallback(string? host)
        =>Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.ForDuckSoupHost(Host,host));
    [Theory] [InlineData("Encrypt=False")] [InlineData("Encrypt=True;TrustServerCertificate=True")]
    public void PlaintextOrUnverifiedLegacyHostIsNeverAcceptedAsSharedProductContract(string tls)
        =>Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.ForDuckSoupHost(Host,$"Server=tcp:sql.example.invalid,14433;Database=DuckSoup;Integrated Security=True;{tls}"));
    [Fact]
    public void HostIdentityComparisonIsCaseInsensitiveButNeverGuessesDnsAliases()
    {
        Assert.Equal(FilterDatabaseConnection.Validate(Host),SharedProductDatabaseConnection.ForStandalone(Host,"TCP:SQL.EXAMPLE.INVALID,14433","ducksoup"));
        Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.ForStandalone(Host,"127.0.0.1,14433","DuckSoup"));
    }
    [Theory] [InlineData(null,"DuckSoup")] [InlineData("tcp:sql.example.invalid,14433",null)]
    public void StandaloneCapAndToolNeedExplicitCanonicalHostIdentity(string? server,string? db)
        =>Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.ForStandalone(Host,server,db));
    [Fact]
    public void SecureCoreOverrideCannotChangeConfiguredProxyDatabase()
    {
        Assert.Equal(FilterDatabaseConnection.Validate(Host),SharedProductDatabaseConnection.CoreOverride(Host,"DuckSoup"));
        Assert.Throws<ArgumentException>(()=>SharedProductDatabaseConnection.CoreOverride(Host,"Other"));
    }
    [Fact]
    public void LegacyProbeOnlyReadsSchemaAndHistory_NeverLegacyHashesOrRoles()
    {
        string sql=DuckSoupDatabaseContract.LegacyProbeSql;
        foreach(string table in new[]{"Event","GlobalSetting","Machine","Service","User"}) Assert.Contains($"dbo.{table}",sql);
        Assert.Equal(4,DuckSoupDatabaseContract.LegacyMigrationIds.Count);
        foreach(string id in DuckSoupDatabaseContract.LegacyMigrationIds) Assert.Contains(id,sql);
        Assert.Contains("c.name=N'passwordHash'",sql);Assert.DoesNotContain("SELECT passwordHash",sql);
        foreach(string mutation in new[]{"INSERT ","UPDATE ","DELETE ","CREATE ","DROP ","ALTER "})Assert.DoesNotContain(mutation,sql);
    }
    [Fact]
    public void ProductReadinessNeedsRealHostMarkerAndAllFourProductMigrations()
    {
        Assert.Contains("HostDatabaseContract",DuckSoupDatabaseContract.ProductProbeSql);
        Assert.Contains("DuckSoupInstallationBinding",DuckSoupDatabaseContract.ProductProbeSql);
        Assert.Contains("DatabaseName=DB_NAME()",DuckSoupDatabaseContract.ProductProbeSql);
        Assert.Contains("MigrationId IN(1,2,3,4)",DuckSoupDatabaseContract.ProductProbeSql);
        Assert.Contains("@customer",DuckSoupDatabaseContract.InstallationProbeSql);
        Assert.Contains("@installation",DuckSoupDatabaseContract.InstallationProbeSql);
    }
    [Fact]
    public void SharedMigrationIsAdditiveAndTenantQualified_RollbackNeverDropsLegacyOrGameObjects()
    {
        string root=AppContext.BaseDirectory;while(!File.Exists(Path.Combine(root,"AGENT.md")))root=Directory.GetParent(root)!.FullName;
        var migration=MigrationCatalog.LoadFromDirectory(Path.Combine(root,"platform/migrations")).Single(m=>m.MigrationId==4);
        Assert.Contains("REFERENCES dbo.Machine(MachineId)",migration.ForwardSql);
        Assert.Contains("FOREIGN KEY(CustomerId,InstallationId)",migration.ForwardSql);
        Assert.Contains("FROM control.Installation",migration.ForwardSql);
        foreach(string mutation in new[]{"CREATE TABLE dbo.","UPDATE dbo.","INSERT dbo.","ALTER TABLE dbo.","DROP TABLE dbo.","CREATE TABLE SRO_VT_","UPDATE SRO_VT_"})
            Assert.DoesNotContain(mutation,migration.ForwardSql);
        Assert.NotNull(migration.RollbackSql);Assert.Contains("DROP TABLE platform.DuckSoupInstallationBinding",migration.RollbackSql);
        Assert.DoesNotContain("DROP TABLE dbo.",migration.RollbackSql!);Assert.DoesNotContain("DROP TABLE control.",migration.RollbackSql!);
    }
}
