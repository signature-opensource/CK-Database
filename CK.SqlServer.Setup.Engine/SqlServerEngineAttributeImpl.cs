using CK.Core;
using CK.Engine.ReaDI;
using CK.TypeCache;

namespace CK.Setup;

/// <summary>
/// The engine of the "SqlServer" real object (<see cref="SqlServerConfiguration"/>, through its
/// <see cref="SqlServerEngineAttribute"/>): before the legacy engine creates its aspects, it adds the configurations of
/// the 3 steps setup (<see cref="SetupableAspectConfiguration"/>, an implementation detail of SQL Server) and of the
/// SQL Server setup (<see cref="SqlSetupAspectConfiguration"/>) from the whole model of the real object, read with the
/// values of the build (<see cref="GenContext.TryReadBuildConfiguration{TModel}"/>: its secrets resolved).
/// <para>
/// The configurations that the engine configuration already has (a "CKSetup.xml", a test) are completed: a configured
/// value replaces theirs. Without a default connection string at the end, the setup can't run: it is an error. The build of
/// a deployment can't set up its database (the SQL layer can't generate the scripts yet): it is an error.
/// </para>
/// </summary>
[ReaDI]
public sealed class SqlServerEngineAttributeImpl : EngineAttributeImpl<ICachedType, SqlServerEngineAttribute>
{
    /// <summary>
    /// Adds the legacy aspect configurations of the setup of the databases.
    /// </summary>
    /// <param name="monitor">The monitor to use.</param>
    /// <param name="gen">The root context.</param>
    /// <param name="legacy">The builder of the configuration of the legacy engine.</param>
    [ReaDI]
    public void ConfigureSetup( IActivityMonitor monitor, GenContext gen, LegacyEngineConfiguration legacy )
    {
        // The setup of the database is done by the build (the legacy SQL layer can't generate the scripts): the build of a
        // deployment can't do it (its database is not the one of the build machine, and a build never changes it).
        if( gen.IsDeploymentBuild )
        {
            monitor.Error( "The database can't be set up by the build of a deployment: the \"SqlServer\" real object sets up the database at build time (the SQL layer can't generate the scripts yet). Leave this AppContext out of the deployment (\"Deployment\": { \"AppContexts\": [...] })." );
            return;
        }
        if( !gen.TryReadBuildConfiguration<SqlServerConfiguration>( monitor, out var configuration ) ) return;
        configuration ??= new SqlServerConfiguration();
        var engine = legacy.Configuration;
        engine.EnsureAspect<SetupableAspectConfiguration>();
        var sql = engine.EnsureAspect<SqlSetupAspectConfiguration>();
        if( configuration.DefaultDatabaseConnectionString?.Value is string defaultConnectionString )
        {
            sql.DefaultDatabaseConnectionString = defaultConnectionString;
        }
        foreach( var (name, d) in configuration.Databases )
        {
            sql.Databases.RemoveAll( x => x.LogicalDatabaseName == name );
            sql.Databases.Add( new SqlDatabaseDescriptor( name, d.ConnectionString.Value!, d.AutoCreate ) );
        }
        sql.GlobalResolution |= configuration.GlobalResolution;
        sql.IgnoreMissingDependencyIsError |= configuration.IgnoreMissingDependencyIsError;
        if( sql.DefaultDatabaseConnectionString == null )
        {
            monitor.Error( "The \"SqlServer\" real object has no \"DefaultDatabaseConnectionString\" (its \"SqlServer\" section at the root of the AppContext): the database can't be set up." );
        }
    }
}
