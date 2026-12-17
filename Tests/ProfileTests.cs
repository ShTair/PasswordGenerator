using PasswordGenerator;
using Xunit;

public class ProfileTests
{
    [Fact]
    public void DefaultIncludesAllGroups()
    {
        var profile = PasswordProfile.Default;
        for (int i = 0; i < 100; i++)
        {
            var password = profile.Generate();
            Assert.Equal(20, password.Length);
            foreach (var rule in profile.Rules.Take(4))
                Assert.True(password.Count(c => rule.Characters.Contains(c)) >= 3);
        }
    }

    [Fact]
    public void LegacyDrawsIndependentlyAndPreservesSpaces()
    {
        var profile = PasswordProfile.Import("2 a \r\n0 b\r\n3", "例.txt");
        Assert.Equal("例", profile.Name);
        Assert.Equal("  aab", new string(profile.Generate().Order().ToArray()));
    }

    [Fact]
    public void JsonContainsNameAndRules()
    {
        var profile = PasswordProfile.Import("""
            {"name":"記号","rules":[{"count":1,"characters":"!"},{"count":1,"characters":null}]}
            """, "example.json");
        Assert.Equal("記号", profile.Name);
        Assert.Equal("!!", profile.Generate());
    }

    [Theory]
    [InlineData("-1 abc")]
    [InlineData("4 abc")]
    [InlineData("1 abc\n4")]
    [InlineData("1 abc\ninvalid")]
    [InlineData("0 abc")]
    public void RejectsInvalidSettings(string text) =>
        Assert.Throws<FormatException>(() => PasswordProfile.Import(text, "example.txt"));
}
