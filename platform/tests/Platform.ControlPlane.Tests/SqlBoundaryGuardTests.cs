using Platform.Database;
using Xunit;

namespace Platform.ControlPlane.Tests;

public class SqlBoundaryGuardTests
{
    [Theory]
    [InlineData("Server=localhost;Database=KitoFilter_Staging;Integrated Security=true;Encrypt=false;TrustServerCertificate=false")]
    [InlineData("Server=localhost;Database=KitoFilter_Staging;Integrated Security=true;Encrypt=Optional;TrustServerCertificate=false")]
    [InlineData("Server=localhost;Database=KitoFilter_Staging;Integrated Security=true;Encrypt=true;TrustServerCertificate=true")]
    [InlineData("Server=localhost;Database=KitoFilter_Staging;Integrated Security=true;Encrypt=true;AttachDBFilename=customer.mdf")]
    [InlineData("Server=localhost;Database=SRO_VT_ACCOUNT;Integrated Security=true;Encrypt=true")]
    [InlineData("Server=localhost;Database=tempdb;Integrated Security=true;Encrypt=true")]
    public void AllProductSqlEntryPointsRejectUnsafeDatabaseOrTlsBeforeAnyConnection(string connection)
    {
        Assert.Throws<ArgumentException>(()=>FilterDatabaseConnection.Validate(connection));
        Assert.Throws<ArgumentException>(()=>new SqlControlStore(connection));
        Assert.Throws<ArgumentException>(()=>new FilterDbPersistence(connection));
        Assert.Throws<ArgumentException>(()=>new SqlServerMigrationExecutor(connection));
    }
    [Theory] [InlineData("Mandatory")] [InlineData("Strict")]
    public void VerifiedEncryptedProductConnectionCanBeConfigured_WithoutPretendingConnected(string encrypt)
    {
        string connection=$"Server=localhost;Database=KitoFilter_Staging;Integrated Security=true;Encrypt={encrypt};TrustServerCertificate=false";
        Assert.Contains("KitoFilter_Staging",FilterDatabaseConnection.Validate(connection));
        _=new SqlControlStore(connection);_=new FilterDbPersistence(connection);_=new SqlServerMigrationExecutor(connection);
    }
}
