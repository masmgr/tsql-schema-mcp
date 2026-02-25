using System.Reflection;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using TSqlSchemaMcp.Services;

string version = Assembly.GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
    ?? "unknown";

if (args.Any(a => a is "--version" or "-v"))
{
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
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--connection-string")
    {
        if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            throw new InvalidOperationException("Option '--connection-string' requires a value.");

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
    .AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation
        {
            Name = "tsql-schema-mcp",
            Version = version,
        };
    })
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
