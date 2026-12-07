namespace LuckyGames.App;

public static class AppAbout
{
    public const string Credit = "Phần mềm miễn phí. Lương Trọng Nghĩa làm và phát hành.";

    // Điền vị trí tải vào đây khi có. Để trống thì màn hình giữ dòng chờ.
    public const string DownloadLocation = "";

    public static string DownloadLine =>
        string.IsNullOrWhiteSpace(DownloadLocation)
            ? "Tải về: …………………………"
            : "Tải về: " + DownloadLocation.Trim();
}
