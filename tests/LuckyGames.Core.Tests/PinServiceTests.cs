using LuckyGames.Core.Security;

namespace LuckyGames.Core.Tests;

public class PinServiceTests
{
    [Theory]
    [InlineData("1234", true)]
    [InlineData("12345678", true)]
    [InlineData("123", false)]
    [InlineData("123456789", false)]
    [InlineData("12ab", false)]
    [InlineData("", false)]
    public void IsValidFormat_AcceptsFourToEightDigits(string pin, bool expected)
    {
        Assert.Equal(expected, PinService.IsValidFormat(pin));
    }

    [Fact]
    public void Verify_AcceptsTheCreatedPinOnly()
    {
        var (hash, salt) = PinService.Create("2468");
        Assert.True(PinService.Verify("2468", hash, salt));
        Assert.False(PinService.Verify("2469", hash, salt));
        Assert.False(PinService.Verify("2468", hash, "not-base64"));
    }
}
