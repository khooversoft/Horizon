using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class StorePathTool_SearchTests
{
    [Fact]
    public void SafePath_BuildSearch_Folder_AppendsRecursivePattern()
    {
        var result = new SafePath().SetFolder("Folder/SubFolder").BuildSearch();
        result.Be("folder/subfolder/**/*");
    }

    [Fact]
    public void SafePath_BuildSearch_FolderEndsWithDoubleStar_NormalizesToRecursivePattern()
    {
        var result = new SafePath().SetFolder("folder/subfolder/**").BuildSearch();
        result.Be("folder/subfolder/**/*");
    }

    [Fact]
    public void SafePath_BuildSearch_FolderWithWildcard_ReturnsUnchanged()
    {
        var result = new SafePath().SetFolder("folder/*.json").BuildSearch();
        result.Be("folder/*.json");
    }

    [Fact]
    public void SafePath_BuildSearch_WithBasePath_RemovesBasePath()
    {
        var result = new SafePath().SetBasePath("base").SetFolder("folder/**/*.json").BuildSearch();
        result.Be("folder/**/*.json");
    }

    [Fact]
    public void AddRecursiveSafe_DoubleStar_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("**");
        result.Be("**");
    }

    [Fact]
    public void AddRecursiveSafe_RootSingleStar_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("/*");
        result.Be("/*");
    }

    [Fact]
    public void AddRecursiveSafe_PathEndsWithDoubleStar_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("folder/**");
        result.Be("folder/**/*");
    }

    [Fact]
    public void AddRecursiveSafe_PathEndsWithSingleStar_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("folder/*");
        result.Be("folder/*");
    }

    [Fact]
    public void AddRecursiveSafe_RegularPath_AppendsDoubleStar()
    {
        var result = StorePathTool.AddRecursiveSafe("folder/subfolder");
        result.Be("folder/subfolder/**/*");
    }

    [Fact]
    public void AddRecursiveSafe_SingleFolder_AppendsDoubleStar()
    {
        var result = StorePathTool.AddRecursiveSafe("folder");
        result.Be("folder/**/*");
    }

    [Fact]
    public void AddRecursiveSafe_FileWildcard_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("file.*");
        result.Be("file.*");
    }

    [Fact]
    public void AddRecursiveSafe_NestedSingleStarPattern_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("file/*/*.json");
        result.Be("file/*/*.json");
    }

    [Fact]
    public void AddRecursiveSafe_RecursiveFilePattern_ReturnsUnchanged()
    {
        var result = StorePathTool.AddRecursiveSafe("file/**/*.json");
        result.Be("file/**/*.json");
    }

    [Fact]
    public void AddRecursiveSafe_RecursiveAllFilesPattern_NormalizesToRecursiveFolder()
    {
        var result = StorePathTool.AddRecursiveSafe("file/**/*.*");
        result.Be("file/**/*");
    }
}
