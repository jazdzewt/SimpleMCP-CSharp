using ModelContextProtocol.Server;
using System.ComponentModel;
using Azure;
using Azure.Data.Tables;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();
app.MapMcp();
app.Run();

public class OsobaEntity : ITableEntity
{
    public string PartitionKey { get; set; }
    public string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string Imie { get; set; }
    public string Nazwisko { get; set; }
}

[McpServerToolType]
public static class TableTools
{
    private const string TableName = "Osoby";
    private static string GetConnectionString()
    {
        var conn = Environment.GetEnvironmentVariable("MY_STORAGE_CONNECTION");
        return conn ?? "UseDevelopmentStorage=true"; 
    }

    [McpServerTool, Description("Adds a new person to Azure Table Storage. Requires first name and last name.")]
    public static async Task<string> AddPerson(
        [Description("First name of the person to add (e.g., 'Jan')")] string first_name, 
        [Description("Last name of the person to add (e.g., 'Kowalski')")] string last_name)
    {
        try
        {
            string connectionString = GetConnectionString();

            var tableClient = new TableClient(connectionString, TableName);
            await tableClient.CreateIfNotExistsAsync();

            var nowaOsoba = new OsobaEntity
            {
                PartitionKey = "Pracownicy",
                RowKey = Guid.NewGuid().ToString(),
                Imie = first_name,
                Nazwisko = last_name
            };

            await tableClient.AddEntityAsync(nowaOsoba);

            return $"Sukces! Dodano osobę: {first_name} {last_name} (ID: {nowaOsoba.RowKey})";
        }
        catch (Exception ex)
        {
            return $"Błąd zapisu do tabeli: {ex.Message}";
        }
    }

    [McpServerTool, Description("Pobiera listę wszystkich osób z tabeli.")]
    public static async Task<string> ListPeople()
    {
        try
        {
            string connectionString = GetConnectionString();
            var tableClient = new TableClient(connectionString, TableName);
            
            var queryResults = tableClient.QueryAsync<OsobaEntity>(filter: $"PartitionKey eq 'Pracownicy'");

            var sb = new System.Text.StringBuilder();
            await foreach (var osoba in queryResults)
            {
                sb.AppendLine($"- {osoba.Imie} {osoba.Nazwisko} (ID: {osoba.RowKey})");
            }

            return sb.Length > 0 ? sb.ToString() : "Tabela jest pusta.";
        }
        catch (Exception ex)
        {
             return $"Błąd odczytu: {ex.Message}";
        }
    }
}