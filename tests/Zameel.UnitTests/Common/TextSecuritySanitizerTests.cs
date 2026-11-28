using FluentAssertions;
using Zameel.Application.Common;

namespace Zameel.UnitTests.Common;

public class TextSecuritySanitizerTests
{
    [Theory]
    [InlineData("<script>alert('xss')</script>كتاب فيزياء", "alert('xss')كتاب فيزياء")]
    [InlineData("<b>كتاب</b> <i>هندسة برمجيات</i>", "كتاب هندسة برمجيات")]
    [InlineData("<iframe src='evil.com'></iframe>السلام عليكم", "السلام عليكم")]
    [InlineData("نص عربي سليم 100%", "نص عربي سليم 100%")]
    public void Sanitize_RemovesHtmlTagsProperly(string input, string expected)
    {
        var result = TextSecuritySanitizer.Sanitize(input);
        result.Should().Be(expected);
    }
}
