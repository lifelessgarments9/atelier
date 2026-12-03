using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyApi.Controllers;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace Backend.Tests;

public sealed class AuthControllerTests
{
    private static readonly BotSettings Bot = new("123456:test_token", "AtelierAuthBot", new string('s', 32));

    [Fact]
    public async Task RegistrationRequiresMatchingTelegramConfirmationAndConsumesChallenge()
    {
        await using var db = CreateContext();
        var controller = CreateController(db);
        var response = Assert.IsType<OkObjectResult>(await controller.Register(
            new RegisterDto { TgUsername = "@Client1", Password = "test-password" }, default));
        var challenge = (string)response.Value!.GetType().GetProperty("challenge")!.GetValue(response.Value)!;
        var pending = Assert.Single(db.PendingRegistrations);
        Assert.Equal("client1", pending.Username);
        Assert.NotEqual(challenge, pending.ChallengeHash);
        var request = new VerifyTelegramDto
        {
            Challenge = challenge,
            Code = RegistrationSecurity.CodeFor(pending.ChallengeHash, Bot.WebhookSecret)
        };

        Assert.IsType<BadRequestObjectResult>(await controller.Verify(request, default));
        pending.TelegramUserId = 42;
        pending.TelegramChatId = 42;
        await db.SaveChangesAsync();

        Assert.IsType<OkObjectResult>(await controller.Verify(request, default));
        Assert.Equal(42L, Assert.Single(db.Users).TelegramUserId);
        Assert.Empty(db.PendingRegistrations);
        Assert.IsType<BadRequestObjectResult>(await controller.Verify(request, default));
    }

    [Fact]
    public async Task VerificationRejectsFurtherAttemptsAfterLimit()
    {
        await using var db = CreateContext();
        var controller = CreateController(db);
        var challenge = new string('a', 48);
        var pending = new PendingRegistration
        {
            ChallengeHash = RegistrationSecurity.HashChallenge(challenge),
            Username = "client1",
            TelegramUserId = 42,
            TelegramChatId = 42,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        db.PendingRegistrations.Add(pending);
        await db.SaveChangesAsync();

        var code = RegistrationSecurity.CodeFor(pending.ChallengeHash, Bot.WebhookSecret);
        var request = new VerifyTelegramDto { Challenge = challenge, Code = code == "123456" ? "654321" : "123456" };
        for (var attempt = 0; attempt < RegistrationSecurity.MaxAttempts; attempt++)
            Assert.IsType<BadRequestObjectResult>(await controller.Verify(request, default));

        request.Code = code;
        Assert.IsType<BadRequestObjectResult>(await controller.Verify(request, default));
        Assert.Empty(db.Users);
    }

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, true, false, false)]
    public async Task LoginRequiresVerifiedActiveAccountAndCorrectPassword(bool active, bool verified, bool correct, bool succeeds)
    {
        await using var db = CreateContext();
        db.Users.Add(new User
        {
            Username = "client1", PasswordHash = BCrypt.Net.BCrypt.HashPassword("test-password"),
            IsActive = active, IsTelegramVerified = verified
        });
        await db.SaveChangesAsync();

        var result = await CreateController(db).Login(
            new LoginDto { TgUsername = "@Client1", Password = correct ? "test-password" : "wrong-password" }, default);
        if (succeeds)
            Assert.IsType<OkObjectResult>(result);
        else
            Assert.Equal(401, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task WebhookRequiresSecretAndTelegramAccountMatch()
    {
        await using var db = CreateContext();
        var challenge = new string('b', 48);
        db.PendingRegistrations.Add(new PendingRegistration
        {
            ChallengeHash = RegistrationSecurity.HashChallenge(challenge), Username = "client1",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await db.SaveChangesAsync();

        var telegram = new Mock<TelegramService>(new HttpClient(), Bot,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<TelegramService>.Instance);
        telegram.Setup(t => t.SendMessageAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var webhook = new TelegramWebhookController(db, telegram.Object, Bot)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        TelegramUpdate Update(string sender) => new(new TelegramMessage(
            new TelegramUser(42, sender), new TelegramChat(42, "private"), "/start register_" + challenge));

        Assert.IsType<UnauthorizedResult>(await webhook.HandleWebhook(Update("client1"), default));
        webhook.Request.Headers["X-Telegram-Bot-Api-Secret-Token"] = Bot.WebhookSecret;
        Assert.IsType<OkResult>(await webhook.HandleWebhook(Update("another"), default));
        Assert.Null(Assert.Single(db.PendingRegistrations).TelegramUserId);
        Assert.IsType<OkResult>(await webhook.HandleWebhook(Update("CLIENT1"), default));
        Assert.Equal(42L, Assert.Single(db.PendingRegistrations).TelegramUserId);
    }

    private static AtelierContext CreateContext() => new(new DbContextOptionsBuilder<AtelierContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static AuthController CreateController(AtelierContext context)
    {
        var authentication = new Mock<IAuthenticationService>();
        authentication.Setup(s => s.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string>(),
            It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<AuthenticationProperties>())).Returns(Task.CompletedTask);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        services.AddSingleton(authentication.Object);
        return new AuthController(context, Bot)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    RequestServices = services.BuildServiceProvider()
                }
            }
        };
    }
}
