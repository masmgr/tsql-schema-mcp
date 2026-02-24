using System.Reflection;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TSqlSchemaMcp.Services;

if (args.Any(a => a is "--version" or "-v"))
{
    string version = Assembly.GetExecutingAssembly()
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
        ?? "unknown";
    Console.WriteLine(version);
    return;
}

if (args.Any(a => a is "--help" or "-h"))
{
    Console.WriteLine("""
        tsql-schema-mcp - MCP server for SQL Server schema inspection

        Usage:
          tsql-schema-mcp [options]

        Options:
          --connection-string <CONNECTION_STRING>  SQL Server connection string
          --version, -v                            Show version information
          --help, -h                               Show this help message

        Environment Variables:
          TSQL_SCHEMA_MCP_CONNECTION_STRING        Fallback connection string
                                                   (used when --connection-string is not provided)

        The server communicates over stdio using the Model Context Protocol (MCP).
        """);
    return;
}

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

string? connectionString = null;
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--connection-string")
    {
        connectionString = args[i + 1];
        break;
    }
}
connectionString ??= Environment.GetEnvironmentVariable("TSQL_SCHEMA_MCP_CONNECTION_STRING");

builder.Services.AddSingleton(new DatabaseConnectionFactory(
    connectionString ?? throw new InvalidOperationException(
        "Connection string is required. Set TSQL_SCHEMA_MCP_CONNECTION_STRING " +
        "or pass --connection-string \"...\"")));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
