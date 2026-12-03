using System.Net.Http.Json;

namespace MyApi.Services;

public class TelegramService(HttpClient client, BotSettings settings, ILogger<TelegramService> logger)
{
    public Task<bool> SetWebhookAsync(Uri address) =>
        PostAsync("setWebhook", new
        {
            url = address.AbsoluteUri,
            secret_token = settings.WebhookSecret,
            allowed_updates = new[] { "message" }
        }, CancellationToken.None);

    public virtual Task<bool> SendMessageAsync(long chatId, string message, CancellationToken ct) =>
        PostAsync("sendMessage", new { chat_id = chatId, text = message }, ct);

    private async Task<bool> PostAsync(string method, object payload, CancellationToken ct)
    {
        try
        {
            using var response = await client.PostAsJsonAsync($"/bot{settings.Token}/{method}", payload, ct);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Telegram {Method} returned HTTP {Status}.", method, (int)response.StatusCode);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("Telegram {Method} could not reach Telegram.", method);
            return false;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Telegram {Method} timed out.", method);
            return false;
        }
    }
}
