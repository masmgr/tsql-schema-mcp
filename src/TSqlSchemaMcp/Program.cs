using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TSqlSchemaMcp.Services;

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
