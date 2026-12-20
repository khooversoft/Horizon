using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class VerifyTests
{
    [Fact]
    public void NotNullReturnsSubject()
    {
        string value = "abc";
        value.NotNull().Be("abc");
    }

    [Fact]
    public void NotNullThrowsWithParamNameAndMessage()
    {
        string? value = null;

        var ex = Assert.Throws<ArgumentNullException>(() => value.NotNull());
        ex.ParamName.Be("value");
        ex.Message.StartsWith("value is Null").BeTrue();

        ex = Assert.Throws<ArgumentNullException>(() => value.NotNull("custom"));
        ex.ParamName.Be("value");
        ex.Message.StartsWith("custom").BeTrue();
    }

    [Fact]
    public void NotNullRejectsDefaultValueType()
    {
        Assert.Throws<ArgumentNullException>(() => Guid.Empty.NotNull());
        Guid id = Guid.NewGuid();
        (id.NotNull() == id).BeTrue();
    }

    [Fact]
    public void BeNullReturnsNull()
    {
        string? value = null;
        value.BeNull().BeNull();

        int? number = null;
        number.BeNull();
    }

    [Fact]
    public void BeNullThrowsArgumentExceptionWhenNotNull()
    {
        string? value = "abc";

        var ex = Assert.Throws<ArgumentException>(() => value.BeNull());
        ex.ParamName.Be("value");
        ex.Message.StartsWith("value not Null").BeTrue();

        int? number = 5;
        Assert.Throws<ArgumentException>(() => number.BeNull());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NotEmptyThrowsForNullEmptyOrWhitespace(string? value)
    {
        var ex = Assert.Throws<ArgumentNullException>(() => value.NotEmpty());
        ex.ParamName.Be("value");
        ex.Message.StartsWith("value is Empty or null").BeTrue();
    }

    [Fact]
    public void NotEmptyReturnsSubject()
    {
        string? value = "abc";
        value.NotEmpty().Be("abc");
    }

    [Fact]
    public void ThrowsPassesOnExpectedOrDerivedException()
    {
        Verify.Throws<ArgumentException>(() => throw new ArgumentException());
        Verify.Throws<ArgumentException>(() => throw new ArgumentNullException());
    }

    [Fact]
    public void ThrowsFailsWhenNothingThrown()
    {
        var ex = Assert.Throws<ArgumentException>(() => Verify.Throws<InvalidOperationException>(() => { }, "reason"));
        ex.Message.Contains("Should throw ex=InvalidOperationException").BeTrue();
        ex.Message.Contains("because=reason").BeTrue();
    }

    [Fact]
    public void ThrowsReportsUnexpectedException()
    {
        var inner = new FormatException("bad format");

        var ex = Assert.Throws<InvalidOperationException>(() => Verify.Throws<KeyNotFoundException>(() => throw inner, "reason"));
        ex.InnerException.NotNull();
        (ex.InnerException == inner).BeTrue();
        ex.Message.Contains("Expected ex=KeyNotFoundException").BeTrue();
        ex.Message.Contains("actual ex=FormatException").BeTrue();
        ex.Message.Contains("because=reason").BeTrue();
    }

    [Fact]
    public void ThrowsRejectsNullAction()
    {
        Assert.Throws<ArgumentNullException>(() => Verify.Throws<Exception>(null!));
    }

    [Fact]
    public async Task ThrowsAsyncPassesOnExpectedException()
    {
        await Verify.ThrowsAsync<KeyNotFoundException>(async () =>
        {
            await Task.Yield();
            throw new KeyNotFoundException();
        });
    }

    [Fact]
    public async Task ThrowsAsyncFailsWhenNothingThrown()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => Verify.ThrowsAsync<KeyNotFoundException>(() => Task.CompletedTask));
        ex.Message.Contains("Should throw ex=KeyNotFoundException").BeTrue();
    }

    [Fact]
    public async Task ThrowsAsyncReportsUnexpectedException()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Verify.ThrowsAsync<KeyNotFoundException>(() => throw new FormatException()));
        (ex.InnerException is FormatException).BeTrue();
        ex.Message.Contains("actual ex=FormatException").BeTrue();
    }

    [Fact]
    public async Task ThrowsAsyncRejectsNullAction()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Verify.ThrowsAsync<Exception>(null!));
    }
}
