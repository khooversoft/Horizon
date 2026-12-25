using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Toolbox.Data;
using Toolbox.Store;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox;

public static class Startup
{
    public static IServiceCollection AddSqlClient<T>(this IServiceCollection services, Action<SqlOption> config)
    {
        config.NotNull();

        var option = new SqlOption();
        config(option);

        services.AddSingleton<ISqlClient<T>>(services => ActivatorUtilities.CreateInstance<SqlClient<T>>(services, option));
        return services;
    }

    public static IServiceCollection AddDatalakeStore(this IServiceCollection services, DatalakeOption datalakeOption)
    {
        datalakeOption.NotNull();
        datalakeOption.Validate().ThrowOnError("Invalid DatalakeOption");

        services.AddSingleton(datalakeOption);
        services.AddSingleton<DatalakeStore>();

        return services;
    }

    public static IServiceCollection AddBlobStore(this IServiceCollection services, BlobStoreOption blobStoreOption)
    {
        blobStoreOption.NotNull();
        blobStoreOption.Validate().ThrowOnError("Invalid BlobStoreOption");

        services.AddSingleton(blobStoreOption);
        services.AddSingleton<BlobStore>();

        return services;
    }

    public static IServiceCollection AddDatalakeFileStore(this IServiceCollection services, string storeName, DatalakeOption datalakeOption)
    {
        services.NotNull();
        storeName.NotEmpty();
        datalakeOption.NotNull().Validate().ThrowOnError();

        services.AddKeyedSingleton(storeName, datalakeOption);

        // Factory registrations let the key flow to dependencies; the container still tracks and disposes the instances returned.
        services.AddKeyedSingleton<DatalakeStore>(storeName, (sp, key) =>
            ActivatorUtilities.CreateInstance<DatalakeStore>(sp, sp.GetRequiredKeyedService<DatalakeOption>(key)));

        services.AddKeyedSingleton<IFileStoreProvider>(storeName, (sp, key) =>
            ActivatorUtilities.CreateInstance<FileStoreDatalake>(sp, sp.GetRequiredKeyedService<DatalakeStore>(key)));

        // Default IFileStore is the raw provider; AddFileStore replaces it with a composed pipeline.
        services.TryAddKeyedSingleton<IFileStore>(storeName, (sp, key) => sp.GetRequiredKeyedService<IFileStoreProvider>(key));

        return services;
    }

    public static IServiceCollection AddFileStore(this IServiceCollection services, string storeName, Action<FileStoreBuilder> factory)
    {
        services.NotNull();
        storeName.NotEmpty();
        factory.NotNull();

        services.RemoveAllKeyed<IFileStore>(storeName);
        services.AddKeyedSingleton<IFileStore>(storeName, (service, _) =>
        {
            // Root is the keyed IFileStoreProvider; the factory may add layers or override the root.
            var builder = new FileStoreBuilder(storeName).UseCurrent();
            factory(builder);
            return builder.Build(service);
        });

        return services;
    }

    public static IServiceCollection AddInMemoryStore(this IServiceCollection services)
    {
        services.TryAddSingleton<InMemoryFileStore>();
        services.AddSingleton<IFileStoreProvider>(sp => sp.GetRequiredService<InMemoryFileStore>());
        services.AddSingleton<IFileStore>(sp => sp.GetRequiredService<InMemoryFileStore>());
        return services;
    }

    public static IServiceCollection AddInMemoryFileStore(this IServiceCollection services, string storeName)
    {
        services.NotNull();
        storeName.NotEmpty();

        services.AddKeyedSingleton<IFileStoreProvider>(storeName, (sp, _) =>
            new InMemoryFileStore(ActivatorUtilities.CreateInstance<MemoryStore>(sp)));

        // Default IFileStore is the raw provider; AddFileStore replaces it with a composed pipeline.
        services.TryAddKeyedSingleton<IFileStore>(storeName, (sp, key) => sp.GetRequiredKeyedService<IFileStoreProvider>(key));

        return services;
    }

    public static IFileStore GetStore(this IServiceProvider services, string storeName)
    {
        var store = services.GetKeyedService<IFileStore>(storeName);
        if (store is null) throw new InvalidOperationException($"File store '{storeName}' not found.");

        return store;
    }
}
