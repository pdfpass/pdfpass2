using Xunit;

namespace PDFPass2.Avalonia.Tests;

public sealed class DevelopmentLaunchOptionsTests
{
    [Theory]
    [InlineData("Simulated", null)]
    [InlineData("Simulated", "fixture", "--development-profile", "fixture")]
    [InlineData("Inspect", null, "--inspect-local-pdf")]
    [InlineData("Inspect", "fixture", "--inspect-local-pdf", "--development-profile", "fixture")]
    [InlineData("Lock", null, "--lock-local-pdf")]
    [InlineData("Lock", "fixture", "--lock-local-pdf", "--development-profile", "fixture")]
    public void LaunchModesAreExplicit(string mode, string? profile, params string[] args)
    {
        Assert.True(Program.TryParseDevelopmentOptions(args, out var selectedMode, out var selectedProfile));
        Assert.Equal(mode, selectedMode.ToString());
        Assert.Equal(profile, selectedProfile);
    }

    [Theory]
    [InlineData("sample.pdf")]
    [InlineData("--inspect-local-pdf", "sample.pdf")]
    [InlineData("--development-profile")]
    [InlineData("--inspect-local-pdf", "--inspect-local-pdf")]
    [InlineData("--inspect-local-pdf", "--development-profile", "fixture", "sample.pdf")]
    [InlineData("--lock-local-pdf", "sample.pdf")]
    [InlineData("--lock-local-pdf", "--inspect-local-pdf")]
    [InlineData("--lock-local-pdf", "--owner-password", "fixture")]
    [InlineData("--unlock-local-pdf")]
    [InlineData("--recover-local-pdf")]
    public void LaunchDoesNotAcceptStartupPathsOrAmbiguousArguments(params string[] args) =>
        Assert.False(Program.TryParseDevelopmentOptions(args, out _, out _));
}
