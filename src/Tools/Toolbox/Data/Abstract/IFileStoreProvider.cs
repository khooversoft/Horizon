namespace Toolbox.Data;

/// <summary>
/// Root (backing) file store. Registered separately from <see cref="IFileStore"/> so composed stores
/// (cache, namespace, ...) can layer on top of it without resolving themselves.
/// </summary>
public interface IFileStoreProvider : IFileStore
{
}
