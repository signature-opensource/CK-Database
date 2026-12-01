using CK.Core;
using System;

namespace CK.Setup;

/// <summary>
/// Binds <see cref="SqlServerConfiguration"/> to its engine: its implementation (CK.Setup.SqlServerEngineAttributeImpl in
/// CK.SqlServer.Setup.Engine) configures the setup of the databases from the whole model of the "SqlServer" real object,
/// at build time.
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = false )]
public sealed class SqlServerEngineAttribute : EngineAttribute
{
    /// <summary>
    /// Initializes a new <see cref="SqlServerEngineAttribute"/>.
    /// </summary>
    public SqlServerEngineAttribute()
        : base( "CK.Setup.SqlServerEngineAttributeImpl, CK.SqlServer.Setup.Engine" )
    {
    }
}
