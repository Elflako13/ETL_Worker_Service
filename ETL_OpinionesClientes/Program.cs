using ETL_OpinionesClientes;
using ETL_OpinionesClientes.Configuration;
using ETL_OpinionesClientes.Extractors;
using ETL_OpinionesClientes.Services;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .Build())
    .CreateLogger();

try
{
    Log.Information("=== Iniciando ETL_OpinionesClientes ===");

    var builder = Host.CreateApplicationBuilder(args);

    builder.Logging.ClearProviders();
    builder.Services.AddSerilog();

    builder.Services.Configure<EtlSettings>(
        builder.Configuration.GetSection("EtlSettings"));

    builder.Services.AddHttpClient("ApiCliente", client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["EtlSettings:ApiBaseUrl"] ?? "https://localhost");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    builder.Services.AddTransient<IExtractor, CsvExtractor>();
    builder.Services.AddTransient<IExtractor, DatabaseExtractor>();
    builder.Services.AddTransient<IExtractor, ApiExtractor>();

    builder.Services.AddTransient<DataLoader>();

    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "El Worker Service terminó inesperadamente.");
}
finally
{
    Log.CloseAndFlush();
}