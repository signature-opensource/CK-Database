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
        return ImmutableConfigurationSection.CreateFromJson( "RealObjects", "SqlServer", json );
    }

    static UserMessageCollector Collector() => new UserMessageCollector( new CurrentCultureInfo( new TranslationService(), NormalizedCultureInfo.CodeDefault ) );

    static SqlServerConfiguration Read( string? json )
    {
        var c = Collector();
        ConfigurationModelReader.TryRead<SqlServerConfiguration>( json != null ? Section( json ) : null, "RealObjects:SqlServer", c, out var m )
            .ShouldBeTrue( string.Join( ", ", c.UserMessages.Select( x => x.Text ) ) );
        return m!;
    }

    static string[] Errors( string json )
    {
        var c = Collector();
        ConfigurationModelReader.TryRead<SqlServerConfiguration>( Section( json ), "RealObjects:SqlServer", c, out _ ).ShouldBeFalse();
        return c.UserMessages.Where( m => m.Level == UserMessageLevel.Error ).Select( m => m.Text ).ToArray();
    }

    [Test]
    public void SqlServerConfiguration_is_a_configurable_real_object()
    {
        ConfigurableRealObjects.TryCollect( TestHelper.Monitor, [typeof( SqlServerConfiguration )], out var r ).ShouldBeTrue();
        r.ShouldHaveSingleItem().SectionPath.ShouldBe( "RealObjects:SqlServer" );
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
        a.DefaultDatabaseConnectionString!.Value.Value.ShouldBe( "Server=.;Database=Db" );
        a.Databases.Single().Key.ShouldBe( "histoDB" );
        a.Databases.Single().Value.AutoCreate.ShouldBeTrue();
        a.GlobalResolution.ShouldBeTrue();
        a.IgnoreMissingDependencyIsError.ShouldBeFalse();
        Read( null ).DefaultDatabaseConnectionString.ShouldBeNull();
    }

    [TestCase( """{ "DefaultConnectionString": "x" }""", "Unknown key 'RealObjects:SqlServer:DefaultConnectionString'" )]
    [TestCase( """{ "Databases": { "h": { "AutoCreate": true } } }""", "'RealObjects:SqlServer:Databases:h:ConnectionString' is required." )]
    [TestCase( """{ "Databases": { "h": { "ConnectionString": "x", "Size": 1 } } }""", "Unknown key 'RealObjects:SqlServer:Databases:h:Size'" )]
    [TestCase( """{ "Databases": { "db": { "ConnectionString": "x" } } }""", "is the default one" )]
    [TestCase( """{ "Databases": { "h": { "ConnectionString": " " } } }""", "'RealObjects:SqlServer:Databases:h:ConnectionString' must not be empty." )]
    [TestCase( """{ "GlobalResolution": "yes" }""", "'RealObjects:SqlServer:GlobalResolution' = 'yes'" )]
    [TestCase( """{ "DefaultDatabaseConnectionString": { "$SECRET": "Bad Name" } }""", "a value or a secret handle" )]
    [TestCase( """{ "DefaultDatabaseConnectionString": { "$SECRET": "A", "Other": 1 } }""", "a value or a secret handle" )]
    public void an_invalid_section_is_an_error( string json, string message )
    {
        Errors( json ).ShouldContain( e => e.Contains( message ) );
    }

    static ImmutableConfigurationSection Ckonf( string realObjects ) => ImmutableConfigurationSection.CreateFromJson( "ckonf", $$"""{ "RealObjects": {{realObjects}}, "App": {} }""" );

    [Test]
    public async Task the_build_of_a_deployment_can_not_set_up_the_database_Async()
    {
        var configuration = TestHelper.CreateDefaultEngineConfiguration( generateSourceFiles: false, CompileOption.None );
        configuration.FirstBinPath.Types.Add( typeof( SqlServerConfiguration ) );
        using( TestHelper.Monitor.CollectTexts( out var texts ) )
        {
            var r = await configuration.RunAsync( TestHelper.Monitor,
                                                  appContextConfiguration: Ckonf( """{ "SqlServer": { "DefaultDatabaseConnectionString": "Server=.;Database=Db" } }""" ),
                                                  isDeploymentBuild: true );
            r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Failed );
            texts.ShouldContain( t => t.Contains( "The database can't be set up by the build of a deployment" ) );
        }
        configuration.Aspects.OfType<SqlSetupAspectConfiguration>().ShouldBeEmpty();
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
            texts.ShouldContain( t => t.Contains( "The \"SqlServer\" real object has no \"DefaultDatabaseConnectionString\"" ) );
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
                                              appContextConfiguration: Ckonf( """{ "SqlServer": { "DefaultDatabaseConnectionString": { "$SECRET": "Test:Db" }, "IgnoreMissingDependencyIsError": true } }""" ),
                                              developmentSecrets: secrets );
        r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Succeed );
        configuration.Aspects.OfType<SetupableAspectConfiguration>().ShouldHaveSingleItem();
        var sql = configuration.Aspects.OfType<SqlSetupAspectConfiguration>().Single();
        sql.DefaultDatabaseConnectionString.ShouldBe( TestHelper.GetConnectionString() );
        sql.IgnoreMissingDependencyIsError.ShouldBeTrue();
    }
}
