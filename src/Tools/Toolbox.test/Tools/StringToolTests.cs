using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class StringToolTests
{
    [Theory]
    [InlineData("FirstName", false, "First|Name")]
    [InlineData("FirstName", true, "First|Name")]
    [InlineData("firstName", false, "first|Name")]
    [InlineData("firstName", true, "First|Name")]
    [InlineData("first name", false, "first|name")]
    [InlineData("first name", true, "First|Name")]
    [InlineData("  first    name  ", true, "First|Name")]
    [InlineData("first_name-value.data", true, "First|Name|Value|Data")]
    [InlineData("HTMLParser", false, "HTML|Parser")]
    [InlineData("parseHTML", true, "Parse|HTML")]
    [InlineData("Item2Name", false, "Item2|Name")]
    [InlineData("ID", false, "ID")]
    [InlineData("a", true, "A")]
    public void WordBreak(string input, bool capitalize, string expected)
    {
        var result = StringTool.WordBreak(input, capitalize);
        string.Join('|', result).Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("_-.")]
    public void WordBreakNoWords(string input)
    {
        StringTool.WordBreak(input, true).Count.Be(0);
    }

    [Fact]
    public void WordBreakSpan()
    {
        ReadOnlySpan<char> input = "xx firstName xx".AsSpan(3, 9);
        string.Join('|', StringTool.WordBreak(input, true)).Be("First|Name");
    }

    [Fact]
    public void WordBreakLongWord()
    {
        string word = new string('a', 1000);
        var result = StringTool.WordBreak(word, true);

        result.Count.Be(1);
        result[0].Be("A" + new string('a', 999));
    }
}
