using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class SafePathTests
{
    [Fact]
    public void Constructor_Default_HasNoComponentsAndIsNotRecursive()
    {
        var subject = new SafePath();

        subject.FolderPath.BeNull();
        subject.FileName.BeNull();
        subject.AppType.BeNull();
        subject.Extension.BeNull();
        subject.IsRecursive.BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Parse_EmptyPath_LeavesComponentsUnset(string? path)
    {
        var subject = new SafePath().SetPath(path);

        subject.FolderPath.BeNull();
        subject.FileName.BeNull();
        subject.AppType.BeNull();
        subject.Extension.BeNull();
        subject.IsRecursive.BeFalse();
    }

    [Theory]
    [InlineData("file", null, "file", null, null)]
    [InlineData("file.json", null, "file", null, "json")]
    [InlineData("folder/file.app.json", "folder", "file", "app", "json")]
    [InlineData("a/b/name.part.app.json", "a/b", "name.part", "app", "json")]
    [InlineData("/folder/file.json/", "folder", "file", null, "json")]
    [InlineData("Folder/My File.Profile.JSON", "Folder", "My File", "Profile", "JSON")]
    [InlineData("folder/file#name.json", "folder", "file#name", null, "json")]
    [InlineData("user/user@domain.com.profile.json", "user", "user@domain.com", "profile", "json")]
    [InlineData("user@domain.com", null, "user@domain.com", null, null)]
    [InlineData(".gitignore", null, ".gitignore", null, null)]
    [InlineData("file.", null, "file.", null, null)]
    [InlineData("//file.json", null, "file", null, "json")]
    [InlineData("folder//file.json", "folder/", "file", null, "json")]
    [InlineData("folder/file.json//", "folder", "file", null, "json")]
    public void Parse_ParsesOriginalComponents(
        string path, string? basePath, string fileName, string? appType, string? extension)
    {
        var subject = new SafePath().SetPath(path);

        subject.FolderPath.Be(basePath);
        subject.FileName.Be(fileName);
        subject.AppType.Be(appType);
        subject.Extension.Be(extension);
        subject.IsRecursive.BeFalse();
    }

    [Theory]
    [InlineData("folder/file.json", false)]
    [InlineData("folder/*", true)]
    [InlineData("folder/**", true)]
    [InlineData("folder/**/*.json", true)]
    [InlineData("folder/file?.json", true)]
    [InlineData("*", true)]
    [InlineData("?", true)]
    public void Parse_DetectsWildcardsFromOriginalInput(string path, bool expectedRecursive)
    {
        var subject = new SafePath();

        ReferenceEquals(subject.SetPath(path), subject).BeTrue();
        subject.IsRecursive.Be(expectedRecursive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Parse_EmptyInput_PreservesExistingState(string? path)
    {
        var subject = new SafePath().SetPath("Folder/*.App.JSON");

        ReferenceEquals(subject.SetPath(path), subject).BeTrue();
        subject.FolderPath.Be("Folder");
        subject.FileName.Be("*");
        subject.AppType.Be("App");
        subject.Extension.Be("JSON");
        subject.IsRecursive.BeTrue();
    }

    [Fact]
    public void Parse_NewPath_ReplacesAllPreviousComponents()
    {
        var subject = new SafePath().SetPath("old/*.app.json");

        ReferenceEquals(subject.SetPath("NewFile"), subject).BeTrue();
        subject.FolderPath.BeNull();
        subject.FileName.Be("NewFile");
        subject.AppType.BeNull();
        subject.Extension.BeNull();
        subject.IsRecursive.BeFalse();
    }

    [Fact]
    public void Parse_PathWithoutFileName_ThrowsArgumentException()
    {
        Verify.Throws<ArgumentException>(() => new SafePath().SetPath("/"));
    }

    [Fact]
    public void Setters_ReturnSameInstanceAndUpdateOnlyComponents()
    {
        var subject = new SafePath().SetPath("original/file.json");

        ReferenceEquals(subject.SetFolder("Base"), subject).BeTrue();
        ReferenceEquals(subject.SetFileName("Name"), subject).BeTrue();
        ReferenceEquals(subject.SetAppType("App"), subject).BeTrue();
        ReferenceEquals(subject.SetExtension("JSON"), subject).BeTrue();
        ReferenceEquals(subject.SetRecursive(true), subject).BeTrue();

        subject.FolderPath.Be("Base");
        subject.FileName.Be("Name");
        subject.AppType.Be("App");
        subject.Extension.Be("JSON");
        subject.IsRecursive.BeTrue();

        ReferenceEquals(subject.SetRecursive(false), subject).BeTrue();
        subject.IsRecursive.BeFalse();
    }

    [Fact]
    public void Setters_NullValues_ClearComponents()
    {
        var subject = new SafePath().SetPath("folder/file.app.json");

        ReferenceEquals(subject.SetFolder(null), subject).BeTrue();
        ReferenceEquals(subject.SetFileName(null), subject).BeTrue();
        ReferenceEquals(subject.SetAppType(null), subject).BeTrue();
        ReferenceEquals(subject.SetExtension(null), subject).BeTrue();

        subject.FolderPath.BeNull();
        subject.FileName.BeNull();
        subject.AppType.BeNull();
        subject.Extension.BeNull();
    }

    [Theory]
    [InlineData(null, "child", "child")]
    [InlineData("root", "child", "root/child")]
    [InlineData("root/parent", "child/sub", "root/parent/child/sub")]
    [InlineData("Root", "Child", "Root/Child")]
    [InlineData("root", null, "root")]
    [InlineData(null, null, "")]
    public void AppendBasePath_AppendsSegmentsAndReturnsSameInstance(string? basePath, string? appendedPath, string expected)
    {
        var subject = new SafePath().SetPath("file.app.json").SetFolder(basePath);

        ReferenceEquals(subject.AppendFolder(appendedPath), subject).BeTrue();
        subject.FolderPath.Be(expected);
        subject.FileName.Be("file");
        subject.AppType.Be("app");
        subject.Extension.Be("json");
    }

    [Theory]
    [InlineData("file", "file")]
    [InlineData("folder/file.json", "folder/file.json")]
    [InlineData("/Folder/My File.App.JSON/", "folder/my_file.app.json")]
    [InlineData("user/user@domain.com.profile.json", "user/user@domain.com.profile.json")]
    public void Build_FromNonWildcardPath_ReturnsNormalizedPath(string path, string expected)
    {
        var subject = new SafePath().SetPath(path);

        subject.Build().Be(expected);
        subject.Build().Be(expected);
    }

    [Theory]
    [InlineData(null, "File", null, null, "file")]
    [InlineData("Folder/Sub", "File", null, "JSON", "folder/sub/file.json")]
    [InlineData("Folder", "My File", "Profile", ".JSON", "folder/my_file.profile.json")]
    [InlineData("folder/sub", "File Name", "app/type", "data.bin", "folder/sub/file_name.app_type.databin")]
    [InlineData("folder", "file.old.json", "New", "TXT", "folder/file.new.txt")]
    [InlineData("Folder", null, null, null, "folder")]
    public void Build_FromComponents_NormalizesAndAppliesSuffixes(
        string? basePath, string? fileName, string? appType, string? extension, string expected)
    {
        var subject = new SafePath()
            .SetFolder(basePath)
            .SetFileName(fileName)
            .SetAppType(appType)
            .SetExtension(extension);

        subject.Build().Be(expected);
        subject.FolderPath.Be(basePath);
        subject.FileName.Be(fileName);
        subject.AppType.Be(appType);
        subject.Extension.Be(extension);
    }

    [Fact]
    public void Build_AfterFluentChanges_UsesUpdatedComponents()
    {
        var subject = new SafePath().SetPath("Old/File.App.JSON")
            .SetFolder("New")
            .AppendFolder("Child")
            .SetFileName("Report")
            .SetAppType("Summary")
            .SetExtension("TXT");

        subject.Build().Be("new/child/report.summary.txt");
    }

    [Theory]
    [InlineData("Folder/Report", "folder/report/**/*")]
    [InlineData("Report.JSON", "report.json/**/*")]
    public void Build_Recursive_AppendsRecursiveFolderSearch(string path, string expected)
    {
        var subject = new SafePath().SetPath(path).SetRecursive(true);

        subject.Build().Be(expected);
        subject.IsRecursive.BeTrue();

        subject.SetRecursive(false).Build().Be(path.ToLowerInvariant());
    }

    [Fact]
    public void Build_WithoutPathComponents_ThrowsArgumentNullException()
    {
        Verify.Throws<ArgumentNullException>(() => new SafePath().Build());
    }

    [Fact]
    public void Build_AppTypeWithoutExtension_ThrowsArgumentException()
    {
        var subject = new SafePath().SetFileName("file").SetAppType("app");

        Verify.Throws<ArgumentException>(() => subject.Build());
    }

    [Theory]
    [InlineData(null, "**")]
    [InlineData("", "**")]
    [InlineData(" ", "**")]
    [InlineData("folder", "folder/**/*")]
    [InlineData("Folder", "folder/**/*")]
    [InlineData("folder/sub", "folder/sub/**/*")]
    [InlineData("folder/*", "folder/*")]
    [InlineData("folder/**/*.json", "folder/**/*.json")]
    public void BuildSearch_UsesFolderAndAppliesRecursivePattern(string? folderPath, string expected)
    {
        var subject = new SafePath().SetFolder(folderPath);

        subject.BuildSearch().Be(expected);
        subject.FolderPath.Be(folderPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildSearch_IgnoresFileComponentsAndRecursiveFlag(bool isRecursive)
    {
        var subject = new SafePath().SetPath("original/file.app.json")
            .SetFolder("base")
            .SetFileName("other")
            .SetAppType("profile")
            .SetExtension("txt")
            .SetRecursive(isRecursive);

        subject.BuildSearch().Be("base/**/*");
        subject.FileName.Be("other");
        subject.AppType.Be("profile");
        subject.Extension.Be("txt");
        subject.IsRecursive.Be(isRecursive);
    }

    [Fact]
    public void BuildSearch_AfterFluentChanges_UsesUpdatedFolder()
    {
        var subject = new SafePath().SetPath("old/file.json");

        subject.BuildSearch().Be("old/**/*");

        subject.SetFolder("new").AppendFolder("child");

        subject.BuildSearch().Be("new/child/**/*");
    }

    [Theory]
    [InlineData(null, "**")]
    [InlineData("", "**")]
    [InlineData(" ", "**")]
    [InlineData("\t\r\n", "**")]
    [InlineData("**", "**")]
    [InlineData("file", "file/**/*")]
    [InlineData("file.json", "file.json/**/*")]
    [InlineData("folder/sub", "folder/sub/**/*")]
    [InlineData("Folder/Sub", "Folder/Sub/**/*")]
    [InlineData("file/**", "file/**/*")]
    [InlineData("file.*", "file.*")]
    [InlineData("file/*", "file/*")]
    [InlineData("*", "*")]
    [InlineData("file/*/*.json", "file/*/*.json")]
    [InlineData("file/**/*.json", "file/**/*.json")]
    [InlineData("file/**/*.*", "file/**/*")]
    [InlineData("file/**/*", "file/**/*")]
    public void AddRecursiveSafe_AppliesDocumentedRecursivePattern(string? path, string expected)
    {
        StorePathTool.AddRecursiveSafe(path).Be(expected);
        StorePathTool.AddRecursiveSafe(StorePathTool.AddRecursiveSafe(path)).Be(expected);
    }
}
