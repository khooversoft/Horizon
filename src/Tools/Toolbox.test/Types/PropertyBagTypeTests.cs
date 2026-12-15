using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Types;

public class PropertyBagTypeTests
{
    [Fact]
    public void Empty_Typed()
    {
        var bag = new PropertyMap<int>();

        bag.Count.Be(0);
        bag.ToArray().Length.Be(0);
        bag.ContainsKey("x").BeFalse();
        bag.TryGetValue("a", out var value).BeFalse();
        (value == 0).BeTrue();
        bag.TryRemove("b", out var value2).BeFalse();
        (value2 == 0).BeTrue();
        bag.Remove("9").BeFalse();
        Verify.Throws<KeyNotFoundException>(() => _ = bag["missing"]);
    }

    [Fact]
    public void Constructor_WithDictionary_CopiesValues()
    {
        var source = new Dictionary<string, string?>
        {
            ["k1"] = "v1",
            ["k2"] = null,
        };

        var bag = new PropertyMap<string?>(source);

        bag.Count.Be(2);
        (bag["k1"] == "v1").BeTrue();
        (bag["k2"] is null).BeTrue();

        source["k1"] = "changed";
        (bag["k1"] == "v1").BeTrue();
    }

    [Fact]
    public void Constructor_WithNullProperties_Throws()
    {
        Verify.Throws<ArgumentException>(() => new PropertyMap<string>((IEnumerable<KeyValuePair<string, string>>)null!));
    }

    [Fact]
    public void Constructor_WithComparer_UsesComparer()
    {
        var bag = new PropertyMap<int>(StringComparer.OrdinalIgnoreCase);

        bag["Key"] = 10;

        bag.ContainsKey("KEY").BeTrue();
        bag.TryGetValue("key", out var value).BeTrue();
        (value == 10).BeTrue();
    }

    [Fact]
    public void Constructor_WithEnumerable_UsesComparer()
    {
        IEnumerable<KeyValuePair<string, string?>> source =
        [
            new("Abc", "one"),
        ];

        var bag = new PropertyMap<string?>(source, StringComparer.OrdinalIgnoreCase);

        bag.ContainsKey("ABC").BeTrue();
        (bag["abc"] == "one").BeTrue();
    }

    [Fact]
    public void Indexer_SetGet_AndRemove_Works()
    {
        var bag = new PropertyMap<string?>();

        bag["a"] = "1";
        bag["a"] = "2";

        bag.Count.Be(1);
        (bag["a"] == "2").BeTrue();

        bag.Remove("a").BeTrue();
        bag.ContainsKey("a").BeFalse();
        Verify.Throws<KeyNotFoundException>(() => _ = bag["a"]);
    }

    [Fact]
    public void TryAdd_Works()
    {
        var bag = new PropertyMap<int>();

        bag.TryAdd("a", 1).BeTrue();
        bag.TryAdd("a", 2).BeFalse();

        (bag["a"] == 1).BeTrue();
    }

    [Fact]
    public void GetOrAdd_AddsAndReturnsExisting()
    {
        var bag = new PropertyMap<string?>();

        var first = bag.GetOrAdd("a", _ => "v1");

        bool called = false;
        var second = bag.GetOrAdd("a", _ =>
        {
            called = true;
            return "v2";
        });

        (first == "v1").BeTrue();
        (second == "v1").BeTrue();
        called.BeFalse();
    }

    [Fact]
    public void AddOrUpdate_AddsThenUpdates()
    {
        var bag = new PropertyMap<int>();

        var first = bag.AddOrUpdate("k", _ => 2, (_, existing) => existing + 100);
        var second = bag.AddOrUpdate("k", _ => 2, (_, existing) => existing + 3);

        (first == 2).BeTrue();
        (second == 5).BeTrue();
        (bag["k"] == 5).BeTrue();
    }

    [Fact]
    public void TryRemove_ReturnsValue_WhenFound()
    {
        var bag = new PropertyMap<string?>();
        bag["a"] = "x";

        bag.TryRemove("a", out var value).BeTrue();
        (value == "x").BeTrue();
        bag.ContainsKey("a").BeFalse();
    }

    [Fact]
    public void Clear_RemovesAllValues()
    {
        var bag = new PropertyMap<int>();
        bag["a"] = 1;
        bag["b"] = 2;

        bag.Clear();

        bag.Count.Be(0);
        bag.ToArray().Length.Be(0);
    }

    [Fact]
    public void OperatorPlus_AddsOrUpdatesValue_AndReturnsSameBag()
    {
        var bag = new PropertyMap<int>();

        var result = bag + ("k", 42);
        _ = bag + ("k", 50);

        ReferenceEquals(result, bag).BeTrue();
        (bag["k"] == 50).BeTrue();
    }

    [Fact]
    public void OperatorPlus_Bag_MergesIntoLeftUsingItsComparer()
    {
        var left = new PropertyMap<string?>(StringComparer.OrdinalIgnoreCase);
        left["Key"] = "old";
        left["retained"] = "keep";
        var right = new PropertyMap<string?>();
        right["KEY"] = null;
        right["added"] = "new";

        var result = left + right;

        ReferenceEquals(result, left).BeTrue();
        left.Count.Be(3);
        left.ContainsKey("key").BeTrue();
        (left["key"] is null).BeTrue();
        left["retained"].Be("keep");
        left["added"].Be("new");
        right.Count.Be(2);
        right.ContainsKey("KEY").BeTrue();
        right["added"].Be("new");
    }

    [Fact]
    public void OperatorPlus_Bag_SupportsEmptyAndSelfMerge()
    {
        var bag = new PropertyMap<int>();
        bag["key"] = 42;

        ReferenceEquals(bag + new PropertyMap<int>(), bag).BeTrue();
        ReferenceEquals(bag + bag, bag).BeTrue();
        bag.Count.Be(1);
        bag["key"].Be(42);
    }

    [Fact]
    public void OperatorPlus_Bag_RejectsNullOperands()
    {
        var bag = new PropertyMap<int>();

        Verify.Throws<ArgumentException>(() => _ = bag + (PropertyMap<int>)null!);
        Verify.Throws<ArgumentException>(() => _ = (PropertyMap<int>)null! + bag);
    }

    [Fact]
    public void Enumeration_ReturnsKeyValuePairs()
    {
        var bag = new PropertyMap<string?>();
        bag["a"] = "x";
        bag["b"] = null;

        var values = bag.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);

        values.Count.Be(2);
        (values["a"] == "x").BeTrue();
        (values["b"] is null).BeTrue();
    }

    [Fact]
    public void NullableInt_SupportsNullAndValue()
    {
        var bag = new PropertyMap<int?>();

        bag["a"] = 10;
        bag["b"] = null;

        bag.TryGetValue("a", out var valueA).BeTrue();
        bag.TryGetValue("b", out var valueB).BeTrue();

        (valueA == 10).BeTrue();
        (valueB is null).BeTrue();
        Verify.Throws<KeyNotFoundException>(() => _ = bag["missing"]);
    }

    [Fact]
    public void SerializeDeserialize_WithNullableInt_RoundTrips()
    {
        var bag = new PropertyMap<int?>();
        bag["a"] = 10;
        bag["b"] = null;

        var source = bag.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        string json = source.ToJson();
        Dictionary<string, int?> restored = json.ToObject<Dictionary<string, int?>>().NotNull();

        var copy = new PropertyMap<int?>(restored);

        copy.Count.Be(2);
        (copy["a"] == 10).BeTrue();
        (copy["b"] is null).BeTrue();
    }
}
