using CK.Core;
using System.Collections.Generic;

namespace CK.Setup;

/// <summary>
/// The "SqlServer" configurable real object: the SQL Server databases that the Apps of an AppContext share. It is
/// configured by the <c>"RealObjects"</c> at the root of the "ckonf.json" of the AppContext:
/// <code>
/// "RealObjects": {
///   "SqlServer": {
///     "DefaultDatabaseConnectionString": "Server=.;Database=MyDB;Integrated Security=True;TrustServerCertificate=true",
///     "Databases": { "histoDB": { "ConnectionString": "...", "AutoCreate": true } },  // Optional: the other databases.
///     "GlobalResolution": false,                                                     // Optional.
///     "IgnoreMissingDependencyIsError": false                                        // Optional.
///   }
/// }
/// </code>
/// Each App whose type set holds it receives this section in the "appsettings.json" of its host, at the same path
/// (<c>"RealObjects:SqlServer"</c>): its start values are set from the host's configuration, and the default database
/// (<see cref="CK.Core.SqlDefaultDatabase"/>) takes its connection string from it.
/// <para>
/// At build time, its engine (<see cref="SqlServerEngineAttribute"/>) reads its whole model and configures the setup of the
/// databases (<see cref="SetupableAspectConfiguration"/> and <see cref="SqlSetupAspectConfiguration"/>): the build of a
/// deployment can't set up a database.
/// </para>
/// <para>
/// The connection strings are secrets: their configuration should be a handle (<c>{ "$SECRET": "&lt;Name&gt;" }</c>, see
/// <see cref="ConfigurationSecret"/>). The setup resolves it from the development secrets (or from the burnt value when a
/// <c>"$LOCK"</c> restricts it to Compile), the host when it starts.
/// </para>
/// </summary>
[ConfigurableRealObject( "SqlServer" )]
[SqlServerEngine]
public class SqlServerConfiguration : IRealObject, IConfigurationModel
{
    /// <summary>
    /// Gets the connection string of the default database ("db").
    /// </summary>
    [ConfigurationSecret]
    public ConfigurationSecretValue? DefaultDatabaseConnectionString { get; init; }

    /// <summary>
    /// Gets the other databases, by logical name ("db" is the default one: it can't be one of them).
    /// </summary>
    public IReadOnlyDictionary<string, SqlServerDatabaseConfiguration> Databases { get; init; } = new Dictionary<string, SqlServerDatabaseConfiguration>();

    /// <summary>
    /// Gets <see cref="SqlSetupAspectConfiguration.GlobalResolution"/>.
    /// </summary>
    public bool GlobalResolution { get; init; }

    /// <summary>
    /// Gets <see cref="SqlSetupAspectConfiguration.IgnoreMissingDependencyIsError"/>.
    /// </summary>
    public bool IgnoreMissingDependencyIsError { get; init; }

    /// <inheritdoc />
    public virtual void Validate( IConfigurationValidationContext context )
    {
        if( DefaultDatabaseConnectionString is { IsHandle: false } v && string.IsNullOrWhiteSpace( v.Value ) )
        {
            context.Error( $"'{context.Path}:DefaultDatabaseConnectionString' must not be empty." );
        }
        foreach( var name in Databases.Keys )
        {
            if( name == SqlSetupAspectConfiguration.DefaultDatabaseName )
            {
                context.Error( $"'{context.Path}:Databases:{name}': the database '{name}' is the default one, its connection string is \"DefaultDatabaseConnectionString\"." );
            }
        }
    }
}

/// <summary>
/// The configuration of a database of the "SqlServer" real object (see <see cref="SqlServerConfiguration"/>) other than the
/// default one.
/// </summary>
public sealed class SqlServerDatabaseConfiguration : IConfigurationModel
{
    /// <summary>
    /// Gets the connection string of the database.
    /// </summary>
    [ConfigurationSecret]
    public required ConfigurationSecretValue ConnectionString { get; init; }

    /// <summary>
    /// Gets whether the database is created when it doesn't exist.
    /// </summary>
    public bool AutoCreate { get; init; }

    /// <inheritdoc />
    public void Validate( IConfigurationValidationContext context )
    {
        if( !ConnectionString.IsHandle && string.IsNullOrWhiteSpace( ConnectionString.Value ) )
        {
            context.Error( $"'{context.Path}:ConnectionString' must not be empty." );
        }
    }
}
