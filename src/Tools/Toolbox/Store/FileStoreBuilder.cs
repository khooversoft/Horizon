using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Toolbox.Data;
using Toolbox.Tools;

namespace Toolbox.Store;

public sealed class FileStoreBuilder
{
    private IFileStore? _build;
    private readonly List<Func<IServiceProvider, IFileStore, IFileStore>> _layers = new();
    private Func<IServiceProvider, IFileStore> _root = null!;

    public FileStoreBuilder(string? name = null)
    {
        _root = sp => throw new InvalidOperationException($"Root file store not configured for {name}");
        Name = name;
    }

    public string? Name { get; }

    public FileStoreBuilder UseRoot(Func<IServiceProvider, IFileStore> root) { _root = root; return this; }
    public FileStoreBuilder Use(Func<IServiceProvider, IFileStore, IFileStore> layer) { _layers.Add(layer); return this; }

    public IFileStore Build(IServiceProvider sp)
    {
        sp.NotNull();

        if (_build is not null) return _build;

        _build = _layers.Aggregate(_root(sp), (inner, layer) => layer(sp, inner));
        return _build;
    }
}


public static class FileStoreBuilderTool
{
    // Resolves the keyed root provider, not the keyed IFileStore, which is the store being built (avoids a circular dependency).
    public static FileStoreBuilder UseCurrent(this FileStoreBuilder b) =>
        b.UseRoot(sp => sp.GetRequiredKeyedService<IFileStoreProvider>(b.Name.NotEmpty()));

    public static FileStoreBuilder WithCache(this FileStoreBuilder b) =>
        b.Use((sp, inner) =>
        {
            var option = (b.Name is null ? null : sp.GetKeyedService<DatalakeOption>(b.Name)) ?? sp.GetRequiredService<DatalakeOption>();
            return ActivatorUtilities.CreateInstance<FileStoreCache>(sp, inner, option);
        });

    public static FileStoreBuilder WithNamespace(this FileStoreBuilder b, string ns) =>
        b.Use((sp, inner) => ActivatorUtilities.CreateInstance<FileStoreNamespace>(sp, ns, inner));
}