using Microsoft.Extensions.DependencyInjection;
using Toolbox.Data;

namespace CivillyInsane.sdk.Application;

public static class StoreConfig
{
    public const string ProductStoreName = "productStore";
}


public static class StoreConfigTool
{
    public static IFileStore GetStore(this IServiceProvider services, string storeName)
    {
        var store = services.GetKeyedService<IFileStore>(storeName);
        if (store is null) throw new InvalidOperationException($"File store '{storeName}' not found.");

        return store;
    }
}
