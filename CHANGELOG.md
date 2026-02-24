# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/).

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
