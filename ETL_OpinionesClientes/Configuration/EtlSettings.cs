namespace ETL_OpinionesClientes.Configuration;

public class EtlSettings
{
    public string CsvBasePath { get; set; } = string.Empty;
    public string CsvPath { get; set; } = string.Empty;
    public string SocialCsvPath { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int IntervalMinutes { get; set; } = 60;
}