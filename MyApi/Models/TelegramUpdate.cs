using System.Text.Json.Serialization;

namespace MyApi.Models;

public sealed record TelegramUpdate([property: JsonPropertyName("message")] TelegramMessage? Message);
public sealed record TelegramMessage(
    [property: JsonPropertyName("from")] TelegramUser? From,
    [property: JsonPropertyName("chat")] TelegramChat? Chat,
    [property: JsonPropertyName("text")] string? Text);
public sealed record TelegramUser(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("username")] string? Username);
public sealed record TelegramChat(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("type")] string? Type);
