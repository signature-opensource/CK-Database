using CK.Setup;

namespace CK.Core;

/// <summary>
/// Default <see cref="SqlDatabase"/>.
/// </summary>
public class SqlDefaultDatabase : SqlDatabase
{
    /// <summary>
    /// Initializes the default database. Its name is <see cref="SqlDatabase.DefaultDatabaseName"/>
    /// and <see cref="SqlDatabase.DefaultSchemaName"/> is registered.
    /// </summary>
    public SqlDefaultDatabase()
        : base( DefaultDatabaseName )
    {
        EnsureSchema( DefaultSchemaName );
    }

    // The run time default connection string: the one of the "SqlServer" real object (its start values are read from
    // "SqlServer" of the host's configuration before any ConfigureServices, where it is required). A host without the
    // section (a test host) keeps the connection string of the setup.
    void ConfigureServices( StObjContextRoot.ServiceRegister r, SqlServerConfiguration configuration )
    {
        if( configuration.DefaultDatabaseConnectionString.Value is string cs )
        {
            ConnectionString = cs;
        }
    }
}
