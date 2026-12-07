namespace LuckyGames.Core.Telegram;

public enum TelegramAction
{
    Ignore,
    Reply,
    LinkAndReply,
    SendStatus,
    AddBonus
}

public readonly record struct TelegramDecision(TelegramAction Action, string Text, int Minutes = 0)
{
    public static TelegramDecision Ignore() => new(TelegramAction.Ignore, "");
    public static TelegramDecision Reply(string text) => new(TelegramAction.Reply, text);
    public static TelegramDecision Link(string text) => new(TelegramAction.LinkAndReply, text);
    public static TelegramDecision Status() => new(TelegramAction.SendStatus, "");
    public static TelegramDecision Bonus(int minutes) => new(TelegramAction.AddBonus, "", minutes);
}

public static class TelegramCommands
{
    public static (string Command, string Argument) Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return ("", "");

        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var command = parts[0];
        var at = command.IndexOf('@');
        if (at >= 0)
            command = command[..at];

        var argument = parts.Length > 1 ? parts[1].Trim() : "";
        return (command.ToLowerInvariant(), argument);
    }

    public static TelegramDecision Decide(long? linkedChatId, string? pairCode, long chatId, string? text)
    {
        var (command, argument) = Parse(text);
        var linkedToThisChat = linkedChatId == chatId;
        var linkedToSomeoneElse = linkedChatId is not null && !linkedToThisChat;

        if (command is "/start")
        {
            if (linkedToThisChat)
                return TelegramDecision.Reply("Máy này đã liên kết với Telegram của bạn. Gửi /status để xem game đang chơi.");
            if (linkedToSomeoneElse)
                return TelegramDecision.Ignore();
            if (!string.IsNullOrEmpty(pairCode) && argument == pairCode)
                return TelegramDecision.Link("Đã liên kết LuckyGames. Gửi /status để xem game đang chơi. Gửi plus 10 để thêm 10 phút hôm nay.");
            return TelegramDecision.Reply("Mã chưa đúng. Mở Cài đặt trên máy và gửi đúng dòng /start kèm mã.");
        }

        if (command is "/status" or "/choi")
        {
            if (linkedToThisChat)
                return TelegramDecision.Status();
            if (linkedToSomeoneElse)
                return TelegramDecision.Ignore();
            return TelegramDecision.Reply("Chưa liên kết. Gửi /start kèm mã trên màn hình cài đặt.");
        }

        if (command is "plus" or "/plus")
        {
            if (!linkedToThisChat)
            {
                if (linkedToSomeoneElse)
                    return TelegramDecision.Ignore();
                return TelegramDecision.Reply("Chưa liên kết. Gửi /start kèm mã trên màn hình cài đặt.");
            }

            if (!TryParseMinutes(argument, out var minutes))
                return TelegramDecision.Reply("Bấm plus 10 để thêm 10 phút hôm nay.");

            return TelegramDecision.Bonus(minutes);
        }

        if (linkedToThisChat)
            return TelegramDecision.Reply("Gửi /status để xem game đang chơi. Gửi plus 10 để thêm 10 phút hôm nay.");

        return TelegramDecision.Ignore();
    }

    private static bool TryParseMinutes(string argument, out int minutes)
    {
        minutes = 0;
        var token = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return token is not null
            && int.TryParse(token, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out minutes)
            && minutes > 0;
    }
}
