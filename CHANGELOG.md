# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/).

## [0.3.0] - 2026-02-25

### Added

- `execute_select_query` tool for read-only SELECT query execution with maxRows/timeout parameters
- `count_relationships` tool for counting FK relationships per table with schema/keyword/minCount/top filter
- Dependency information (referenced objects) to `describe_procedure`, `describe_function`, `describe_view`, `describe_trigger`
- ServerInfo declaration in MCP server initialization
- `SelectQueryValidator` for safe SELECT query validation

### Changed

- Improved MCP tool descriptions for better LLM tool selection
- Improved SELECT query validation and execution performance
- CRLF handling improvements in `DefinitionTruncator`

### Fixed

- `top` parameter handling in `IndexTools`, `RelationshipTools`, `SchemaTools`

## [0.2.0] - 2026-02-25

### Added

- `maxLines` parameter for `get_object_definition`, `describe_view`, and `describe_trigger` to truncate large SQL definitions and prevent LLM context overflow
- `top` parameter for `list_tables`, `list_procedures`, `list_functions`, `list_schemas`, `list_triggers`, and `search_columns` to limit result count
- Exception sanitization layer (`DbConnectionExtensions`) to prevent connection string leakage through error messages
- Security Notes section in README with connection string handling best practices
- Recommended Workflow section in README for AI assistant usage guidance

### Changed

- All database queries now use sanitized exception handling (`SafeQueryAsync` / `SafeQueryFirstOrDefaultAsync`)

## [0.1.0] - 2026-02-25

### Added

- MCP server for SQL Server schema inspection over stdio transport
- `list_tables` — List tables and views with schema/keyword filter
- `describe_table` — Column details (type, PK, default value, extended properties, etc.)
- `list_relationships` — Foreign key relationships (bidirectional)
- `list_indexes` — Index information
- `search_columns` — Keyword search for column names across all tables
- `list_procedures` — List stored procedures with schema/keyword filter
- `describe_procedure` — Stored procedure parameter details
- `list_functions` — List user-defined functions with schema/keyword filter
- `describe_function` — User-defined function metadata and parameter details
- `list_schemas` — List schemas with keyword filter
- `describe_view` — View SQL definition and metadata
- `list_triggers` — List DML triggers with table/keyword filter
- `describe_trigger` — Trigger definition and metadata
- `get_object_definition` — SQL definition of any programmable object
- .NET Tool packaging with NuGet metadata (`dotnet tool install`)
- `--version` and `--help` argument handling
- `--connection-string` argument and `TSQL_SCHEMA_MCP_CONNECTION_STRING` environment variable support
- GitHub Actions CI/CD pipeline
- Unit tests for table name parsing and input validation

### Fixed

- Bracket parsing for escaped brackets and invalid formats in `TryParseTableName`
- Input validation and trimming for `search_columns` keyword parameter
- Validation that `--connection-string` argument has a value
