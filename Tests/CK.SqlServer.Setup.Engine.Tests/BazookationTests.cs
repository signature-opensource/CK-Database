using CK.Testing;
using NUnit.Framework;
using Shouldly;
using System.Linq;
using System.Text;
using static CK.Testing.MonitorTestHelper;

namespace CK.SqlServer.Setup.Engine.Tests;

/// <summary>
/// The kernel procedures CKCore.sRefBazookation and CKCore.sColumnBazookation join one statement per
/// table or constraint with STRING_AGG. If a statement is not nvarchar(max), STRING_AGG cannot return
/// more than 4000 characters and raises error 9829. These tests use enough tables with long names
/// to go over this limit in each joined text.
/// </summary>
[TestFixture]
public class BazookationTests
{
    static SqlServerDatabaseOptions _db = new SqlServerDatabaseOptions( TestHelper.GetScopedDatabaseName( "TEST_SetupEngine_Bazookation" ) );

    const int ChildCount = 80;

    static string ChildTable( int i ) => $"tChild{i:00}_with_a_long_table_name_to_reach_the_limit";

    static string ChildFK( int i ) => $"FK_{ChildTable( i )}_Id";

    static SqlManager OpenFreshDatabase()
    {
        TestHelper.EnsureDatabase( _db, reset: true ).ShouldBeTrue();
        var m = new SqlManager( TestHelper.Monitor );
        m.OpenFromConnectionString( TestHelper.GetConnectionString( _db.DatabaseName ) ).ShouldBeTrue();
        m.EnsureCKCoreIsInstalled( TestHelper.Monitor ).ShouldBeTrue();
        return m;
    }

    /// <summary>
    /// Creates the Bzk.tRoot table with the rows 1 and 2, and <see cref="ChildCount"/> tables
    /// that each have one row with a foreign key to tRoot( Id ) = 1.
    /// </summary>
    static void CreateSchema( SqlManager m )
    {
        m.ExecuteNonQuery( "create schema Bzk;" );
        m.ExecuteNonQuery( "create table Bzk.tRoot( Id int not null constraint PK_Bzk_tRoot primary key ); insert into Bzk.tRoot( Id ) values( 1 ), ( 2 );" );
        var b = new StringBuilder();
        for( int i = 1; i <= ChildCount; ++i )
        {
            b.Append( $"create table Bzk.[{ChildTable( i )}]( Id int not null, constraint [{ChildFK( i )}] foreign key( Id ) references Bzk.tRoot( Id ) );" )
             .Append( $"insert into Bzk.[{ChildTable( i )}]( Id ) values( 1 );" );
        }
        m.ExecuteNonQuery( b.ToString() );
    }

    /// <summary>
    /// Sums the lengths of one statement per child table, as the procedures build them.
    /// </summary>
    static int JoinedLength( System.Func<string, string, string> statement )
    {
        return Enumerable.Range( 1, ChildCount ).Sum( i => statement( $"[Bzk].[{ChildTable( i )}]", $"[{ChildFK( i )}]" ).Length );
    }

    [Test]
    public void sRefBazookation_handles_constraint_texts_over_4000_characters()
    {
        using var m = OpenFreshDatabase();
        CreateSchema( m );

        // Preconditions: the joined texts of the procedure are over the limit of a non-max nvarchar.
        JoinedLength( ( t, c ) => $"alter table {t} nocheck constraint {c};" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"alter table {t}with check check constraint {c};" ).ShouldBeGreaterThan( 4000 );

        m.ExecuteScalar( "declare @r int; exec @r = CKCore.sRefBazookation 'Bzk', 'tRoot', 'Id', '1', '2', 1; select @r;" ).ShouldBe( 0 );

        m.ExecuteScalar( $"select count(*) from Bzk.[{ChildTable( 42 )}] where Id = 2;" ).ShouldBe( 1 );
        var allMoved = string.Join( " union all ", Enumerable.Range( 1, ChildCount ).Select( i => $"select Id from Bzk.[{ChildTable( i )}]" ) );
        m.ExecuteScalar( $"select count(*) from ({allMoved}) a where Id <> 2;" ).ShouldBe( 0 );
        m.ExecuteScalar( "select count(*) from sys.foreign_keys where schema_name( schema_id ) = 'Bzk' and (is_not_trusted = 1 or is_disabled = 1);" ).ShouldBe( 0 );
    }

    [Test]
    public void sColumnBazookation_handles_constraint_texts_over_4000_characters()
    {
        using var m = OpenFreshDatabase();
        CreateSchema( m );
        m.ExecuteNonQuery( "create table Bzk.tNewRoot( NewId int not null constraint PK_Bzk_tNewRoot primary key ); insert into Bzk.tNewRoot( NewId ) values( 1 ), ( 2 );" );

        // Preconditions: the joined texts of the procedure are over the limit of a non-max nvarchar.
        JoinedLength( ( t, c ) => $"alter table {t} nocheck constraint {c};" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"alter table {t} drop constraint {c};" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"alter table {t} add NewId int;" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"update {t} set NewId = [Id];" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"alter table {t} alter column NewId int not null;" ).ShouldBeGreaterThan( 4000 );
        JoinedLength( ( t, c ) => $"alter table {t} drop column [Id];" ).ShouldBeGreaterThan( 4000 );

        m.ExecuteScalar( "declare @r int; exec @r = CKCore.sColumnBazookation 'Bzk', 'tRoot', 'Id', 'Bzk', 'tNewRoot', 'NewId', "
                         + "'FK_{SOURCETABLE}_{SOURCECOLUMN} foreign key ({SOURCECOLUMN}) references Bzk.tNewRoot( NewId )'; select @r;" ).ShouldBe( 0 );

        // Each child table has NewId (not null, value kept) instead of Id, and one foreign key to tNewRoot.
        m.ExecuteScalar( $"select NewId from Bzk.[{ChildTable( 42 )}];" ).ShouldBe( 1 );
        m.ExecuteScalar( "select count(*) from sys.columns c join sys.tables t on t.object_id = c.object_id "
                         + "where schema_name( t.schema_id ) = 'Bzk' and t.name like 'tChild%' and c.name = 'Id';" ).ShouldBe( 0 );
        m.ExecuteScalar( "select count(*) from sys.columns c join sys.tables t on t.object_id = c.object_id "
                         + "where schema_name( t.schema_id ) = 'Bzk' and t.name like 'tChild%' and c.name = 'NewId' and c.is_nullable = 0;" ).ShouldBe( ChildCount );
        m.ExecuteScalar( "select count(*) from sys.foreign_keys where schema_name( schema_id ) = 'Bzk' and referenced_object_id = object_id( 'Bzk.tNewRoot' );" ).ShouldBe( ChildCount );
        m.ExecuteScalar( "select count(*) from sys.foreign_keys where schema_name( schema_id ) = 'Bzk' and referenced_object_id = object_id( 'Bzk.tRoot' );" ).ShouldBe( 0 );
    }
}
