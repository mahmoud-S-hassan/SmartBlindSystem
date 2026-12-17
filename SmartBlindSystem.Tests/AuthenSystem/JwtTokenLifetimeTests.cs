using BlindSystem.Service.AuthenSystem;
using Xunit;

namespace SmartBlindSystem.Tests.AuthenSystem;

public class JwtTokenLifetimeTests
{
    [Fact]
    public void GetExpirationDate_UsesConfiguredDays()
    {
        var now = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

        var expiration = JwtTokenLifetime.GetExpirationDate("30", now);

        Assert.Equal(now.AddDays(30), expiration);
    }

    [Fact]
    public void GetExpirationDate_DefaultsToThirtyDays()
    {
        var now = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

        var expiration = JwtTokenLifetime.GetExpirationDate(null, now);

        Assert.Equal(now.AddDays(30), expiration);
    }

    [Fact]
    public void GetExpirationDate_RejectsDurationOutsideDateTimeRange()
    {
        Assert.Throws<InvalidOperationException>(() => JwtTokenLifetime.GetExpirationDate("100000000"));
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void GetDurationInDays_RejectsInvalidValues(string value)
    {
        Assert.Throws<InvalidOperationException>(() => JwtTokenLifetime.GetDurationInDays(value));
    }
}
