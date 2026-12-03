using CicdPoc.Core;

namespace CicdPoc.Tests.Unit;

[Trait("Category", "Unit")]
public class BuildInfoTests
{
    [Fact]
    public void Parse_SplitsVersionAndCommit()
    {
        var info = BuildInfo.Parse("1.0.42+abc1234", "DEV");

        Assert.Equal("1.0.42", info.Version);
        Assert.Equal("abc1234", info.Commit);
        Assert.Equal("DEV", info.Environment);
    }

    [Fact]
    public void Parse_WithoutCommit_UsesLocalCommit()
    {
        var info = BuildInfo.Parse("1.0.42", "QA");

        Assert.Equal("1.0.42", info.Version);
        Assert.Equal(BuildInfo.LocalCommit, info.Commit);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Parse_WithNoVersion_UsesLocalDefaults(string? value)
    {
        var info = BuildInfo.Parse(value, "Development");

        Assert.Equal(BuildInfo.LocalVersion, info.Version);
        Assert.Equal(BuildInfo.LocalCommit, info.Commit);
    }

    [Fact]
    public void FromAssembly_ReturnsInfoForThisAssembly()
    {
        var info = BuildInfo.FromAssembly(typeof(BuildInfoTests).Assembly, "TEST");

        Assert.False(string.IsNullOrWhiteSpace(info.Version));
        Assert.Equal("TEST", info.Environment);
    }

    [Fact]
    public void FromAssembly_RejectsNull()
    {
        Assert.Throws<ArgumentNullException>(() => BuildInfo.FromAssembly(null!, "TEST"));
    }
}
