using System;
using System.Collections.Generic;
using System.Text;
using Toolbox.Tools;

namespace Toolbox.Data;

public enum ModelEditor
{
    None,                           // Not displayed
    DisplayOnly,                    // Display only, not editable
    Text,                           // Text
    Email,                          // Email format
    Phone,                          // Phone format
    Password,                       // Password format
    Date,                           // Date only format
    DateTime,                       // DateTime format
    Number,                         // Number format
    Checkbox,                       // Check property
    MoneyMD2,                       // Money format with 2 decimal places
    DropDown,                      // Drop down list
}

//public class ModelAttribute : Attribute
//{
//    // Property is an identity, single key that its value can read from the store
//    public bool IsIdentity { get; set; }

//    // Gets or sets a value indicating whether the associated data is required.
//    // Indicates this field is required to find or create a record
//    public bool IsRequired { get; set; }

//    // Description
//    public string? Description { get; set; }

//    // Edit to use
//    public ModelEditor Editor { get; set; }

//    // Grid column order, -1 = not shown in grid, 0 = link column (select item), 1..n = additional columns
//    public int HeaderNum { get; set; } = -1;
//    public string? DropDownSource { get; set; }
//}


public class ModelIdentityAttribute : Attribute
{
}

public class ModelTitleAttribute : Attribute
{
    public ModelTitleAttribute() { }
    public ModelTitleAttribute(string title) => Title = title.NotEmpty();
    public string Title { get; init; } = null!;
}

public class ModelEditorAttribute : Attribute
{
    public ModelEditorAttribute() { }
    public ModelEditorAttribute(ModelEditor editor, bool isRequired) => (Editor, IsRequired) = (editor, isRequired);
    public ModelEditor Editor { get; init; }
    public bool IsRequired { get; set; }
    public string? Description { get; init; }
    public string? DropDownSource { get; set; }
}

public class ModelGridAttribute : Attribute
{
    public ModelGridAttribute() { }
    public ModelGridAttribute(int order) => Order = order;
    public int Order { get; init; }
    public string? Style { get; init; }

    public const string MinWidthStyle = "width: 1%; white-space: nowrap;";
}