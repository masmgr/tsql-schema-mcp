# TSqlSchemaMcp

> **⚠️ Development Discontinued**
>
> This project has been discontinued. A more feature-complete alternative exists:
> **[mssqlclient-mcp-server](https://github.com/aadversteeg/mssqlclient-mcp-server)**

An MCP (Model Context Protocol) server that provides SQL Server schema information.
Enables AI assistants to browse database table structures, relationships, indexes, stored procedures, user-defined functions, and more.

## Available Tools

| Tool | Description |
|------|-------------|
| `list_tables` | List tables and views (filterable by schema name, keyword, and `top` for result limiting; collation follows database collation) |
| `describe_table` | Table summary for SQL query generation and review (column names/types/nullability, primary key, clustered index, unique constraints) |
| `describe_columns` | Detailed column information for a table or view (data type, nullability, primary key, defaults, identity, computed columns, extended properties) |
| `list_relationships` | Foreign key relationships for a table (both referencing and referenced directions) |
| `count_relationships` | Count foreign key relationships per table (outgoing/incoming/total, sorted by total descending; filterable by schema, keyword, minCount, and `top`) |
| `list_indexes` | Index information for a table (clustered/non-clustered, PK, uniqueness, key columns, included columns, filter expression) |
| `search_columns` | Keyword search for column names across all tables (supports `top` for result limiting) |
| `list_procedures` | List stored procedures (filterable by schema name, keyword, and `top` for result limiting; collation follows database collation) |
| `describe_procedure` | Parameter details for a stored procedure (name, type, direction). Does not retrieve T-SQL default value metadata |
| `list_functions` | List user-defined functions (scalar, inline table-valued, multi-statement table-valued; filterable by schema name, keyword, and `top`; collation follows database collation) |
| `describe_function` | Details of a user-defined function (type, return type, parameters, output columns for table-valued functions). Does not retrieve T-SQL default value metadata |
| `list_schemas` | List schemas in the database (filterable by keyword and `top`; collation follows database collation) |
| `describe_view` | SQL definition and metadata of a view (supports `maxLines` for definition truncation; use describe_table/describe_columns for column info) |
| `list_triggers` | List DML triggers (optionally filtered by table, schema, keyword, and `top` for result limiting) |
| `describe_trigger` | Trigger definition and metadata (type, events, enabled status, SQL definition; supports `maxLines` for definition truncation) |
| `get_object_definition` | SQL definition of any programmable object (view, procedure, function, trigger; supports `maxLines` for definition truncation) |
| `execute_select_query` | Execute a read-only SELECT query against the database (supports `maxRows` for result limiting and `timeout` for query timeout; uses transaction rollback for safety) |

## Installation

Install as a .NET global tool:

```bash
dotnet tool install -g TSqlSchemaMcp
```

Or as a local tool:

```bash
dotnet new tool-manifest  # if not already created
dotnet tool install TSqlSchemaMcp
```

Then run:

```bash
tsql-schema-mcp --connection-string "Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"
```

## Prerequisites

- .NET 8.0 SDK (or .NET 8.0 Runtime for tool installation)
- Access to a SQL Server instance

## Build

```bash
dotnet build src/TSqlSchemaMcp/TSqlSchemaMcp.csproj
```

## Test

```bash
dotnet test src/TSqlSchemaMcp.Tests/TSqlSchemaMcp.Tests.csproj
```

## Run

Specify the connection string via an environment variable or a command-line argument (command-line argument takes precedence).

```bash
# Environment variable
export TSQL_SCHEMA_MCP_CONNECTION_STRING="Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet run --project src/TSqlSchemaMcp

# Command-line argument
dotnet run --project src/TSqlSchemaMcp -- --connection-string "Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"
```

## MCP Client Configuration Example

Claude Desktop (`claude_desktop_config.json`):

Using the installed tool:

```json
{
  "mcpServers": {
    "tsql-schema": {
      "command": "tsql-schema-mcp",
      "args": [
        "--connection-string",
        "Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"
      ]
    }
  }
}
```

Using `dotnet run` (for development):

```json
{
  "mcpServers": {
    "tsql-schema": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "C:/repos/tsql-schema-mcp/src/TSqlSchemaMcp"
      ],
      "env": {
        "TSQL_SCHEMA_MCP_CONNECTION_STRING": "Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"
      }
    }
  }
}
```

## Security Notes

- **Prefer environment variables** over `--connection-string` for passing connection strings. Command-line arguments appear in shell history and process listings.
- Use a **read-only database user** for the connection. This server only reads schema metadata from `sys.*` catalog views.
- Consider adding `ApplicationIntent=ReadOnly` to the connection string for SQL Server read-only routing support.
- Database exception messages are sanitized to prevent connection string leakage through error responses.

## Recommended Workflow

For AI assistants exploring a database schema, the following tool sequence is recommended:

1. `list_schemas()` — Get an overview of available schemas
2. `list_tables(schema: "sales", keyword: "order")` — Find relevant tables
3. `describe_table("sales.Orders")` — Get column summary for SQL generation
4. `list_relationships("sales.Orders")` — Understand foreign key connections
5. `list_indexes("sales.Orders")` — Check available indexes for query optimization

For stored procedures and functions:

1. `list_procedures(schema: "dbo")` — Find procedures
2. `describe_procedure("dbo.GetOrders")` — Get parameter details
3. `get_object_definition("dbo.GetOrders", maxLines: 100)` — View the SQL definition (use maxLines to avoid large outputs)

## Project Structure

```
src/TSqlSchemaMcp/
├── Program.cs                         # Entry point & DI configuration
├── Models/                            # Data models
│   ├── TableInfo.cs
│   ├── ColumnInfo.cs
│   ├── RelationshipInfo.cs
│   ├── RelationshipCount.cs
│   ├── IndexInfo.cs
│   ├── ColumnSearchResult.cs
│   ├── ProcedureInfo.cs
│   ├── FunctionInfo.cs
│   ├── ParameterInfo.cs
│   ├── FunctionColumnInfo.cs
│   ├── FunctionDetailResult.cs
│   ├── SchemaInfo.cs
│   ├── ViewDefinitionInfo.cs
│   ├── TriggerInfo.cs
│   ├── TriggerDetailInfo.cs
│   └── ObjectDefinitionInfo.cs
├── Helpers/                           # Shared utilities
│   ├── DefinitionTruncator.cs
│   ├── ResultLimiter.cs
│   ├── SelectQueryValidator.cs
│   └── DependencySql.cs
├── Services/
│   ├── DatabaseConnectionFactory.cs   # DB connection factory
│   └── DbConnectionExtensions.cs      # Exception-sanitized DB queries
└── Tools/                             # MCP tool definitions
    ├── TableTools.cs
    ├── RelationshipTools.cs
    ├── IndexTools.cs
    ├── ColumnSearchTools.cs
    ├── ProcedureTools.cs
    ├── FunctionTools.cs
    ├── SchemaTools.cs
    ├── ViewTools.cs
    ├── TriggerTools.cs
    ├── ObjectDefinitionTools.cs
    └── QueryTools.cs
```

## Dependencies

- [ModelContextProtocol](https://github.com/modelcontextprotocol/csharp-sdk) - MCP C# SDK
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient) - SQL Server driver
- [Dapper](https://github.com/DapperLib/Dapper) - Micro ORM
- [Microsoft.Extensions.Hosting](https://learn.microsoft.com/dotnet/core/extensions/generic-host) - Generic Host
