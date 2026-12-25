using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class FinalizeScopeTests
{
    [Fact]
    public void DisposeRunsFinalizeOnce()
    {
        int finalized = 0;
        int cancelled = 0;
        var scope = new FinalizeScope(() => finalized++, () => cancelled++);

        scope.IsCompleted.BeFalse();
        scope.Dispose();
        scope.Dispose();
        scope.Cancel();

        scope.IsCompleted.BeTrue();
        finalized.Be(1);
        cancelled.Be(0);
    }

    [Fact]
    public void CancelRunsCancelAndSuppressesFinalize()
    {
        int finalized = 0;
        int cancelled = 0;
        var scope = new FinalizeScope(() => finalized++, () => cancelled++);

        scope.Cancel();
        scope.Dispose();

        finalized.Be(0);
        cancelled.Be(1);

        var noCancel = new FinalizeScope(() => finalized++);
        noCancel.Cancel();
        noCancel.Dispose();
        noCancel.IsCompleted.BeTrue();
        finalized.Be(0);
    }

    [Fact]
    public void GenericScopePassesValue()
    {
        string? finalized = null;
        string? cancelled = null;

        using (var scope = new FinalizeScope<string>("v1", x => finalized = x, x => cancelled = x))
        {
            scope.Value.Be("v1");
            string value = scope;
            value.Be("v1");
        }

        finalized.Be("v1");
        cancelled.BeNull();

        var cancelScope = new FinalizeScope<string>("v2", x => finalized = x, x => cancelled = x);
        cancelScope.Cancel();
        cancelScope.Dispose();
        cancelled.Be("v2");
        finalized.Be("v1");
    }

    [Fact]
    public async Task ConcurrentCancelAndDisposeRunsExactlyOneAction()
    {
        for (int i = 0; i < 1000; i++)
        {
            int count = 0;
            var scope = new FinalizeScope(() => Interlocked.Increment(ref count), () => Interlocked.Increment(ref count));

            await Task.WhenAll(Task.Run(scope.Dispose), Task.Run(scope.Cancel));

            count.Be(1);
        }
    }
}
