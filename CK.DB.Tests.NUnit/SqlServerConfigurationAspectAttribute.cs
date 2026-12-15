using CK.Core;
using CK.Testing;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using System;
using static CK.Testing.MonitorTestHelper;
using CK.Setup;
using CK.Cris;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CK.DB.Tests.NUnit;

/// <summary>
/// Configures the database of the <see cref="SharedEngine"/> (the "SqlServer" section of its AppContext, see
/// <see cref="SqlServerEngineTestHelperExtensions.EnsureSqlServerConfigurationAspect"/>) and registers the Cris execution context.
/// </summary>
[AttributeUsage( AttributeTargets.Assembly, AllowMultiple = false )]
public class SqlServerConfigurationAspectAndCrisExecutionContext : Attribute, ITestAction
{
    public SqlServerConfigurationAspectAndCrisExecutionContext()
    {
        TestHelper.OnlyOnce( RegisterSqlServerAspectAndCrisExecutionContext );
    }

    static void RegisterSqlServerAspectAndCrisExecutionContext()
    {
        SharedEngine.AutoConfigure += c =>
        {
            c.EnsureSqlServerConfigurationAspect();
            // The tests resolve the CrisExecutionContext: it is registered with its constructor dependencies.
            c.GlobalTypes.Add( typeof( CrisExecutionContext ) );
            c.GlobalTypes.Add( typeof( RawCrisExecutor ) );
            c.GlobalTypes.Add( typeof( DarkSideCrisEventHub ) );
            c.GlobalTypes.Add( typeof( RawCrisReceiver ) );
        };
        SharedEngine.AutoConfigureServices += s =>
        {
            // We use TryAdd here because we are in a test context: if
            // other similar hooks wants to make a IActivityMonitor aware
            // SharedEngine bound to another monitor than the TestHelper.Monitor
            // they can, even if they comes before this one.
            s.TryAddScoped<IActivityMonitor>( sp => TestHelper.Monitor );
            s.TryAddScoped<IParallelLogger>( sp => TestHelper.Monitor.ParallelLogger );
        };
    }

    void ITestAction.BeforeTest( ITest test ) { }

    void ITestAction.AfterTest( ITest test ) { }

    ActionTargets ITestAction.Targets => ActionTargets.Default;

}
