using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/telegramwebhook/webhook")]
public sealed class TelegramWebhookController(AtelierContext db, TelegramService telegram, BotSettings bot)
    : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> HandleWebhook(TelegramUpdate update, CancellationToken ct)
    {
        if (!bot.Enabled ||
            !RegistrationSecurity.Matches(Request.Headers["X-Telegram-Bot-Api-Secret-Token"].ToString(), bot.WebhookSecret))
            return Unauthorized();

        if (update.Message is not { Chat: { Type: "private" } chat, From: { Id: > 0, Username: not null } sender, Text: not null } message)
            return Ok();

        var match = Regex.Match(message.Text, @"\A/start register_([a-f0-9]{48})\z");
        if (!match.Success)
            return Ok();

        var hash = RegistrationSecurity.HashChallenge(match.Groups[1].Value);
        var now = DateTime.UtcNow;
        var pending = await db.PendingRegistrations.SingleOrDefaultAsync(
            p => p.ChallengeHash == hash && p.ExpiresAt > now, ct);
        if (pending is null || pending.Attempts >= RegistrationSecurity.MaxAttempts ||
            pending.Username != RegistrationSecurity.NormalizeUsername(sender.Username) ||
            (pending.TelegramUserId.HasValue && pending.TelegramUserId != sender.Id))
        {
            await telegram.SendMessageAsync(chat.Id, "Ссылка истекла или создана для другого Telegram-аккаунта.", ct);
            return Ok();
        }

        if (pending.TelegramUserId is null)
        {
            pending.TelegramUserId = sender.Id;
            pending.TelegramChatId = chat.Id;
            pending.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return StatusCode(503);
            }
        }

        var code = RegistrationSecurity.CodeFor(hash, bot.WebhookSecret);
        var delivered = await telegram.SendMessageAsync(pending.TelegramChatId!.Value,
            $"Код подтверждения Atelier: {code}. Введите его на сайте.", ct);
        return delivered ? Ok() : StatusCode(503);
    }
}
