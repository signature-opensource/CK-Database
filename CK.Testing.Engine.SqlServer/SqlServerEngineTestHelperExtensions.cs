using CK.Core;
using CK.Setup;
using CK.Testing.SqlServer;
using System.Text.Json.Nodes;
using static CK.Testing.MonitorTestHelper;

namespace CK.Testing;


/// <summary>
/// Provides EngineConfiguration.EnsureSqlServerConfigurationAspect() helper.
/// </summary>
public static class SqlServerEngineTestHelperExtensions
{
    /// <summary>
    /// Configures the database of the test run as a solution does: the <c>"SqlServer"</c> section of the configuration
    /// of the AppContext (see <see cref="EnsureSqlServerSection(EngineConfiguration)"/>), that the engine of the
    /// <see cref="SqlServerConfiguration"/> real object turns into the setup of the database. Its
    /// <c>"DefaultDatabaseConnectionString"</c> is the one of the test database; a new section has
    /// <c>"IgnoreMissingDependencyIsError": true</c>. The <see cref="SqlServerConfiguration"/> is added to the types of all
    /// the BinPaths (<see cref="EngineConfiguration.GlobalTypes"/>): its engine reads the section even when the types of the
    /// test don't bring it (an explicit set of assemblies without a database package). The ordering of the graphs is set on
    /// the engine configuration and its <see cref="SetupableAspectConfiguration"/>.
    /// <para>
    /// The database is created if it doesn't exist.
    /// </para>
    /// </summary>
    /// <param name="engineConfiguration">This engine configuration to configure.</param>
    /// <param name="databaseOptions">Optional <see cref="ISqlServerDatabaseOptions"/>.</param>
    /// <param name="resetDatabase">True to reset the database even if its options match the <paramref name="databaseOptions"/>.</param>
    /// <param name="revertOrderingName">
    /// By default, the topological sort of the real objects and setupable items graphs randomly sort the
    /// items in the same rank with their ascending or descending names. This helps find missing constraints
    /// in the graphs.
    /// <para>
    /// To disable the random behavior, set this to false or true.
    /// </para>
    /// </param>
    public static void EnsureSqlServerConfigurationAspect( this EngineConfiguration engineConfiguration,
                                                           ISqlServerDatabaseOptions? databaseOptions = null,
                                                           bool resetDatabase = false,
                                                           bool? revertOrderingName = null )
    {
        bool revertOrdering = revertOrderingName ?? (Environment.TickCount % 2) == 0;
        if( revertOrdering )
        {
            TestHelper.Monitor.Info( "Reverting ordering names in both real objects and setupable items graphs." );
        }
        engineConfiguration.RevertOrderingNames = revertOrdering;
        var setupable = engineConfiguration.EnsureAspect<SetupableAspectConfiguration>();
        setupable.RevertOrderingNames = revertOrdering;

        engineConfiguration.GlobalTypes.Add( typeof( SqlServerConfiguration ) );
        var sqlServer = engineConfiguration.EnsureSqlServerSection();
        if( sqlServer.Count == 0 ) sqlServer["IgnoreMissingDependencyIsError"] = true;
        sqlServer["DefaultDatabaseConnectionString"] = TestHelper.GetConnectionString( databaseOptions?.DatabaseName );
        TestHelper.EnsureDatabase( databaseOptions, resetDatabase );
    }

    /// <summary>
    /// Gets the <c>"SqlServer"</c> section of the configuration of the AppContext of the test run (see
    /// <see cref="EngineTestHelperExtensions.EnsureAppContextConfiguration(EngineConfiguration)"/>): the configuration of the
    /// <see cref="SqlServerConfiguration"/> real object (<c>"DefaultDatabaseConnectionString"</c>, <c>"Databases"</c>...),
    /// that a test can change until the run.
    /// </summary>
    /// <param name="engineConfiguration">This engine configuration.</param>
    /// <returns>The "SqlServer" section, created empty on the first call.</returns>
    public static JsonObject EnsureSqlServerSection( this EngineConfiguration engineConfiguration )
    {
        var appContext = engineConfiguration.EnsureAppContextConfiguration();
        if( appContext["SqlServer"] is not JsonObject sqlServer )
        {
            appContext["SqlServer"] = sqlServer = new JsonObject();
        }
        return sqlServer;
    }
}
