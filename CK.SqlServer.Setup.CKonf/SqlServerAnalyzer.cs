using CK.Core;

namespace CK.Setup.SqlServer;

/// <summary>
/// Draws the "SqlServer" real object: its databases, by their logical name. The connection strings are secrets: they are never
/// read.
/// </summary>
public sealed class SqlServerAnalyzer : ICKonfSectionAnalyzer
{
    /// <inheritdoc />
    public void Analyze( IActivityMonitor monitor, CKonfSection section, CKonfReport report )
    {
        var d = report.Draw( CKonfShape.Database, "SQL Server" );
        d.AddItem( SqlSetupAspectConfiguration.DefaultDatabaseName, "The default database.", $"{section.Path}:{nameof( SqlServerConfiguration.DefaultDatabaseConnectionString )}" );
        foreach( var db in section.Value.GetSection( nameof( SqlServerConfiguration.Databases ) ).GetChildren() )
        {
            if( !db.Key.StartsWith( '$' ) ) d.AddItem( db.Key, null, db.Path );
        }
    }
}
