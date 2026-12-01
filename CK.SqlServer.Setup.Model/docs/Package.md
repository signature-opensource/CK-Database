The model of the SQL Server databases of a CKomposable application: the base real objects (`SqlDatabase`, `SqlPackage`, `SqlTable`) and the attributes (`SqlTableAttribute`, `SqlProcedureAttribute`...) that declare their setup and their SQL objects.

`SqlServerConfiguration` is the "SqlServer" configurable real object that configures the databases (the root key `"SqlServer": { ... }` in the configuration of the AppContext, and in the configuration of its hosts), and `SqlDefaultDatabase` is the default database ("db") at run time: it takes its connection string from it.
