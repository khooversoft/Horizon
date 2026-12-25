using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Toolbox.Data;
using Toolbox.test.Application;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Data;

public class BlobStoreTests
{
    private ITestOutputHelper _outputHelper;

    public BlobStoreTests(ITestOutputHelper outputHelper) => _outputHelper = outputHelper;

    private async Task<IHost> BuildService([CallerMemberName] string function = "")
    {
        string basePath = nameof(BlobStoreTests) + "/" + function;
        var option = TestApplication.ReadOption(basePath);

        var host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                services.AddLogging(c => c.AddLambda(_outputHelper.WriteLine).AddDebug().AddFilter(_ => true));
                services.AddBlobStore(option.BlobStore);
            })
            .Build();

        // Clear the store before running tests, this includes any locked files
        BlobStore store = host.Services.GetRequiredService<BlobStore>();
        await store.SearchDelete(basePath);
        (await store.Search($"{basePath}/**")).Count().Be(0);
        return host;
    }

    private static readonly byte[] _pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52];

    private static DataETag CreateImage(int seed) => new DataETag([.. _pngBytes, (byte)seed]);

    private static async Task SeedImages(BlobStore store, params string[] paths)
    {
        for (int i = 0; i < paths.Length; i++)
        {
            (await store.Upsert(paths[i], CreateImage(i))).BeOk();
        }
    }

    private static string[] SortedPaths(IReadOnlyList<BlobInfo> results) => results.Select(x => x.Path).OrderBy(x => x, StringComparer.Ordinal).ToArray();

    // ---------------------------------------------------------------- Upsert / Get

    [Fact]
    public async Task Upsert_ThenGet_ShouldRoundTripDataAndETag()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/logo.png";
        DataETag image = CreateImage(1);

        string etag = (await store.Upsert(path, image)).BeOk().Return().NotEmpty();

        DataETag read = (await store.Get(path)).BeOk().Return();
        read.Data.SequenceEqual(image.Data).BeTrue();
        read.ETag.Be(etag);
    }

    [Fact]
    public async Task Upsert_ExistingPath_ShouldOverwriteAndChangeETag()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/banner.jpg";
        string etag1 = (await store.Upsert(path, CreateImage(1))).BeOk().Return();
        string etag2 = (await store.Upsert(path, CreateImage(2))).BeOk().Return();
        (etag1 != etag2).BeTrue();

        DataETag read = (await store.Get(path)).BeOk().Return();
        read.Data.SequenceEqual(CreateImage(2).Data).BeTrue();
        read.ETag.Be(etag2);

        (await store.Search("**/*")).Count.Be(1);
    }

    [Fact]
    public async Task Upsert_WithMatchingETag_ShouldSucceed()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/etag.png";
        string etag = (await store.Upsert(path, CreateImage(1))).BeOk().Return();

        var update = new DataETag(CreateImage(2).Data, etag);
        string newETag = (await store.Upsert(path, update)).BeOk().Return();
        (newETag != etag).BeTrue();

        (await store.Get(path)).BeOk().Return().Data.SequenceEqual(CreateImage(2).Data).BeTrue();
    }

    [Fact]
    public async Task Upsert_WithStaleETag_ShouldReturnConflictAndNotOverwrite()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/stale.png";
        string staleETag = (await store.Upsert(path, CreateImage(1))).BeOk().Return();
        (await store.Upsert(path, CreateImage(2))).BeOk();

        (await store.Upsert(path, new DataETag(CreateImage(3).Data, staleETag))).BeConflict();

        (await store.Get(path)).BeOk().Return().Data.SequenceEqual(CreateImage(2).Data).BeTrue();
    }

    [Fact]
    public async Task Upsert_EmptyData_ShouldThrow()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await Assert.ThrowsAnyAsync<Exception>(() => store.Upsert("images/empty.png", new DataETag(Array.Empty<byte>())));
        (await store.Exists("images/empty.png")).BeFalse();
    }

    [Fact]
    public async Task Upsert_NegativeMaxAge_ShouldThrow()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        var option = new UpsertOption { MaxAge = TimeSpan.FromSeconds(-1) };
        await Assert.ThrowsAnyAsync<Exception>(() => store.Upsert("images/negative.png", CreateImage(1), option));
    }

    [Fact]
    public async Task Upsert_DefaultOption_ShouldInferImageContentTypeAndCacheControl()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (string Path, string ContentType)[] cases =
        [
            ("images/a.png", "image/png"),
            ("images/b.jpg", "image/jpeg"),
            ("images/c.jpeg", "image/jpeg"),
            ("images/d.gif", "image/gif"),
            ("images/e.webp", "image/webp"),
            ("images/f.svg", "image/svg+xml"),
            ("images/g.ico", "image/x-icon"),
            ("images/h.unknown", "application/octet-stream"),
            ("images/noextension", "application/octet-stream"),
        ];

        foreach (var item in cases)
        {
            (await store.Upsert(item.Path, CreateImage(1))).BeOk();

            BlobInfo info = (await store.GetInfo(item.Path)).BeOk().Return();
            info.ContentType.Be(item.ContentType);
            info.CacheControl.Be("public, max-age=3600");
        }
    }

    [Fact]
    public async Task Upsert_CustomOption_ShouldSetContentTypeAndCacheControl()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        var option = new UpsertOption
        {
            ContentType = "image/avif",
            MaxAge = TimeSpan.FromDays(365),
            IsPublic = false,
            IsImmutable = true,
        };

        (await store.Upsert("images/custom.bin", CreateImage(1), option)).BeOk();

        BlobInfo info = (await store.GetInfo("images/custom.bin")).BeOk().Return();
        info.ContentType.Be("image/avif");
        info.CacheControl.Be("private, max-age=31536000, immutable");
    }

    [Fact]
    public async Task Upsert_MixedCasePath_ShouldNormalizeToLowerCase()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (await store.Upsert("Images/Logo.PNG", CreateImage(1))).BeOk();

        (await store.Exists("images/logo.png")).BeTrue();
        (await store.Get("IMAGES/LOGO.png")).BeOk();
        (await store.GetInfo("Images/Logo.PNG")).BeOk().Return().ContentType.Be("image/png");

        var results = await store.Search("**/*");
        results.Count.Be(1);
        results[0].Path.Be("images/logo.png");
    }

    [Fact]
    public async Task Get_NonExistingPath_ShouldReturnNotFound()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (await store.Get("images/missing.png")).BeNotFound();
    }

    // ---------------------------------------------------------------- Delete / Exists

    [Fact]
    public async Task Delete_ExistingPath_ShouldRemoveBlob()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/delete.png";
        (await store.Upsert(path, CreateImage(1))).BeOk();
        (await store.Exists(path)).BeTrue();

        (await store.Delete(path)).BeOk();

        (await store.Exists(path)).BeFalse();
        (await store.Get(path)).BeNotFound();
        (await store.Delete(path)).BeNotFound();
    }

    [Fact]
    public async Task Delete_NonExistingPath_ShouldReturnNotFound()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (await store.Delete("images/missing.png")).BeNotFound();
    }

    [Fact]
    public async Task Delete_ShouldOnlyRemoveExactPath()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, "images/a.png", "images/ab.png", "images/a.png.bak");

        (await store.Delete("images/a.png")).BeOk();
        (await store.Delete("images/*.png")).BeNotFound();

        SortedPaths(await store.Search("**/*")).SequenceEqual(["images/a.png.bak", "images/ab.png"]).BeTrue();
    }

    [Fact]
    public async Task Exists_ShouldReflectBlobState()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/exists.png";
        (await store.Exists(path)).BeFalse();

        (await store.Upsert(path, CreateImage(1))).BeOk();
        (await store.Exists(path)).BeTrue();
        (await store.Exists("images")).BeFalse();
    }

    // ---------------------------------------------------------------- GetImageUrl / GetInfo

    [Fact]
    public async Task GetImageUrl_ExistingPath_ShouldReturnBlobUrl()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();
        BlobStoreOption option = host.Services.GetRequiredService<BlobStoreOption>();

        string path = "images/products/hero.png";
        (await store.Upsert(path, CreateImage(1))).BeOk();

        string url = (await store.GetImageUrl(path)).BeOk().Return();

        string expected = $"https://{option.Account}.blob.core.windows.net/{option.Container}/{option.WithBasePath(path)}";
        url.Be(expected);
        Uri.IsWellFormedUriString(url, UriKind.Absolute).BeTrue();
    }

    [Fact]
    public async Task GetImageUrl_NonExistingPath_ShouldReturnNotFound()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (await store.GetImageUrl("images/missing.png")).BeNotFound();
    }

    [Fact]
    public async Task GetInfo_ExistingPath_ShouldReturnProperties()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/info.png";
        DataETag image = CreateImage(1);
        DateTimeOffset before = DateTimeOffset.UtcNow.AddMinutes(-5);

        string etag = (await store.Upsert(path, image)).BeOk().Return();

        BlobInfo info = (await store.GetInfo(path)).BeOk().Return();
        info.Path.Be(path);
        info.ETag.Be(etag);
        info.ContentType.Be("image/png");
        info.CacheControl.Be("public, max-age=3600");
        info.ContentLength.Be(image.Data.Length);
        (info.LastModified > before).BeTrue();
        (info.LastModified < DateTimeOffset.UtcNow.AddMinutes(5)).BeTrue();
    }

    [Fact]
    public async Task GetInfo_NonExistingPath_ShouldReturnNotFound()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        (await store.GetInfo("images/missing.png")).BeNotFound();
    }

    // ---------------------------------------------------------------- Search

    private static readonly string[] _searchPaths =
    [
        "root.png",
        "readme.txt",
        "images/1.gif",
        "images/icon1.png",
        "images/icon2.png",
        "images/icon3.png",
        "images/photo.jpg",
        "images/products/p1.jpg",
        "images/products/p2.png",
        "images/products/thumbs/t1.webp",
        "imagesarchive/old.png",
        "styles/site.css",
    ];

    [Theory]
    [InlineData("**/*", new[] { "images/1.gif", "images/icon1.png", "images/icon2.png", "images/icon3.png", "images/photo.jpg", "images/products/p1.jpg", "images/products/p2.png", "images/products/thumbs/t1.webp", "imagesarchive/old.png", "readme.txt", "root.png", "styles/site.css" })]
    [InlineData("*", new[] { "readme.txt", "root.png" })]
    [InlineData("/*", new[] { "readme.txt", "root.png" })]
    [InlineData("*.png", new[] { "root.png" })]
    [InlineData("**/*.png", new[] { "images/icon1.png", "images/icon2.png", "images/icon3.png", "images/products/p2.png", "imagesarchive/old.png", "root.png" })]
    [InlineData("images/*", new[] { "images/1.gif", "images/icon1.png", "images/icon2.png", "images/icon3.png", "images/photo.jpg" })]
    [InlineData("images/**/*", new[] { "images/1.gif", "images/icon1.png", "images/icon2.png", "images/icon3.png", "images/photo.jpg", "images/products/p1.jpg", "images/products/p2.png", "images/products/thumbs/t1.webp" })]
    [InlineData("images/**/*.{jpg,webp}", new[] { "images/photo.jpg", "images/products/p1.jpg", "images/products/thumbs/t1.webp" })]
    [InlineData("images/icon[1-2].png", new[] { "images/icon1.png", "images/icon2.png" })]
    [InlineData("images/icon[!1].png", new[] { "images/icon2.png", "images/icon3.png" })]
    [InlineData("images/?.gif", new[] { "images/1.gif" })]
    [InlineData("images/*/*", new[] { "images/products/p1.jpg", "images/products/p2.png" })]
    [InlineData("images*/*", new[] { "images/1.gif", "images/icon1.png", "images/icon2.png", "images/icon3.png", "images/photo.jpg", "imagesarchive/old.png" })]
    [InlineData("*/*.css", new[] { "styles/site.css" })]
    [InlineData("images/products/thumbs/t1.webp", new[] { "images/products/thumbs/t1.webp" })]
    [InlineData("images/photo", new string[0])]
    [InlineData("images/*.bmp", new string[0])]
    [InlineData("missing/**/*", new string[0])]
    public async Task Search_Pattern_ShouldReturnMatchingRelativePaths(string pattern, string[] expected)
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        string[] actual = SortedPaths(await store.Search(pattern));
        string[] expectedSorted = expected.OrderBy(x => x, StringComparer.Ordinal).ToArray();

        actual.SequenceEqual(expectedSorted).BeTrue($"pattern={pattern}, actual=[{string.Join(", ", actual)}]");
    }

    [Fact]
    public async Task Search_ShouldReturnBlobInfoProperties()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        string path = "images/search-info.webp";
        DataETag image = CreateImage(1);
        string etag = (await store.Upsert(path, image)).BeOk().Return();

        var results = await store.Search("images/*.webp");
        results.Count.Be(1);

        BlobInfo info = results[0];
        info.Path.Be(path);
        info.ETag.Be(etag);
        info.ContentType.Be("image/webp");
        info.CacheControl.Be("public, max-age=3600");
        info.ContentLength.Be(image.Data.Length);
        (info.LastModified > DateTimeOffset.MinValue).BeTrue();

        info.Be((await store.GetInfo(path)).BeOk().Return());

        // ETag from Search must be usable for optimistic concurrency
        (await store.Upsert(path, new DataETag(CreateImage(2).Data, info.ETag))).BeOk();
        (await store.Upsert(path, new DataETag(CreateImage(3).Data, info.ETag))).BeConflict();
    }

    [Fact]
    public async Task Search_ShouldBeIsolatedToBasePath()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();
        BlobStoreOption option = host.Services.GetRequiredService<BlobStoreOption>();

        await SeedImages(store, "images/a.png");

        var otherOption = option with { BasePath = option.BasePath + "-other" };
        var otherStore = new BlobStore(otherOption, NullLogger<BlobStore>.Instance);
        await otherStore.SearchDelete("**/*");
        (await otherStore.Upsert("images/b.png", CreateImage(2))).BeOk();

        try
        {
            SortedPaths(await store.Search("**/*")).SequenceEqual(["images/a.png"]).BeTrue();
            SortedPaths(await otherStore.Search("**/*")).SequenceEqual(["images/b.png"]).BeTrue();
        }
        finally
        {
            (await otherStore.SearchDelete("**/*")).BeOk();
        }
    }

    // ---------------------------------------------------------------- SearchDelete

    [Fact]
    public async Task SearchDelete_Pattern_ShouldDeleteOnlyMatches()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        (await store.SearchDelete("images/*.png")).BeOk();

        (await store.Search("images/*.png")).Count.Be(0);
        (await store.Exists("images/products/p2.png")).BeTrue();
        (await store.Exists("root.png")).BeTrue();
        (await store.Search("**/*")).Count.Be(_searchPaths.Length - 3);
    }

    [Fact]
    public async Task SearchDelete_RecursivePattern_ShouldDeleteNestedMatches()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        (await store.SearchDelete("**/*.{jpg,webp}")).BeOk();

        (await store.Search("**/*.{jpg,webp}")).Count.Be(0);
        (await store.Search("**/*")).Count.Be(_searchPaths.Length - 3);
    }

    [Fact]
    public async Task SearchDelete_FolderPath_ShouldDeleteEverythingUnderFolder()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        (await store.SearchDelete("images/products")).BeOk();

        (await store.Search("images/products/**/*")).Count.Be(0);
        (await store.Search("images/*")).Count.Be(5);
        (await store.Search("**/*")).Count.Be(_searchPaths.Length - 3);
    }

    [Fact]
    public async Task SearchDelete_FolderPath_ShouldNotDeleteSiblingWithSamePrefix()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        (await store.SearchDelete("images")).BeOk();

        SortedPaths(await store.Search("**/*")).SequenceEqual(["imagesarchive/old.png", "readme.txt", "root.png", "styles/site.css"]).BeTrue();
    }

    [Fact]
    public async Task SearchDelete_ExactPath_ShouldDeleteSingleBlob()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);

        (await store.SearchDelete("images/photo.jpg")).BeOk();

        (await store.Exists("images/photo.jpg")).BeFalse();
        (await store.Search("**/*")).Count.Be(_searchPaths.Length - 1);
    }

    [Fact]
    public async Task SearchDelete_AllPattern_ShouldClearStore()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, _searchPaths);
        (await store.Search("**/*")).Count.Be(_searchPaths.Length);

        (await store.SearchDelete("**/*")).BeOk();

        (await store.Search("**/*")).Count.Be(0);
    }

    [Fact]
    public async Task SearchDelete_NoMatches_ShouldReturnNotFound()
    {
        using var host = await BuildService();
        BlobStore store = host.Services.GetRequiredService<BlobStore>();

        await SeedImages(store, "images/a.png");

        (await store.SearchDelete("images/*.jpg")).BeNotFound();
        (await store.SearchDelete("missing")).BeNotFound();
        (await store.Exists("images/a.png")).BeTrue();
    }

    // ---------------------------------------------------------------- Construction / options (no Azure calls)

    [Fact]
    public void Constructor_InvalidOption_ShouldThrow()
    {
        Assert.ThrowsAny<Exception>(() => new BlobStore(new BlobStoreOption(), NullLogger<BlobStore>.Instance));
    }

    [Fact]
    public void UpsertOption_Default_ShouldHaveExpectedValues()
    {
        UpsertOption option = UpsertOption.Default;

        option.ContentType.BeNull();
        (option.MaxAge == TimeSpan.FromHours(1)).BeTrue();
        option.IsPublic.BeTrue();
        option.IsImmutable.BeFalse();
        option.GetCacheControl().Be("public, max-age=3600");
        option.GetContentType("a/b.png").Be("image/png");
    }

    [Theory]
    [InlineData(true, false, 60, "public, max-age=60")]
    [InlineData(false, false, 60, "private, max-age=60")]
    [InlineData(true, true, 86400, "public, max-age=86400, immutable")]
    [InlineData(false, true, 0, "private, max-age=0, immutable")]
    public void UpsertOption_GetCacheControl_ShouldBuildHeader(bool isPublic, bool isImmutable, int seconds, string expected)
    {
        var option = new UpsertOption { IsPublic = isPublic, IsImmutable = isImmutable, MaxAge = TimeSpan.FromSeconds(seconds) };
        option.GetCacheControl().Be(expected);
    }

    [Fact]
    public void UpsertOption_ExplicitContentType_ShouldOverrideExtension()
    {
        var option = new UpsertOption { ContentType = "text/plain" };
        option.GetContentType("a/b.png").Be("text/plain");
    }

    [Theory]
    [InlineData("a.png", "image/png")]
    [InlineData("a/b/c.PNG", "image/png")]
    [InlineData("a.jpg", "image/jpeg")]
    [InlineData("a.jpeg", "image/jpeg")]
    [InlineData("a.gif", "image/gif")]
    [InlineData("a.webp", "image/webp")]
    [InlineData("a.avif", "image/avif")]
    [InlineData("a.apng", "image/apng")]
    [InlineData("a.svg", "image/svg+xml")]
    [InlineData("a.ico", "image/x-icon")]
    [InlineData("a.bmp", "image/bmp")]
    [InlineData("a.tif", "image/tiff")]
    [InlineData("a.tiff", "image/tiff")]
    [InlineData("a.css", "text/css")]
    [InlineData("a.js", "text/javascript")]
    [InlineData("a.json", "application/json")]
    [InlineData("a.html", "text/html")]
    [InlineData("a.txt", "text/plain")]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("a.unknown", "application/octet-stream")]
    [InlineData("noextension", "application/octet-stream")]
    [InlineData("", "application/octet-stream")]
    [InlineData(null, "application/octet-stream")]
    public void BlobContentType_FromPath_ShouldMapExtension(string? path, string expected)
    {
        BlobContentType.FromPath(path).Be(expected);
    }

    [Theory]
    [InlineData(null, "a/b.png", "a/b.png")]
    [InlineData(null, "/A//B.png", "a/b.png")]
    [InlineData("base", "a/b.png", "base/a/b.png")]
    [InlineData("Base", "/A/B.PNG", "base/a/b.png")]
    [InlineData("base", "BASE/a.png", "base/a.png")]
    [InlineData("base", null, "base")]
    public void BlobStoreOption_WithBasePath_ShouldCombineAndNormalize(string? basePath, string? path, string expected)
    {
        var option = new BlobStoreOption { BasePath = basePath };
        option.WithBasePath(path).Be(expected);
    }

    [Theory]
    [InlineData(null, "a/b.png", "a/b.png")]
    [InlineData("base", "base/a/b.png", "a/b.png")]
    [InlineData("base/sub", "base/sub/a.png", "a.png")]
    public void BlobStoreOption_RemoveBaseRoot_ShouldReturnRelativePath(string? basePath, string path, string expected)
    {
        var option = new BlobStoreOption { BasePath = basePath };
        option.RemoveBaseRoot(path).Be(expected);
    }
}
