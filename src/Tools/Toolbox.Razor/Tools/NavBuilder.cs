using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Components;
using Toolbox.Extensions;
using Toolbox.Tools;

namespace Toolbox.Razor.Tools;

public class NavBuilder
{
    private readonly NavigationManager _nav;
    private string? _path;
    private string? _returnUrl;

    public NavBuilder(NavigationManager nav) => _nav = nav.NotNull();

    public NavBuilder SetPath(string path)
    {
        _path = path.NotEmpty();
        return this;
    }

    public NavBuilder SetReturn()
    {
        _returnUrl = _nav.Uri.NotEmpty();
        return this;
    }

    public string Build()
    {
        _path.NotEmpty("Path must be set before calling Build()");

        var fullPath = _returnUrl switch
        {
            string v when v.IsEmpty() => _path,
            string v => _nav.AppendReturn(_path),
            _ => _path,
        };

        return fullPath;
    }

    public void NavigateTo()
    {
        string fullPath = Build();
        _nav.NavigateTo(fullPath);
    }
}

public static class NavBuilderTool
{
    public static NavBuilder CreateBuilder(this NavigationManager nav) => new NavBuilder(nav);
}