using CK.Core;
using CK.Setup;
using NUnit.Framework;
using Shouldly;
using System.Linq;
using static CK.Testing.MonitorTestHelper;

namespace CK.SqlServer.Setup.CKonf.Tests;

[TestFixture]
public class SqlServerAnalyzerTests
{
    // The plugin is found by the host in the folder of the tests, as the configurator does.
    static CKonfDrawing Draw( string json )
    {
        var config = new EngineConfiguration();
        config.FirstBinPath.Path = TestHelper.BinFolder;
        config.FirstBinPath.DiscoverAssembliesFromPath = true;
        var assemblies = CK.TypeCache.AssemblyCache.Run( TestHelper.Monitor, config );
        assemblies.Success.ShouldBeTrue();
        var host = CKonfHost.Create( TestHelper.Monitor, assemblies );
        var engine = new EngineConfiguration();
        engine.FirstBinPath.Path = TestHelper.BinFolder;
        var app = host.CreateApp( TestHelper.Monitor, "$App", ImmutableConfigurationSection.CreateFromJson( "Apps", "$App", "{}" ), engine ).ShouldNotBeNull();
        var section = ImmutableConfigurationSection.CreateFromJson( "AppContexts:Auth3", "SqlServer", json );
        var report = host.Analyze( TestHelper.Monitor, new CKonfSection( section, typeof( SqlServerConfiguration ), null, app ) );
        report.Problems.ShouldBeEmpty();
        return report.Drawing.ShouldNotBeNull();
    }

    [Test]
    public void the_databases_are_drawn_by_their_logical_name_without_their_connection_string()
    {
        var d = Draw( """
                      {
                        "DefaultDatabaseConnectionString": { "$SECRET": "Auth3:Database", "$DEV_DEFAULT": "Server=.;Database=Hidden" },
                        "Databases": { "histoDB": { "ConnectionString": "Server=.;Password=Hidden", "AutoCreate": true } }
                      }
                      """ );
        (d.Shape, d.Text, d.Size).ShouldBe( (CKonfShape.Database, "SQL Server", CKonfSize.Medium) );
        d.Items.ShouldBe( [new CKonfDrawingItem( CKonfShape.Database, "db", "The default database.", "AppContexts:Auth3:SqlServer:DefaultDatabaseConnectionString" ),
                           new CKonfDrawingItem( CKonfShape.Database, "histoDB", null, "AppContexts:Auth3:SqlServer:Databases:histoDB" )] );
    }

    [Test]
    public void there_is_always_the_default_database()
    {
        Draw( "{}" ).Items.Select( i => i.Text ).ShouldBe( ["db"] );
    }
}
