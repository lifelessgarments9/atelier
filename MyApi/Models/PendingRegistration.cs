namespace MyApi.Models;

public sealed class PendingRegistration
{
    public int Id { get; set; }
    public string ChallengeHash { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public long? TelegramUserId { get; set; }
    public long? TelegramChatId { get; set; }
    public int? ExistingUserId { get; set; }
    public int Attempts { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTime ExpiresAt { get; set; }
}
