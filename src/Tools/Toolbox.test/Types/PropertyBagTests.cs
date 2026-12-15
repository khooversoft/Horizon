using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Types;

public class PropertyBagTests
{
    [Fact]
    public void Empty_NonGeneric()
    {
        var bag = new PropertyMap();

        bag.Count.Be(0);
        bag.ToArray().Length.Be(0);
        bag.ContainsKey("x").BeFalse();
        bag.TryGetValue("a", out var value).BeFalse();
        (value is null).BeTrue();
        bag.TryRemove("b", out var value2).BeFalse();
        (value2 is null).BeTrue();
        bag.Remove("9").BeFalse();
        Verify.Throws<KeyNotFoundException>(() => _ = bag["missing"]);
    }

    [Fact]
    public void NonGenericConstructor_WithPropertiesAndComparer_Works()
    {
        var source = new Dictionary<string, object?>
        {
            ["Key"] = 1,
            ["Null"] = null,
        };

        var bag = new PropertyMap(source, StringComparer.OrdinalIgnoreCase);

        bag.Count.Be(2);
        bag.ContainsKey("KEY").BeTrue();
        (bag["key"]?.Equals(1) == true).BeTrue();
        (bag["NULL"] is null).BeTrue();

        source["Key"] = 99;
        (bag["key"]?.Equals(1) == true).BeTrue();
    }

    [Fact]
    public void NonGenericConstructor_WithNullProperties_Throws()
    {
        Verify.Throws<ArgumentException>(() => new PropertyMap((IDictionary<string, object?>)null!));
    }

    [Fact]
    public void OperatorPlus_NonGeneric_AddsOrUpdatesValue_AndReturnsSameBag()
    {
        var bag = new PropertyMap();

        var result = bag + ("k", (object?)42);
        _ = bag + ("k", "text");

        ReferenceEquals(result, bag).BeTrue();
        (bag["k"]?.Equals("text") == true).BeTrue();
    }

    [Fact]
    public void OperatorPlus_NonGenericBag_MergesAndReturnsNonGenericLeftBag()
    {
        var left = new PropertyMap(StringComparer.OrdinalIgnoreCase).Add("Key", 1).Add("retained", 2);
        var right = new PropertyMap().Add("KEY", 3).Add("added", "value");

        PropertyMap result = left + right;

        ReferenceEquals(result, left).BeTrue();
        left.Count.Be(3);
        left.Get<int>("key").Be(3);
        left.Get<int>("retained").Be(2);
        left.Get<string>("added").Be("value");
        right.Count.Be(2);
        right.Get<int>("KEY").Be(3);
    }

    [Fact]
    public void OperatorPlus_TypedBag_MergesAndReturnsNonGenericLeftBag()
    {
        var left = new PropertyMap(StringComparer.OrdinalIgnoreCase).Add("Key", 1).Add("retained", 2);
        var right = new PropertyMap<string?> { ["KEY"] = "updated", ["added"] = null };

        PropertyMap result = left + right;

        ReferenceEquals(result, left).BeTrue();
        left.Count.Be(3);
        left.Get<string>("key").Be("updated");
        left.Get<int>("retained").Be(2);
        (left["added"] is null).BeTrue();
        right.Count.Be(2);
        right["KEY"].Be("updated");
    }

    [Fact]
    public void Add_ByTypeAndByKey_AddsValues_AndReturnsSameBag()
    {
        var bag = new PropertyMap();

        var result1 = bag.Add(10);
        var result2 = bag.Add("name", "abc");

        ReferenceEquals(result1, bag).BeTrue();
        ReferenceEquals(result2, bag).BeTrue();
        (bag["Int32"]?.Equals(10) == true).BeTrue();
        (bag["name"]?.Equals("abc") == true).BeTrue();
    }

    [Fact]
    public void Get_ByTypeAndByKey_ReturnsTypedValues()
    {
        var bag = new PropertyMap()
            .Add(10)
            .Add("name", "abc");

        bag.Get<int>().Be(10);
        bag.Get<string>("name").Be("abc");
    }

    [Fact]
    public void Get_MissingOrWrongType_Throws()
    {
        var bag = new PropertyMap().Add("name", "abc");

        Verify.Throws<KeyNotFoundException>(() => bag.Get<int>());
        Verify.Throws<KeyNotFoundException>(() => bag.Get<int>("name"));
        Verify.Throws<KeyNotFoundException>(() => bag.Get<string>("missing"));
    }

    [Fact]
    public void TryGetValue_ByType_ReturnsExpectedState()
    {
        var bag = new PropertyMap().Add(10);

        bag.TryGetValue<int>(out var intValue).BeTrue();
        intValue.Be(10);

        bag.TryGetValue<Guid>(out var guidValue).BeFalse();
        (guidValue == default).BeTrue();
    }

    [Fact]
    public void Verify_WithPredicate_SupportsStructAndReferenceValues()
    {
        var key = new TestKey("batch-1");
        var bag = new PropertyMap().Add(key).Add("value");

        bag.Verify<TestKey>(value => value.Value == "batch-1").Be(key);
        bag.Verify<string>(value => value == "value").Be("value");
    }

    [Fact]
    public void Verify_WithPredicate_RejectsFailedPredicate()
    {
        var bag = new PropertyMap().Add(new TestKey("batch-1"));

        Verify.Throws<ArgumentException>(() => bag.Verify<TestKey>(value => value.Value == "other"));
    }

    [Fact]
    public void Verify_WithPredicate_RejectsMissingNullOrWrongTypeWithoutCallingPredicate()
    {
        var bag = new PropertyMap();
        var called = false;
        bool Predicate(TestKey value)
        {
            called = true;
            return true;
        }

        Verify.Throws<ArgumentException>(() => bag.Verify<TestKey>(Predicate));
        bag[nameof(TestKey)] = null;
        Verify.Throws<ArgumentException>(() => bag.Verify<TestKey>(Predicate));
        bag[nameof(TestKey)] = "wrong type";
        Verify.Throws<ArgumentException>(() => bag.Verify<TestKey>(Predicate));
        called.BeFalse();
    }

    private readonly record struct TestKey(string Value);
}
