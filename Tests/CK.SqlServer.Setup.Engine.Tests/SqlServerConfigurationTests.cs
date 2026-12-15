using CK.Core;
using CK.Setup;
using CK.Testing;
using NUnit.Framework;
using Shouldly;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CK.Testing.MonitorTestHelper;

namespace CK.SqlServer.Setup.Engine.Tests;

[TestFixture]
public class SqlServerConfigurationTests
{
    static ImmutableConfigurationSection Section( string json )
    {
        return ImmutableConfigurationSection.CreateFromJson( "ckonf", "SqlServer", json );
    }

    static UserMessageCollector Collector() => new UserMessageCollector( new CurrentCultureInfo( new TranslationService(), NormalizedCultureInfo.CodeDefault ) );

    static SqlServerConfiguration Read( string? json )
    {
        var c = Collector();
        ConfigurationModelReader.TryRead<SqlServerConfiguration>( json != null ? Section( json ) : null, "ckonf:SqlServer", c, out var m )
            .ShouldBeTrue( string.Join( ", ", c.UserMessages.Select( x => x.Text ) ) );
        return m!;
    }

    static string[] Errors( string json )
    {
        var c = Collector();
        ConfigurationModelReader.TryRead<SqlServerConfiguration>( Section( json ), "ckonf:SqlServer", c, out _ ).ShouldBeFalse();
        return c.UserMessages.Where( m => m.Level == UserMessageLevel.Error ).Select( m => m.Text ).ToArray();
    }

    [Test]
    public void SqlServerConfiguration_is_a_configurable_real_object()
    {
        ConfigurableTypes.TryCollect( TestHelper.Monitor, [typeof( SqlServerConfiguration )], out var r ).ShouldBeTrue();
        var c = r.ShouldHaveSingleItem();
        c.Kind.ShouldBe( ConfigurableTypeKind.RealObject );
        c.Name.ShouldBe( "SqlServer" );
    }

    [Test]
    public void the_section_is_read()
    {
        var a = Read( """
            {
              "DefaultDatabaseConnectionString": "Server=.;Database=Db",
              "Databases": { "histoDB": { "ConnectionString": "Server=.;Database=Histo", "AutoCreate": true } },
              "GlobalResolution": true
            }
            """ );
        a.DefaultDatabaseConnectionString.Value.ShouldBe( "Server=.;Database=Db" );
        a.Databases.Single().Key.ShouldBe( "histoDB" );
        a.Databases.Single().Value.AutoCreate.ShouldBeTrue();
        a.GlobalResolution.ShouldBeTrue();
        a.IgnoreMissingDependencyIsError.ShouldBeFalse();
    }

    [Test]
    public void the_default_connection_string_is_required()
    {
        var c = Collector();
        ConfigurationModelReader.TryRead<SqlServerConfiguration>( null, "ckonf:SqlServer", c, out _ ).ShouldBeFalse();
        c.UserMessages.ShouldContain( m => m.Text == "'ckonf:SqlServer:DefaultDatabaseConnectionString' is required." );
        ConfigurationModelDescription.Get( typeof( SqlServerConfiguration ) ).GetSecrets()
            .ShouldContain( s => s.Path == "DefaultDatabaseConnectionString" && !s.IsOptional && s.DevDefault != null );
        // The engine creates it before its values.
        new SqlServerConfiguration().DefaultDatabaseConnectionString.Value.ShouldBeNull();
    }

    [TestCase( """{ "GlobalResolution": true }""", "'ckonf:SqlServer:DefaultDatabaseConnectionString' is required." )]
    [TestCase( """{ "DefaultConnectionString": "x" }""", "Unknown key 'ckonf:SqlServer:DefaultConnectionString'" )]
    [TestCase( """{ "Databases": { "h": { "AutoCreate": true } } }""", "'ckonf:SqlServer:Databases:h:ConnectionString' is required." )]
    [TestCase( """{ "Databases": { "h": { "ConnectionString": "x", "Size": 1 } } }""", "Unknown key 'ckonf:SqlServer:Databases:h:Size'" )]
    [TestCase( """{ "DefaultDatabaseConnectionString": "x", "Databases": { "db": { "ConnectionString": "x" } } }""", "is the default one" )]
    [TestCase( """{ "Databases": { "h": { "ConnectionString": " " } } }""", "'ckonf:SqlServer:Databases:h:ConnectionString' must not be empty." )]
    [TestCase( """{ "GlobalResolution": "yes" }""", "'ckonf:SqlServer:GlobalResolution' = 'yes'" )]
    [TestCase( """{ "DefaultDatabaseConnectionString": { "$SECRET": "Bad Name" } }""", "a value or a secret handle" )]
    [TestCase( """{ "DefaultDatabaseConnectionString": { "$SECRET": "A", "Other": 1 } }""", "a value or a secret handle" )]
    public void an_invalid_section_is_an_error( string json, string message )
    {
        Errors( json ).ShouldContain( e => e.Contains( message ) );
    }

    static ImmutableConfigurationSection Ckonf( string sqlServer ) => ImmutableConfigurationSection.CreateFromJson( "ckonf", $$"""{ "SqlServer": {{sqlServer}}, "App": {} }""" );

    [Test]
    public async Task the_build_of_a_deployment_can_not_set_up_the_database_Async()
    {
        var configuration = TestHelper.CreateDefaultEngineConfiguration( generateSourceFiles: false, CompileOption.None );
        configuration.FirstBinPath.Types.Add( typeof( SqlServerConfiguration ) );
        using( TestHelper.Monitor.CollectTexts( out var texts ) )
        {
            var r = await configuration.RunAsync( TestHelper.Monitor,
                                                  appContextConfiguration: Ckonf( """{ "DefaultDatabaseConnectionString": "Server=.;Database=Db" }""" ),
                                                  isDeploymentBuild: true );
            r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Failed );
            texts.ShouldContain( t => t.Contains( "The database can't be set up by the build of a deployment" ) );
        }
        configuration.Aspects.OfType<SqlSetupAspectConfiguration>().ShouldBeEmpty();
    }

    [Test]
    public async Task the_test_helper_configures_the_database_even_when_the_types_do_not_bring_it_Async()
    {
        // No type of the run brings the SqlServer real object (an explicit set of assemblies without a database package):
        // the helper adds it, its engine reads the section.
        var configuration = TestHelper.CreateDefaultEngineConfiguration( generateSourceFiles: false, CompileOption.None );
        configuration.FirstBinPath.Assemblies.Add( "CK.Setupable.Model" );
        configuration.EnsureSqlServerConfigurationAspect();
        var r = await configuration.RunAsync();
        r.Status.ShouldBe( RunStatus.Succeed );
        configuration.Aspects.OfType<SqlSetupAspectConfiguration>().Single().DefaultDatabaseConnectionString.ShouldBe( TestHelper.GetConnectionString() );
    }

    [Test]
    public async Task without_default_connection_string_the_setup_fails_Async()
    {
        var configuration = TestHelper.CreateDefaultEngineConfiguration( generateSourceFiles: false, CompileOption.None );
        configuration.FirstBinPath.Types.Add( typeof( SqlServerConfiguration ) );
        using( TestHelper.Monitor.CollectTexts( out var texts ) )
        {
            var r = await configuration.RunAsync( TestHelper.Monitor );
            r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Failed );
            texts.ShouldContain( t => t.Contains( "DefaultDatabaseConnectionString' is required." ) );
        }
    }

    [Test]
    public async Task the_setup_is_configured_by_the_whole_model_and_the_development_secrets_Async()
    {
        var configuration = TestHelper.CreateDefaultEngineConfiguration( generateSourceFiles: false, CompileOption.None );
        configuration.FirstBinPath.Types.Add( typeof( SqlServerConfiguration ) );
        TestHelper.EnsureDatabase( null, false );
        var secrets = new Dictionary<string, string> { { "Test:Db", TestHelper.GetConnectionString() } };
        var r = await configuration.RunAsync( TestHelper.Monitor,
                                              appContextConfiguration: Ckonf( """{ "DefaultDatabaseConnectionString": { "$SECRET": "Test:Db" }, "IgnoreMissingDependencyIsError": true }""" ),
                                              developmentSecrets: secrets );
        r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Succeed );
        configuration.Aspects.OfType<SetupableAspectConfiguration>().ShouldHaveSingleItem();
        var sql = configuration.Aspects.OfType<SqlSetupAspectConfiguration>().Single();
        sql.DefaultDatabaseConnectionString.ShouldBe( TestHelper.GetConnectionString() );
        sql.IgnoreMissingDependencyIsError.ShouldBeTrue();
    }
}
