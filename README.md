# TSqlSchemaMcp

An MCP (Model Context Protocol) server that provides SQL Server schema information.
Enables AI assistants to browse database table structures, relationships, indexes, stored procedures, user-defined functions, and more.

## Available Tools

| Tool | Description |
|------|-------------|
| `list_tables` | List tables and views (distinguished by type `BASE TABLE`/`VIEW`, filterable by schema name and keyword; collation follows database collation) |
| `describe_table` | Table summary for SQL query generation and review (column names/types/nullability, primary key, clustered index, unique constraints) |
| `describe_columns` | Detailed column information for a table or view (data type, nullability, primary key, defaults, identity, computed columns, extended properties) |
| `list_relationships` | Foreign key relationships for a table (both referencing and referenced directions) |
| `list_indexes` | Index information for a table (clustered/non-clustered, PK, uniqueness, key columns, included columns, filter expression) |
| `search_columns` | Keyword search for column names across all tables |
| `list_procedures` | List stored procedures (filterable by schema name and keyword; collation follows database collation) |
| `describe_procedure` | Parameter details for a stored procedure (name, type, direction). Does not retrieve T-SQL default value metadata |
| `list_functions` | List user-defined functions (scalar, inline table-valued, multi-statement table-valued; filterable by schema name and keyword; collation follows database collation) |
| `describe_function` | Details of a user-defined function (type, return type, parameters, output columns for table-valued functions). Does not retrieve T-SQL default value metadata |
| `list_schemas` | List schemas in the database (filterable by keyword; collation follows database collation) |
| `describe_view` | SQL definition and metadata of a view (use describe_table/describe_columns for column info) |
| `list_triggers` | List DML triggers (optionally filtered by table, schema, and keyword) |
| `describe_trigger` | Trigger definition and metadata (type, events, enabled status, SQL definition) |
| `get_object_definition` | SQL definition of any programmable object (view, procedure, function, trigger) |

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

## Project Structure

```
src/TSqlSchemaMcp/
├── Program.cs                         # Entry point & DI configuration
├── Models/                            # Data models
│   ├── TableInfo.cs
│   ├── ColumnInfo.cs
│   ├── RelationshipInfo.cs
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
├── Services/
│   └── DatabaseConnectionFactory.cs   # DB connection factory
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
    └── ObjectDefinitionTools.cs
```

## Dependencies

- [ModelContextProtocol](https://github.com/modelcontextprotocol/csharp-sdk) - MCP C# SDK
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient) - SQL Server driver
- [Dapper](https://github.com/DapperLib/Dapper) - Micro ORM
- [Microsoft.Extensions.Hosting](https://learn.microsoft.com/dotnet/core/extensions/generic-host) - Generic Host
