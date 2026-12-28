-- RC-1 CURRENT helper: NEW isolated shared DuckSoup ProxyDb only; never an existing DB.
-- sqlcmd -N -b -S <authorized trusted TLS staging endpoint> -E -d master
--   -v ProxyDb="DuckSoup_RC1_Staging" -i 009_create_shared_proxydb_fresh_only.sql
-- Does NOT create/merge/alter original SRO_VT_* DBs or install legacy/product schema.
USE [master];
SET NOCOUNT ON;
DECLARE @ProxyDb sysname=N'$(ProxyDb)';
IF CAST(SERVERPROPERTY('ProductMajorVersion') AS int)<>16 OR CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) NOT LIKE N'%Developer%'
    THROW 51420,'Only explicitly authorized isolated SQL2022 Developer staging.',1;
IF @ProxyDb NOT LIKE N'DuckSoup[_]RC1[_]%' OR @ProxyDb LIKE N'%[^A-Za-z0-9_]%' OR LEN(@ProxyDb)>100
    THROW 51421,'Only allowlisted NEW DuckSoup_RC1_ staging identifiers.',1;
IF DB_ID(@ProxyDb) IS NOT NULL THROW 51422,'Existing DB: REFUSE overwrite/reuse; choose a new isolated name.',1;
DECLARE @Create nvarchar(max)=N'CREATE DATABASE '+QUOTENAME(@ProxyDb)+N';';
EXEC sys.sp_executesql @Create;
SELECT @ProxyDb AS NewSharedProxyDb, N'EMPTY_ONLY_NO_SCHEMA_ACCEPTANCE' AS Status;
GO
