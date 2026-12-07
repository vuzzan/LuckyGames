using System.Security.Cryptography;

namespace LuckyGames.Core.Telegram;

public static class TelegramPairCode
{
    public static string Create() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}
