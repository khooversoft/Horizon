using Azure.Core;
using Azure.Storage.Blobs;
using Toolbox.Extensions;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.Data;

public record BlobStoreOption
{
    public string Account { get; init; } = null!;
    public string Container { get; init; } = null!;
    public string? BasePath { get; init; }
    public ClientSecretOption Credentials { get; init; } = null!;

    public override string ToString() => $"Account={Account}, Container={Container}, BasePath={BasePath}, Credentials={Credentials}";

    public static IValidator<BlobStoreOption> Validator { get; } = new Validator<BlobStoreOption>()
        .RuleFor(x => x.Account).NotEmpty()
        .RuleFor(x => x.Container).NotEmpty()
        .RuleFor(x => x.Credentials).Validate(ClientSecretOption.Validator)
        .Build();
}

public static class BlobStoreOptionTool
{
    public static Option Validate(this BlobStoreOption subject) => BlobStoreOption.Validator.Validate(subject).ToOptionStatus();

    public static BlobServiceClient CreateBlobServiceClient(this BlobStoreOption subject)
    {
        subject.NotNull();

        var serviceUri = new Uri($"https://{subject.Account}.blob.core.windows.net");
        TokenCredential credential = subject.Credentials.ToTokenCredential();

        return new BlobServiceClient(serviceUri, credential);
    }

    public static string WithBasePath(this BlobStoreOption subject, string? path)
    {
        var result = (subject.BasePath, path) switch
        {
            (string v, null) => v,
            (string v1, string v2) when v2.StartsWith(v1, StringComparison.OrdinalIgnoreCase) => v2,
            (string v1, string v2) => (v1 + "/" + v2)
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Join('/'),
            (null, string v2) => v2
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Join('/'),

            _ => throw new ArgumentException("BasePath and Path is null"),
        };

        return result.ToLowerInvariant();
    }

    public static string RemoveBaseRoot(this BlobStoreOption subject, string path)
    {
        string newPath = path[(subject.BasePath?.Length ?? 0)..];
        if (newPath.StartsWith("/")) newPath = newPath[1..];

        return newPath;
    }
}