# LuckyGames

Phần mềm miễn phí. Lương Trọng Nghĩa làm và phát hành.

Tải về: …………………………

Ứng dụng theo dõi giờ chơi game trên Windows và Linux. Hết hạn mức trong ngày thì các game đã chọn bị đóng. Có thể bật thêm khung giờ theo từng ngày trong tuần; ngoài khung giờ đó game cũng bị đóng. Ứng dụng khác vẫn dùng được. PIN phụ huynh mới vào được cài đặt hoặc thoát app.

Dữ liệu nằm ở thư mục `LuckyGames` trong AppData (`%AppData%\LuckyGames` trên Windows, `~/.local/share/LuckyGames` trên Linux).

## Chạy

SDK đang dùng là .NET 10, cài tại `G:\dotnet`.

```powershell
G:\dotnet\dotnet.exe test
G:\dotnet\dotnet.exe run --project src\LuckyGames.App
```

Nếu terminal mới đã nhận PATH, `dotnet --version` sẽ là 10.0.404.

Trên Linux, Avalonia cần các thư viện hệ thống như `libfontconfig1`, `libfreetype6`, `libx11-6` và `libice6`.

## Telegram

Trong Cài đặt, dán token bot lấy từ @BotFather rồi bấm Lưu. Gửi đúng dòng `/start` kèm mã hiện trên máy. Sau đó gửi `/status` để xem game đang chạy, giờ đã chơi và giờ còn lại. Gửi `plus 10` để cộng 10 phút cho hôm nay (cũng nhận số phút khác, ví dụ `plus 30`). Chỉ chat đã liên kết mới xem và cộng giờ được. Telegram không đổi hạn mức ngày hay PIN.
