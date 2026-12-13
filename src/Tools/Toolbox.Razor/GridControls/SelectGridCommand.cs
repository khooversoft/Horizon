using System;
using System.Collections.Generic;
using System.Text;
using Toolbox.Tools;

namespace Toolbox.Razor.GridControls;

/// <summary>
/// Command to display in the "..." for each row
/// </summary>
public record SelectGridCommand
{
    public SelectGridCommand(string command, string text)
    {
        Command = command.NotEmpty();
        Text = text.NotEmpty();
    }

    public string Command { get; }
    public string Text { get; }
}

/// <summary>
///  Return selected command for the primary key
/// </summary>
public record GridCommandSelected
{
    public GridCommandSelected(long primaryKey, string command)
    {
        PrimaryKey = primaryKey;
        Command = command.NotEmpty();
    }

    public long PrimaryKey { get; }
    public string Command { get; }
}