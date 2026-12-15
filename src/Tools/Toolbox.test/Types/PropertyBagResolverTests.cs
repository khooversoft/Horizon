using System.Globalization;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Types;

public class PropertyBagResolverTests
{
    [Fact]
    public void Resolve_ReplacesKnownTokensAndPreservesUnknownTokens()
    {
        var bag = new PropertyMap()
            .Add("name", "report")
            .Add("date", new DateTime(2026, 11, 25))
            .Add("count", 12);

        bag.Resolve("{name}-{date:yyyyMMdd}-{count}; {missing}; {missing:000}")
            .Be("report-20261125-12; {missing}; {missing:000}");
    }

    [Fact]
    public void Resolve_UsesThePropertyBagComparer()
    {
        var bag = new PropertyMap(StringComparer.OrdinalIgnoreCase).Add("Name", "value");

        bag.Resolve("{name}").Be("value");
    }

    [Fact]
    public void Resolve_ReplacesNullWithEmptyString()
    {
        var bag = new PropertyMap
        {
            ["value"] = null,
        };

        bag.Resolve("before{value}after").Be("beforeafter");
    }

    [Fact]
    public void Resolve_UnescapesOpeningBracesWithoutResolvingEscapedTokens()
    {
        var bag = new PropertyMap().Add("name", "value");

        bag.Resolve("{{name} {name} {{").Be("{name} value {");
    }

    [Fact]
    public void Resolve_LeavesMalformedTokensUnchanged()
    {
        var bag = new PropertyMap().Add("name", "value");

        bag.Resolve("{name {name: {name::}").Be("{name {name: value");
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain text")]
    [InlineData("}")]
    public void Resolve_LeavesTextWithoutTokensUnchanged(string value)
    {
        new PropertyMap().Resolve(value).Be(value);
    }

    [Fact]
    public void Resolve_WorksForTypedPropertyBags()
    {
        var bag = new PropertyMap<int>
        {
            ["number"] = 42,
        };

        bag.Resolve("{number:000}").Be("042");
    }

    [Fact]
    public void Resolve_RejectsNullArguments()
    {
        PropertyMap<object?> bag = null!;

        Verify.Throws<ArgumentNullException>(() => bag.Resolve("{value}"));
        Verify.Throws<ArgumentNullException>(() => new PropertyMap().Resolve(null!));
    }

    [Fact]
    public void Resolve_UsesInvariantCultureForFormatting()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var bag = new PropertyMap().Add("amount", 1234.5m);

            bag.Resolve("{amount:0.00}").Be("1234.50");
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public void Resolve_PassesEmptyFormatAndInvariantCultureToFormattableValues()
    {
        var value = new RecordingFormattable("formatted");
        var bag = new PropertyMap().Add("value", value);

        bag.Resolve("{value:}").Be("formatted");
        value.Format.Be(string.Empty);
        value.FormatProvider.Be(CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Resolve_ReplacesNullFormattingResultsWithEmptyString()
    {
        var bag = new PropertyMap()
            .Add("formattable", new RecordingFormattable(null))
            .Add("plain", new NullStringValue());

        bag.Resolve("before{formattable:format}-{plain}after").Be("before-after");
    }

    [Fact]
    public async Task Resolve_SupportsConcurrentReadsAndUpdates()
    {
        const int readerCount = 16;
        const int iterations = 1000;
        var bag = new PropertyMap().Add("value", "A");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task writer = Task.Run(async () =>
        {
            await start.Task;
            for (var index = 0; index < iterations; index++) bag["value"] = index % 2 == 0 ? "A" : "B";
        });

        Task<bool>[] readers = Enumerable.Range(0, readerCount)
            .Select(_ => Task.Run(async () =>
            {
                await start.Task;
                return Enumerable.Range(0, iterations)
                    .All(_ => bag.Resolve("{value}") is "A" or "B");
            }))
            .ToArray();

        start.SetResult();
        bool[] results = await Task.WhenAll(readers);
        await writer.WaitAsync(TimeSpan.FromSeconds(10));

        results.All(result => result).BeTrue();
    }

    private sealed class RecordingFormattable(string? result) : IFormattable
    {
        public string? Format { get; private set; }
        public IFormatProvider? FormatProvider { get; private set; }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            Format = format;
            FormatProvider = formatProvider;
            return result!;
        }
    }

    private sealed class NullStringValue
    {
        public override string ToString() => null!;
    }
}
