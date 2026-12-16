using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Tests;

public class StartupApprovalTests
{
    [Fact]
    public void A_missing_value_means_enabled()
    {
        Assert.True(StartupApproval.IsEnabled(null));
        Assert.True(StartupApproval.IsEnabled([]));
    }

    [Theory]
    [InlineData((byte)0x02, true)]
    [InlineData((byte)0x06, true)]
    [InlineData((byte)0x03, false)]
    [InlineData((byte)0x07, false)]
    public void The_first_byte_decides(byte first, bool enabled)
        => Assert.Equal(enabled, StartupApproval.IsEnabled([first, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));

    [Fact]
    public void Disabling_records_the_time()
    {
        var now = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);
        var data = StartupApproval.Encode(false, now);

        Assert.Equal(12, data.Length);
        Assert.False(StartupApproval.IsEnabled(data));
        Assert.Equal(now.ToFileTimeUtc(), BitConverter.ToInt64(data, 4));
    }

    [Fact]
    public void Enabling_round_trips()
    {
        var data = StartupApproval.Encode(true, DateTime.UtcNow);
        Assert.True(StartupApproval.IsEnabled(data));
        Assert.All(data.Skip(1), b => Assert.Equal((byte)0, b));
    }

    [Fact]
    public void The_disabled_time_round_trips()
    {
        var now = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal(now, StartupApproval.DisabledAt(StartupApproval.Encode(false, now)));
    }

    [Fact]
    public void No_disabled_time_without_a_usable_value()
    {
        Assert.Null(StartupApproval.DisabledAt(null));
        Assert.Null(StartupApproval.DisabledAt(StartupApproval.Encode(true, DateTime.UtcNow)));
        Assert.Null(StartupApproval.DisabledAt([0x03, 0, 0, 0]));
        Assert.Null(StartupApproval.DisabledAt([0x03, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));
        Assert.Null(StartupApproval.DisabledAt([0x03, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F]));
    }
}
