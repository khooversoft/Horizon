using Microsoft.Extensions.DependencyInjection;
using Toolbox.Data;
using Toolbox.Store;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Store;

public class FileStoreProviderTests
{
    private const string _storeName = "test-store";

    [Fact]
    public async Task AddFileStore_WithInMemoryProvider_ShouldResolveComposedStoreWithoutCycle()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddKeyedSingleton(_storeName, new DatalakeOption { BasePath = "root" });
        services.AddInMemoryFileStore(_storeName);
        services.AddFileStore(_storeName, s => s.UseCurrent().WithCache().WithNamespace("ns"));

        using var sp = services.BuildServiceProvider();

        var provider = sp.GetRequiredKeyedService<IFileStoreProvider>(_storeName);
        provider.GetType().Be(typeof(InMemoryFileStore));

        var store = sp.GetStore(_storeName);
        store.GetType().Be(typeof(FileStoreNamespace));

        (await store.Add("file.txt", "data".ToDataETag())).BeOk();
        (await provider.Exists("ns/file.txt")).BeOk();
    }

    [Fact]
    public void AddFileStore_RegisteredBeforeProvider_ShouldStillResolveComposedStore()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFileStore(_storeName, s => s.WithNamespace("ns"));
        services.AddInMemoryFileStore(_storeName);

        using var sp = services.BuildServiceProvider();

        sp.GetStore(_storeName).GetType().Be(typeof(FileStoreNamespace));
    }

    [Fact]
    public void AddInMemoryFileStore_WithoutAddFileStore_ShouldResolveProviderAsFileStore()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInMemoryFileStore(_storeName);

        using var sp = services.BuildServiceProvider();

        var store = sp.GetStore(_storeName);
        store.GetType().Be(typeof(InMemoryFileStore));
        ReferenceEquals(store, sp.GetRequiredKeyedService<IFileStoreProvider>(_storeName)).BeTrue();
    }

    [Fact]
    public void AddInMemoryStore_ShouldShareInstanceBetweenProviderAndFileStore()
    {
        var services = new ServiceCollection();
        services.AddInMemoryStore();

        using var sp = services.BuildServiceProvider();

        ReferenceEquals(sp.GetRequiredService<IFileStore>(), sp.GetRequiredService<IFileStoreProvider>()).BeTrue();
    }
}
