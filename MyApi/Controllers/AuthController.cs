using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;
using Npgsql;

namespace MyApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AtelierContext db, BotSettings bot) : ControllerBase
{
    [HttpPost("register"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterDto request, CancellationToken ct)
    {
        if (!bot.Enabled)
            return Problem("Регистрация через Telegram пока недоступна.", statusCode: 503);
        if (Encoding.UTF8.GetByteCount(request.Password) > 72)
            return Problem("Пароль должен занимать не более 72 байт.", statusCode: 400);

        var username = RegistrationSecurity.NormalizeUsername(request.TgUsername);
        var existing = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == username, ct);
        if (existing is not null &&
            (!existing.IsActive || existing.IsTelegramVerified ||
                !BCrypt.Net.BCrypt.Verify(request.Password, existing.PasswordHash)))
            return Problem("Имя уже используется. Для старого аккаунта введите его действующий пароль.", statusCode: 409);

        if (existing is null && request.Password.Length < 8)
            return Problem("Новый пароль должен содержать минимум 8 символов.", statusCode: 400);

        var now = DateTime.UtcNow;
        if (db.Database.IsRelational())
            await db.PendingRegistrations.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync(ct);

        var challenge = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        db.PendingRegistrations.Add(new PendingRegistration
        {
            ChallengeHash = RegistrationSecurity.HashChallenge(challenge),
            Username = username,
            PasswordHash = existing?.PasswordHash ?? BCrypt.Net.BCrypt.HashPassword(request.Password),
            ExistingUserId = existing?.Id,
            ExpiresAt = now.AddMinutes(15)
        });
        await db.SaveChangesAsync(ct);
        return Ok(new { challenge, deepLink = $"https://t.me/{bot.Username}?start=register_{challenge}" });
    }

    [HttpPost("verify"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Verify(VerifyTelegramDto request, CancellationToken ct)
    {
        if (!bot.Enabled)
            return Problem("Регистрация через Telegram пока недоступна.", statusCode: 503);

        var hash = RegistrationSecurity.HashChallenge(request.Challenge);
        var now = DateTime.UtcNow;
        var pending = await db.PendingRegistrations.SingleOrDefaultAsync(
            p => p.ChallengeHash == hash && p.ExpiresAt > now, ct);
        if (pending?.TelegramUserId is null || pending.Attempts >= RegistrationSecurity.MaxAttempts)
            return InvalidCode();

        if (!RegistrationSecurity.Matches(request.Code, RegistrationSecurity.CodeFor(hash, bot.WebhookSecret)))
        {
            pending.Attempts++;
            pending.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Попытка уже обработана. Повторите запрос." });
            }
            return InvalidCode();
        }

        User user;
        if (pending.ExistingUserId is int existingId)
        {
            var existing = await db.Users.SingleOrDefaultAsync(u => u.Id == existingId, ct);
            if (existing is not { IsActive: true, IsTelegramVerified: false } ||
                existing.Username != pending.Username || existing.PasswordHash != pending.PasswordHash)
                return InvalidCode();
            user = existing;
        }
        else
        {
            user = new User { Username = pending.Username, PasswordHash = pending.PasswordHash };
            db.Users.Add(user);
        }
        user.TelegramChatId = pending.TelegramChatId;
        user.TelegramUserId = pending.TelegramUserId;
        user.IsTelegramVerified = true;
        user.UpdatedAt = now;
        db.PendingRegistrations.Remove(pending);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return InvalidCode();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Problem("Этот Telegram-аккаунт уже зарегистрирован.", statusCode: 409);
        }

        return await SignIn(user);
    }

    [HttpPost("login"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginDto request, CancellationToken ct)
    {
        var username = RegistrationSecurity.NormalizeUsername(request.TgUsername);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == username, ct);
        if (user is not { IsActive: true, IsTelegramVerified: true } ||
            Encoding.UTF8.GetByteCount(request.Password) > 72 ||
            !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Problem("Неверные данные или аккаунт недоступен.", statusCode: 401);

        return await SignIn(user);
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    private IActionResult InvalidCode() =>
        BadRequest(new { message = "Код неверный, истёк или регистрация ещё не подтверждена в Telegram." });

    private async Task<IActionResult> SignIn(User user)
    {
        var identity = new ClaimsIdentity(
            [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Role, user.Role)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return Ok(new { username = user.Username });
    }
}
