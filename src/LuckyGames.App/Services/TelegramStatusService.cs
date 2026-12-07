using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LuckyGames.Core.Session;
using LuckyGames.Core.Telegram;

namespace LuckyGames.App.Services;

public sealed class TelegramStatusService : IDisposable
{
    private readonly SessionController _session;
    private readonly Action? _onChanged;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(40) };
    private CancellationTokenSource? _cts;

    public TelegramStatusService(SessionController session, Action? onChanged = null)
    {
        _session = session;
        _onChanged = onChanged;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => PollAsync(_cts.Token));
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _http.Dispose();
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        long offset = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            var token = _session.CopySettings().TelegramBotToken;
            if (string.IsNullOrWhiteSpace(token))
            {
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                continue;
            }

            try
            {
                var updates = await GetUpdatesAsync(token, offset, cancellationToken);
                foreach (var update in updates)
                {
                    offset = update.UpdateId + 1;
                    if (update.ChatId is not long chatId)
                        continue;
                    await HandleAsync(token, chatId, update.Text, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }
    }

    private async Task HandleAsync(string token, long chatId, string? text, CancellationToken cancellationToken)
    {
        var settings = _session.CopySettings();
        var decision = TelegramCommands.Decide(settings.TelegramChatId, settings.TelegramPairCode, chatId, text);
        switch (decision.Action)
        {
            case TelegramAction.Ignore:
                return;
            case TelegramAction.LinkAndReply:
                var code = TelegramCommands.Parse(text).Argument;
                if (!_session.TryLinkTelegram(chatId, code))
                {
                    await SendAsync(token, chatId, "Mã không đúng hoặc máy đã được liên kết.", cancellationToken);
                    return;
                }

                _onChanged?.Invoke();
                await SendAsync(token, chatId, decision.Text, cancellationToken);
                return;
            case TelegramAction.SendStatus:
                await SendAsync(token, chatId, PlayStatusText.Format(_session.Tick(0)), cancellationToken);
                return;
            case TelegramAction.AddBonus:
                var before = _session.Tick(0).BonusMinutes;
                var snapshot = _session.AddBonusMinutes(decision.Minutes);
                var added = snapshot.BonusMinutes - before;
                var lead = added <= 0
                    ? "Hôm nay đã đủ phút cộng thêm."
                    : $"Đã thêm {added} phút.";
                await SendAsync(token, chatId, lead + "\n\n" + PlayStatusText.Format(snapshot), cancellationToken);
                return;
            default:
                if (!string.IsNullOrEmpty(decision.Text))
                    await SendAsync(token, chatId, decision.Text, cancellationToken);
                return;
        }
    }

    private async Task<IReadOnlyList<TelegramIncoming>> GetUpdatesAsync(string token, long offset, CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync(
            BotUrl(token, "getUpdates"),
            new { offset, timeout = 25, allowed_updates = new[] { "message" } },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!document.RootElement.TryGetProperty("result", out var result))
            return [];

        var list = new List<TelegramIncoming>();
        foreach (var item in result.EnumerateArray())
        {
            var updateId = item.GetProperty("update_id").GetInt64();
            long? chatId = null;
            string? text = null;
            if (item.TryGetProperty("message", out var message))
            {
                if (message.TryGetProperty("chat", out var chat) && chat.TryGetProperty("id", out var id))
                    chatId = id.GetInt64();
                if (message.TryGetProperty("text", out var textElement))
                    text = textElement.GetString();
            }

            list.Add(new TelegramIncoming(updateId, chatId, text));
        }

        return list;
    }

    private async Task SendAsync(string token, long chatId, string text, CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync(
            BotUrl(token, "sendMessage"),
            new OutgoingMessage(chatId, text),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string BotUrl(string token, string method) =>
        $"https://api.telegram.org/bot{token}/{method}";

    private readonly record struct TelegramIncoming(long UpdateId, long? ChatId, string? Text);

    private sealed class OutgoingMessage(long chatId, string text)
    {
        [JsonPropertyName("chat_id")] public long ChatId { get; } = chatId;
        [JsonPropertyName("text")] public string Text { get; } = text;
        [JsonPropertyName("reply_markup")] public ReplyKeyboard Markup { get; } = ReplyKeyboard.Parent;
    }

    private sealed class ReplyKeyboard
    {
        public static ReplyKeyboard Parent { get; } = new();

        [JsonPropertyName("keyboard")]
        public KeyButton[][] Keyboard { get; } =
        [
            [new KeyButton("plus 10"), new KeyButton("/status")]
        ];

        [JsonPropertyName("resize_keyboard")] public bool ResizeKeyboard { get; } = true;
        [JsonPropertyName("is_persistent")] public bool IsPersistent { get; } = true;
    }

    private sealed class KeyButton(string text)
    {
        [JsonPropertyName("text")] public string Text { get; } = text;
    }
}
