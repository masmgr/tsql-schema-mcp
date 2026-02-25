# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

An MCP (Model Context Protocol) server that provides SQL Server schema information (tables, columns, relationships, indexes, stored procedures, user-defined functions). Implemented in .NET 8.0 / C#.

## Build & Test Commands

```bash
# Build
dotnet build src/TSqlSchemaMcp/TSqlSchemaMcp.csproj

# Run all tests
dotnet test src/TSqlSchemaMcp.Tests/TSqlSchemaMcp.Tests.csproj

# Run a single test class
dotnet test src/TSqlSchemaMcp.Tests/TSqlSchemaMcp.Tests.csproj --filter "FullyQualifiedName~ParseTableNameTests"

# Run a single test method
dotnet test src/TSqlSchemaMcp.Tests/TSqlSchemaMcp.Tests.csproj --filter "FullyQualifiedName~ParseTableNameTests.Should_default_to_dbo_schema"

# Run (connection string via environment variable or --connection-string argument)
dotnet run --project src/TSqlSchemaMcp -- --connection-string "Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True"

# Pack as .NET tool
dotnet pack src/TSqlSchemaMcp/TSqlSchemaMcp.csproj --configuration Release --output ./artifacts

# Install locally for testing
dotnet tool install --global --add-source ./artifacts TSqlSchemaMcp

# Uninstall
dotnet tool uninstall -g TSqlSchemaMcp
```

## Architecture

Operates as an MCP server over the stdio transport, providing read-only SQL Server schema information to AI assistants.

### Layer Structure

- **Program.cs** — Entry point. Configures services and the MCP server using Generic Host + DI. Connection string resolution order: `--connection-string` argument > `TSQL_SCHEMA_MCP_CONNECTION_STRING` environment variable.
- **Tools/** — MCP tool definitions. Static classes auto-registered via `[McpServerToolType]` / `[McpServerTool]` attributes. Each tool receives `DatabaseConnectionFactory` through DI and queries `sys.*` catalog views using `SafeQueryAsync` / `SafeQueryFirstOrDefaultAsync` (exception-sanitized Dapper wrappers).
- **Services/DatabaseConnectionFactory** — Factory that holds the connection string and creates `IDbConnection` instances. Registered as a singleton.
- **Services/DbConnectionExtensions** — Extension methods wrapping Dapper calls with exception sanitization to prevent connection string leakage.
- **Helpers/DefinitionTruncator** — Truncates large SQL definitions by line count (used by `maxLines` parameter).
- **Helpers/ResultLimiter** — Limits result sets and adds truncation metadata (used by `top` parameter).
- **Models/** — POCOs that map Dapper query results. Serialized to JSON as tool return values.

### MCP Tools

| Tool Name | Class | Description |
|-----------|-------|-------------|
| `list_tables` | TableTools | List tables and views (schema/keyword/top filter) |
| `describe_table` | TableTools | Column details (type, PK, default value, extended properties, etc.) |
| `describe_columns` | TableTools | Detailed column information (defaults, identity, computed, extended properties) |
| `list_relationships` | RelationshipTools | Foreign key relationships (bidirectional) |
| `count_relationships` | RelationshipTools | Count FK relationships per table (schema/keyword/minCount/top filter) |
| `list_indexes` | IndexTools | Index information |
| `search_columns` | ColumnSearchTools | Keyword search for column names across all tables (top filter) |
| `list_procedures` | ProcedureTools | List stored procedures (schema/keyword/top filter) |
| `describe_procedure` | ProcedureTools | Stored procedure parameter details |
| `list_functions` | FunctionTools | List user-defined functions (schema/keyword/top filter) |
| `describe_function` | FunctionTools | User-defined function metadata and parameter details |
| `list_schemas` | SchemaTools | List schemas (keyword/top filter) |
| `describe_view` | ViewTools | View SQL definition and metadata (maxLines truncation) |
| `list_triggers` | TriggerTools | List DML triggers (table/keyword/top filter) |
| `describe_trigger` | TriggerTools | Trigger definition and metadata (maxLines truncation) |
| `get_object_definition` | ObjectDefinitionTools | SQL definition of any programmable object (maxLines truncation) |
| `execute_select_query` | QueryTools | Execute a read-only SELECT query (maxRows/timeout) |

### Test Structure

Uses xUnit. The test project has `InternalsVisibleTo` access to internal members (e.g., `ParseTableName`) in the main project. Unit tests only — no database connection required.

## Coding Conventions

- Use file-scoped namespaces (`namespace Foo;`)
- Use `var` only when the type is obvious; use explicit type names for built-in types
- Private fields use camelCase
- Braces follow the Allman style (opening brace on a new line)
- Indentation: 4 spaces for C#, 2 spaces for XML/JSON/YAML
- Line endings: LF
