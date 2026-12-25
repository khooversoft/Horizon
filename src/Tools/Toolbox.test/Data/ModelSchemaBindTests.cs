using Toolbox.Data;
using Toolbox.Extensions;
using Toolbox.Tools;

namespace Toolbox.test.Data;

public class ModelSchemaBindTests
{
    private static readonly ModelSchema _schema = new ModelSchema
    {
        Properties = [
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name), "Product Name", "The name"),
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.PriceCents), "Price", "The price", ModelEditor.MoneyMD2),
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Description), "Description", "The description"),
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Key), "Key", "The key", isRequired: true, isPrimaryKey: true),
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Hidden), "Hidden", "Not displayed", ModelEditor.None),
            new PropertySchema(TypeTool<TestModel>.IdentityOf((TestModel x) => x.CreatedUtc), "Created", "Created date", ModelEditor.DisplayOnly),
        ],
        GridColumns = [
            new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.PriceCents), 2, "width: 20px"),
            new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name), 1),
            new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Status), 3, title: "State"),
            new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Description)),
        ],
        InputSections = [
            new InputSection
            {
                Title = "Identity",
                Elements = [new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Key))],
            },
            null,
            new InputSection
            {
                Title = "Details",
                Elements = [
                    new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name), style: "width: 50%"),
                    new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.PriceCents)),
                    new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Status)) { IsReadOnly = true },
                    new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.CreatedUtc)),
                ],
            },
            new InputSection
            {
                Title = "Empty",
                Elements = [new InputElement(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Hidden))],
            },
        ],
    };

    [Fact]
    public void IdentityOf_UsesFullTypeName()
    {
        var (typeName, propertyName) = TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name);

        typeName.Be(typeof(TestModel).FullName);
        propertyName.Be("Name");
    }

    [Fact]
    public void GridColumns_DisplayedOnly_OrderedByOrder()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);

        bind.Schema.Count.Be(6);
        bind.Table.Count.Be(4);
        bind.GridColumns.Select(x => x.PropertyInfo.Name).SequenceEqual(["Name", "PriceCents", "Status"]).BeTrue();
        bind.GridColumns.Select(x => x.Title).SequenceEqual(["Product Name", "Price", "State"]).BeTrue();
        bind.GridColumns[1].Style.Be("width: 20px");
    }

    [Fact]
    public void GridColumns_FormatValueUsingPropertyEditor()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);
        var model = new TestModel { Name = "Widget", PriceCents = 1250, Status = "Active" };

        bind.GridColumns[0].GetValueFormatted(model).Be("Widget");
        bind.GridColumns[1].GetValue(model).Be(1250);
        bind.GridColumns[1].GetValueFormatted(model).Be((12.5).ToString("C2"));
        bind.GridColumns[2].GetValueFormatted(model).Be("Active");
    }

    [Fact]
    public void DuplicateGridColumn_Throws()
    {
        var schema = _schema with
        {
            GridColumns = [
                new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name), 1),
                new SchemaColumn(TypeTool<TestModel>.IdentityOf((TestModel x) => x.Name), 2),
            ],
        };

        Assert.Throws<ArgumentException>(() => new ModelSchemaBind<TestModel>(schema));
    }

    [Fact]
    public void UnknownProperty_Throws()
    {
        var schema = _schema with
        {
            GridColumns = [new SchemaColumn(typeof(TestModel).FullName!, "DoesNotExist", 1)],
        };

        Assert.Throws<ArgumentException>(() => new ModelSchemaBind<TestModel>(schema));
    }

    [Fact]
    public void InputSections_BoundInOrder_SkipsNullAndEmptySections()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);

        bind.InputSections.Select(x => x.Title).SequenceEqual(["Identity", "Details"]).BeTrue();
        bind.InputSections[0].Elements.Select(x => x.PropertyInfo.Name).SequenceEqual(["Key"]).BeTrue();
        bind.InputSections[1].Elements.Select(x => x.PropertyInfo.Name).SequenceEqual(["Name", "PriceCents", "Status", "CreatedUtc"]).BeTrue();
        bind.InputSections[1].Elements.Select(x => x.Title).SequenceEqual(["Product Name", "Price", "Status", "Created"]).BeTrue();
    }

    [Fact]
    public void InputElement_ExposesSchemaMetadata()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);
        var key = bind.InputSections[0].Elements[0];
        var details = bind.InputSections[1].Elements;

        key.IsRequired.BeTrue();
        key.IsPrimaryKey.BeTrue();
        key.IsReadOnly.BeFalse();
        key.Description.Be("The key");

        details[0].Style.Be("width: 50%");
        details[1].Editor.Be(ModelEditor.MoneyMD2);
        details[2].Editor.Be(ModelEditor.Text);
        details[2].IsReadOnly.BeTrue();
        details[3].IsReadOnly.BeTrue();
    }

    [Fact]
    public void InputElement_SetValue_ConvertsToPropertyType()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);
        var details = bind.InputSections[1].Elements;
        var model = new TestModel();

        details[1].SetValue(model, 1250m);
        model.PriceCents.Be(1250);

        details[1].SetValue(model, null);
        model.PriceCents.Be(0);

        details[0].SetValue(model, "Widget");
        model.Name.Be("Widget");
    }

    [Fact]
    public void InputElement_IsRequiredSatisfied()
    {
        var bind = new ModelSchemaBind<TestModel>(_schema);
        var key = bind.InputSections[0].Elements[0];

        key.IsRequiredSatisfied(new TestModel()).BeFalse();
        key.IsRequiredSatisfied(new TestModel { Key = "" }).BeFalse();
        key.IsRequiredSatisfied(new TestModel { Key = "k1" }).BeTrue();
        bind.InputSections[1].Elements[0].IsRequiredSatisfied(new TestModel()).BeTrue();
    }

    [Fact]
    public void UnknownInputElement_Throws()
    {
        var schema = _schema with
        {
            InputSections = [new InputSection { Title = "Bad", Elements = [new InputElement((typeof(TestModel).FullName!, "DoesNotExist"))] }],
        };

        Assert.Throws<ArgumentException>(() => new ModelSchemaBind<TestModel>(schema));
    }

    [Fact]
    public void TypeListGetProperties_ReturnsPropertiesOfType()
    {
        typeof(TestModel).ListGetProperties().Select(x => x.Name).OrderBy(x => x)
            .SequenceEqual(["CreatedUtc", "Description", "Hidden", "Key", "Name", "PriceCents", "Status"]).BeTrue();
    }

    private record TestModel
    {
        public string? Key { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public int PriceCents { get; set; }
        public string? Status { get; set; }
        public string? Hidden { get; set; }
        public DateTime CreatedUtc { get; set; }
    }
}
