using System.Text.Json.Serialization;
using Toolbox.Data;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Data;

public class SchemaDataStoreTests
{
    private enum Status { Draft, Active }

    private record Image
    {
        public long ImageId { get; set; }

        [ModelTitle(Title = "Image Key", Description = "The image key")]
        [ModelEditor(IsRequired = true, Order = 0, MaxLength = 50)]
        public string? ImageKey { get; set; }

        [ModelTitle(Title = "Alt Text")]
        [ModelEditor(Order = 1)]
        public string? AltText { get; set; }
    }

    private record Product
    {
        public long? ProductId { get; set; }

        [ModelTitle(Title = "Name", Description = "The name")]
        [ModelEditor(IsRequired = true, Order = 1, MaxLength = 50)]
        public string Name { get; set; } = null!;

        [ModelTitle(Title = "Product Key")]
        [ModelEditor(IsRequired = true, Order = 0)]
        public string ProductKey { get; set; } = null!;

        [ModelTitle(Title = "Price")]
        [ModelEditor(Order = 2)]
        public int PriceCents { get; set; }

        [ModelTitle(Title = "Currency")]
        [ModelEditor(Order = 3, Options = new[] { "USD", "EUR" })]
        public string Currency { get; set; } = "USD";

        [ModelEditor(Order = 4)]
        public Status Status { get; set; }

        [ModelTitle(Title = "Created")]
        [ModelEditor(IsReadOnly = true, Order = 5)]
        public DateTime CreatedUtc { get; set; }

        [ModelTitle(Title = "Active")]
        public bool IsActive { get; set; }

        [ModelTitle(Title = "Images")]
        [ModelEditor(Order = 6)]
        public IReadOnlyList<Image> Images { get; set; } = [];

        [ModelTitle(Title = "Tags")]
        [ModelEditor(Order = 7, MaxLength = 10)]
        public List<string> Tags { get; set; } = [];

        [ModelTitle(Title = "Main Image")]
        [ModelEditor(Order = 8)]
        public Image? MainImage { get; set; }

        [ModelTitle(Title = "Renamed")]
        [ModelEditor(Order = 9)]
        [JsonPropertyName("renamedValue")]
        public string? Renamed { get; set; }

        [ModelTitle(Title = "Ignored")]
        [JsonIgnore]
        public string? Ignored { get; set; }

        public string? JsonData { get; set; }
    }

    private record Node
    {
        [ModelTitle(Title = "Name")]
        public string? Name { get; set; }

        [ModelTitle(Title = "Next")]
        public Node? Next { get; set; }
    }

    private record Lookup
    {
        [ModelTitle(Title = "Values")]
        public Dictionary<string, Image> Values { get; set; } = new();
    }

    private static Product CreateProduct() => new()
    {
        ProductId = 1,
        ProductKey = "p1",
        Name = "Product 1",
        PriceCents = 100,
        Status = Status.Active,
        Images = [new Image { ImageId = 10, ImageKey = "i0", AltText = "a0" }, new Image { ImageId = 11, ImageKey = "i1" }],
        Tags = ["t0"],
        Renamed = "r",
    };

    [Fact]
    public void Build_ShouldCreateTopLevelNodesFromModelAttributesInOrder()
    {
        var store = new SchemaDataStore<Product>(CreateProduct());

        store.Root.Value.BeNull();
        store.Root.Children.Select(x => x.Value.NotNull().JsonPath).ToArray()
            .Be(["ProductKey", "Name", "PriceCents", "Currency", "Status", "CreatedUtc", "Images", "Tags", "MainImage", "renamedValue", "IsActive"]);
        store.Root.Children.All(x => ReferenceEquals(store.Root, x.Parent)).BeTrue();
        store.Exists("ProductId").BeFalse();
        store.Exists("JsonData").BeFalse();
        store.Exists("Ignored").BeFalse();
    }

    [Fact]
    public void Build_ShouldMapAttributesAndInferEditor()
    {
        var store = new SchemaDataStore<Product>(CreateProduct());

        SchemaItemData name = store.GetItem("Name").NotNull();
        name.Kind.Be(SchemaItemKind.Property);
        name.Editor.Be(ModelEditor.Text);
        name.Text.Be("Name");
        name.Description.Be("The name");
        name.IsRequired.BeTrue();
        name.IsReadOnly.BeFalse();
        name.MaxLength.Be(50);
        (name.DataType == typeof(string)).BeTrue();

        store.GetItem("PriceCents").NotNull().Editor.Be(ModelEditor.Number);
        store.GetItem("PriceCents").NotNull().MaxLength.BeNull();
        store.GetItem("IsActive").NotNull().Editor.Be(ModelEditor.Checkbox);

        SchemaItemData currency = store.GetItem("Currency").NotNull();
        currency.Editor.Be(ModelEditor.DropDown);
        currency.Options.NotNull().ToArray().Be(["USD", "EUR"]);

        SchemaItemData status = store.GetItem("Status").NotNull();
        status.Editor.Be(ModelEditor.DropDown);
        status.Text.Be("Status");
        status.Options.NotNull().ToArray().Be(["Draft", "Active"]);

        SchemaItemData created = store.GetItem("CreatedUtc").NotNull();
        created.Editor.Be(ModelEditor.DateTime);
        created.IsReadOnly.BeTrue();
    }

    [Fact]
    public void Build_ShouldCreateCollectionItemNodes()
    {
        var store = new SchemaDataStore<Product>(CreateProduct());

        TreeNode<SchemaItemData> images = store.Find("Images").NotNull();
        images.Value.NotNull().Kind.Be(SchemaItemKind.Collection);
        images.Value.NotNull().Editor.Be(ModelEditor.None);
        images.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Images:0", "Images:1"]);

        TreeNode<SchemaItemData> item = images.Children[1];
        item.Value.NotNull().Kind.Be(SchemaItemKind.CollectionItem);
        item.Value.NotNull().Text.Be("Images [1]");
        ReferenceEquals(images, item.Parent).BeTrue();
        item.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Images:1:ImageKey", "Images:1:AltText"]);
        item.Children.All(x => ReferenceEquals(item, x.Parent)).BeTrue();

        SchemaItemData imageKey = store.GetItem("Images:1:ImageKey").NotNull();
        imageKey.Text.Be("Image Key");
        imageKey.IsRequired.BeTrue();
        imageKey.MaxLength.Be(50);

        SchemaItemData tag = store.GetItem("Tags:0").NotNull();
        tag.Kind.Be(SchemaItemKind.CollectionItem);
        tag.Editor.Be(ModelEditor.Text);
        tag.MaxLength.Be(10);
        store.Find("Tags:0").NotNull().IsLeaf.BeTrue();
    }

    [Fact]
    public void Build_ShouldCreateNestedObjectNodes()
    {
        Product product = CreateProduct() with { MainImage = new Image { ImageKey = "main" } };
        var store = new SchemaDataStore<Product>(product);

        TreeNode<SchemaItemData> mainImage = store.Find("MainImage").NotNull();
        mainImage.Value.NotNull().Kind.Be(SchemaItemKind.Object);
        mainImage.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["MainImage:ImageKey", "MainImage:AltText"]);

        var emptyStore = new SchemaDataStore<Product>(CreateProduct());
        emptyStore.Find("MainImage").NotNull().IsLeaf.BeTrue();
    }

    [Fact]
    public void Build_ShouldUseDictionaryKeysAsSegments()
    {
        var lookup = new Lookup { Values = new() { ["first"] = new Image { ImageKey = "k1" }, ["a:b"] = new Image() } };
        var store = new SchemaDataStore<Lookup>(lookup);

        store.List("Values").Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Values:first"]);
        store.Exists("Values:first:ImageKey").BeTrue();
    }

    [Fact]
    public void Build_ShouldStopOnReferenceCycles()
    {
        var node = new Node { Name = "n0" };
        node.Next = node;

        var store = new SchemaDataStore<Node>(node);

        store.Find("Next").NotNull().IsLeaf.BeTrue();
        store.Count.Be(2);
    }

    [Fact]
    public void Find_ShouldUseConfigurationPathStyle()
    {
        var store = new SchemaDataStore<Product>(CreateProduct());

        store.Find("images/0/imagekey").NotNull().Value.NotNull().JsonPath.Be("Images:0:ImageKey");
        store.Find("RENAMEDVALUE").NotNull().Value.NotNull().Text.Be("Renamed");
        store.Find("Images:2").BeNull();
        store.Find("Name:Missing").BeNull();
        store.TryFind("Missing", out _).BeFalse();
        store.GetItem("Missing").BeNull();

        Verify.Throws<ArgumentException>(() => store.Find("Images::0"));
        Verify.Throws<ArgumentNullException>(() => store.Find(null!));
    }

    [Fact]
    public void List_ShouldReturnChildren()
    {
        var store = new SchemaDataStore<Product>(CreateProduct());

        store.List().Count.Be(store.Root.Children.Count);
        store.List("Images:0").Select(x => x.Value.NotNull().Text).ToArray().Be(["Image Key", "Alt Text"]);
        store.List("Name").Count.Be(0);
        store.List("Missing").Count.Be(0);
    }

    [Fact]
    public void Nodes_ShouldBeDepthFirstAndMatchJsonDataStorePaths()
    {
        Product product = CreateProduct();
        var store = new SchemaDataStore<Product>(product);
        var json = new JsonDataStore<Product>(product);

        store.Nodes.Count.Be(store.Count);
        store.Nodes.Select(x => x.Value.NotNull().JsonPath).Take(9).ToArray()
            .Be(["ProductKey", "Name", "PriceCents", "Currency", "Status", "CreatedUtc", "Images", "Images:0", "Images:0:ImageKey"]);

        store.Nodes
            .All(x => json.Exists(x.Value.NotNull().JsonPath))
            .BeTrue();

        json.GetValue<string>(store.GetItem("Images:1:ImageKey").NotNull().JsonPath).Be("i1");
    }

    [Fact]
    public void SetIcon_ShouldOverrideIconsPerKind()
    {
        var builder = new SchemaItemDataBuilder<Product>()
            .SetIcon(SchemaItemKind.Property, "p")
            .SetIcon(SchemaItemKind.Collection, "c")
            .SetIcon(SchemaItemKind.CollectionItem, "ci");

        var store = new SchemaDataStore<Product>(CreateProduct(), builder);

        store.GetItem("Name").NotNull().Icon.Be("p");
        store.GetItem("Images").NotNull().Icon.Be("c");
        store.GetItem("Images:0").NotNull().Icon.Be("ci");
        store.GetItem("MainImage").NotNull().Icon.Be("data_object");
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenArgumentsAreNull()
    {
        Verify.Throws<ArgumentNullException>(() => new SchemaDataStore<Product>(null!));
        Verify.Throws<ArgumentNullException>(() => new SchemaDataStore<Product>(CreateProduct(), null!));
    }
}
