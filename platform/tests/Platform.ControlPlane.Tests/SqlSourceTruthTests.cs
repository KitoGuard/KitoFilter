using Platform.Database;
using Xunit;

namespace Platform.ControlPlane.Tests;

public class SqlSourceTruthTests
{
    [Fact]
    public void ControlReadinessRequiresRealTablesColumnsAndCommonLeastPrivilege_NotJustThreeJournalIds()
    {
        string sql=SqlControlStore.ReadinessSql;
        foreach(string table in new[]{"Installation","Operator","OperatorGrant","Session","LicenseBinding","LicenseEntitlement","Operation","Audit"})
            Assert.Contains($"OBJECT_ID(N'control.{table}',N'U')",sql);
        Assert.Contains("COUNT(*) FROM platform.__SchemaMigration)=3",sql);Assert.Contains("ElevatedUntilUtc",sql);Assert.Contains("HAS_PERMS_BY_NAME",sql);
        Assert.DoesNotContain("CREATE ",sql);Assert.DoesNotContain("UPDATE ",sql);Assert.DoesNotContain("DELETE ",sql);
    }
    [Fact]
    public void PersistenceSuccessRequiresExactSavedRevisionValue_NotOnlyCommitOrZeroRowUpdate()
    {
        string sql=FilterDbPersistence.SettingValueConfirmSql;
        Assert.Contains("v.SavedRevision=@SavedRevision",sql);Assert.Contains("Latin1_General_100_BIN2",sql);Assert.Contains("DATALENGTH",sql);
        Assert.Contains("@ScopeType",sql);Assert.Contains("@ScopeId",sql);Assert.Contains("@FeatureId",sql);Assert.Contains("@SettingKey",sql);
        Assert.Contains("SavedValue IS NULL AND @SavedValue IS NULL",FilterDbPersistence.SettingValueUpdateSql);
    }
}
