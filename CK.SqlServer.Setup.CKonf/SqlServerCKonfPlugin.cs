namespace CK.Setup.SqlServer;

/// <summary>
/// The configurator's plugin of CK.SqlServer.Setup.Model: it draws the "SqlServer" real object (its databases) in the architecture of the System
/// (<see cref="SqlServerAnalyzer"/>).
/// </summary>
public sealed class SqlServerCKonfPlugin : ICKonfPlugin
{
    /// <inheritdoc />
    public void Register( ICKonfRegistry registry ) => registry.AddAnalyzer<SqlServerConfiguration>( new SqlServerAnalyzer() );
}
