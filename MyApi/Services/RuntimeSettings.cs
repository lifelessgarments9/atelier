using Npgsql;

namespace MyApi.Services;

public sealed record BotSettings(string Token, string Username, string WebhookSecret)
{
    public bool Enabled =>
        System.Text.RegularExpressions.Regex.IsMatch(Token, @"\A[0-9]+:[A-Za-z0-9_-]+\z") &&
        System.Text.RegularExpressions.Regex.IsMatch(Username, @"\A[A-Za-z0-9_]{5,32}\z") &&
        System.Text.RegularExpressions.Regex.IsMatch(WebhookSecret, @"\A[A-Za-z0-9_-]{32,256}\z");
}

public static class RuntimeSettings
{
    public static string DatabaseConnection(IConfiguration config)
    {
        if (config.GetConnectionString("DefaultConnection") is { Length: > 0 } supplied)
            return supplied;

        var password = Secret(config, "DB_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set DB_PASSWORD or ConnectionStrings__DefaultConnection.");

        return new NpgsqlConnectionStringBuilder
        {
            Host = config["DB_HOST"] ?? config["Database:Host"] ?? "localhost",
            Port = config.GetValue<int?>("DB_PORT") ?? config.GetValue<int>("Database:Port", 5432),
            Database = config["DB_NAME"] ?? "atelier",
            Username = config["DB_USERNAME"] ?? "atelier",
            Password = password,
            GssEncryptionMode = GssEncryptionMode.Disable,
            SslMode = config.GetValue("DB_SSL_MODE", SslMode.Prefer)
        }.ConnectionString;
    }

    public static BotSettings Telegram(IConfiguration config) => new(
        Secret(config, "BOT_TOKEN") ?? "",
        (config["BOT_USERNAME"] is { Length: > 0 } username ? username : config["BotConfig:Username"] ?? "").TrimStart('@'),
        Secret(config, "BOT_WEBHOOK_SECRET") ?? "");

    private static string? Secret(IConfiguration config, string name) =>
        config[$"{name}_FILE"] is { Length: > 0 } file ? File.ReadAllText(file).TrimEnd('\r', '\n') : config[name];
}
