# CK.SqlServer.Setup.CKonf

The configurator's plugin of [CK.SqlServer.Setup.Model](../CK.SqlServer.Setup.Model) (see
[CK.CKonf.Abstractions](https://github.com/signature-opensource/CK-Engine/blob/stable/CK.CKonf.Abstractions/README.md)):
it draws the "SqlServer" real object (its databases) in the architecture of the System.

The drawing of a `"SqlServer"` section (`SqlServerConfiguration`) is a `CKonfShape.Database` "SQL Server" with an item per
database, by its logical name: `db`, the default one, then the ones of `"Databases"`. An item selects its property. The
connection strings are secrets: the plugin never reads them.
