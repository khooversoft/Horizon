using Microsoft.Extensions.DependencyInjection;
using Toolbox;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;

namespace HorizonHub.Components.Stores;

public class FileStoreContext
{
    private readonly Lock _lock = new();

    public FileStoreContext(IFileStore fileStore, string storeName, string storeFriendlyName, string userEmail)
    {
        FileStore = fileStore.NotNull();
        StoreName = storeName.NotNull();
        StoreFriendlyName = storeFriendlyName.NotNull();
        UserEmail = userEmail;
    }

    public IFileStore FileStore { get; }
    public string StoreName { get; }
    public string StoreFriendlyName { get; }
    public string UserEmail { get; }
    public string? Path { get; set; }
}

public static class FileStoreContextTool
{
    public static async Task<FileStoreContext> CreateFileStoreContext(this IServiceProvider serviceProvider, string storeName, string storeFriendlyName)
    {
        IFileStore fileStore = serviceProvider.GetStore(storeName);
        IAuthAccess _authAccess = serviceProvider.GetRequiredService<IAuthAccess>();

        var email = (await _authAccess.GetEmail()).NotEmpty("No email");
        var userName = (await _authAccess.GetUserName()).NotEmpty("No user name");

        return new FileStoreContext(fileStore, storeName, storeFriendlyName, email);
    }
}
