namespace Toolbox.Tools;

public class StringTool
{
    private const int StackAllocThreshold = 256;

    /// <summary>
    /// Break a string into words based on space, camel case and pascal case.
    /// For example "FirstName" becomes "First Name"
    /// For example "firstName" becomes "first Name" if capitalizeFirstLetter is false, otherwise "First Name"
    /// For example "first name" becomes "first name" if capitalizeFirstLetter is false, otherwise "First Name"
    /// For example "HTMLParser" becomes "HTML Parser" (acronyms are kept together)
    ///
    /// Extra spaces are removed
    /// Any non-letter or non-digit character is treated as a space
    /// </summary>
    public static IReadOnlyList<string> WordBreak(string name, bool capitalizeFirstLetter = true) =>
        WordBreak(name.NotNull().AsSpan(), capitalizeFirstLetter);

    public static string WordBreakToString(string name, bool capitalizeFirstLetter = true) =>
        string.Join(' ', WordBreak(name.NotNull().AsSpan(), capitalizeFirstLetter));

    public static IReadOnlyList<string> WordBreak(ReadOnlySpan<char> name, bool capitalizeFirstLetter)
    {
        var words = new List<string>();
        int start = -1;

        for (int i = 0; i < name.Length; i++)
        {
            char current = name[i];

            if (!char.IsLetterOrDigit(current))
            {
                if (start >= 0) words.Add(CreateWord(name[start..i], capitalizeFirstLetter));
                start = -1;
                continue;
            }

            if (start < 0)
            {
                start = i;
                continue;
            }

            if (IsWordBoundary(name, i))
            {
                words.Add(CreateWord(name[start..i], capitalizeFirstLetter));
                start = i;
            }
        }

        if (start >= 0) words.Add(CreateWord(name[start..], capitalizeFirstLetter));

        return words;
    }

    private static bool IsWordBoundary(ReadOnlySpan<char> name, int index)
    {
        char current = name[index];
        if (!char.IsUpper(current)) return false;

        char previous = name[index - 1];
        if (char.IsLower(previous) || char.IsDigit(previous)) return true;

        // End of an acronym, e.g. the "P" in "HTMLParser"
        return char.IsUpper(previous) && index + 1 < name.Length && char.IsLower(name[index + 1]);
    }

    private static string CreateWord(ReadOnlySpan<char> word, bool capitalizeFirstLetter)
    {
        if (!capitalizeFirstLetter || !char.IsLower(word[0])) return word.ToString();

        Span<char> buffer = word.Length <= StackAllocThreshold ? stackalloc char[word.Length] : new char[word.Length];
        word.CopyTo(buffer);
        buffer[0] = char.ToUpperInvariant(buffer[0]);
        return buffer.ToString();
    }
}
