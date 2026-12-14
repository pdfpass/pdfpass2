using Xunit;

namespace PDFPass2.Avalonia.Tests;

public sealed class DevelopmentLaunchOptionsTests
{
    [Theory]
    [InlineData(false, null)]
    [InlineData(false, "fixture", "--development-profile", "fixture")]
    [InlineData(true, null, "--inspect-local-pdf")]
    [InlineData(true, "fixture", "--inspect-local-pdf", "--development-profile", "fixture")]
    public void LaunchModesAreExplicit(bool inspect, string? profile, params string[] args)
    {
        Assert.True(Program.TryParseDevelopmentOptions(args, out var selectedMode, out var selectedProfile));
        Assert.Equal(inspect, selectedMode);
        Assert.Equal(profile, selectedProfile);
    }

    [Theory]
    [InlineData("sample.pdf")]
    [InlineData("--inspect-local-pdf", "sample.pdf")]
    [InlineData("--development-profile")]
    [InlineData("--inspect-local-pdf", "--inspect-local-pdf")]
    [InlineData("--inspect-local-pdf", "--development-profile", "fixture", "sample.pdf")]
    public void LaunchDoesNotAcceptStartupPathsOrAmbiguousArguments(params string[] args) =>
        Assert.False(Program.TryParseDevelopmentOptions(args, out _, out _));
}
