using Toolbox.Data;

namespace Toolbox.Store;

public interface IFileStoreFactory
{
    IFileStore Create(string name);
}