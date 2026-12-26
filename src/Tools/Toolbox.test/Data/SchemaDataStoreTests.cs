using System.Collections.Concurrent;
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

        [ModelTitle(Title = "Image Tags")]
        [ModelEditor(Order = 2)]
        public List<string> Tags { get; set; } = [];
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

    private record Category
    {
        [ModelTitle(Title = "Name")]
        [ModelEditor(Order = 0)]
        public string? Name { get; set; }

        [ModelTitle(Title = "Children")]
        [ModelEditor(Order = 1)]
        public List<Category> Children { get; set; } = [];
    }

    private record Owner
    {
        [ModelTitle(Title = "Pet")]
        public Pet? Pet { get; set; }
    }

    private record Pet
    {
        [ModelTitle(Title = "Name")]
        [ModelEditor(Order = 0)]
        public string? Name { get; set; }

        [ModelTitle(Title = "Owner")]
        [ModelEditor(Order = 1)]
        public Owner? Owner { get; set; }
    }

    private record Lookup
    {
        [ModelTitle(Title = "Values")]
        public Dictionary<string, Image> Values { get; set; } = new();
    }

    private record Grid
    {
        [ModelTitle(Title = "Rows")]
        public List<List<int>> Rows { get; set; } = [];
    }

    private static Product CreateProduct() => new()
    {
        ProductId = 1,
        ProductKey = "p1",
        Name = "Product 1",
        PriceCents = 100,
        Status = Status.Active,
        Images = [new Image { ImageId = 10, ImageKey = "i0", AltText = "a0", Tags = ["it0"] }, new Image { ImageId = 11, ImageKey = "i1" }],
        Tags = ["t0"],
        MainImage = new Image { ImageKey = "main", AltText = "m", Tags = ["mt0"] },
        Renamed = "r",
    };

    [Fact]
    public void Build_ShouldCreateTopLevelNodesFromModelAttributesInOrder()
    {
        var store = new SchemaDataStore<Product>();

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
        var store = new SchemaDataStore<Product>();

        SchemaItemData name = store.GetItem("Name").NotNull();
        name.Kind.Be(SchemaItemKind.Property);
        name.Editor.Be(ModelEditor.Text);
        name.Text.Be("Name");
        name.Icon.Be("label");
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
    public void Build_ShouldCreateWildcardCollectionItemNodes()
    {
        var store = new SchemaDataStore<Product>();

        TreeNode<SchemaItemData> images = store.Find("Images").NotNull();
        images.Value.NotNull().Kind.Be(SchemaItemKind.Collection);
        images.Value.NotNull().Editor.Be(ModelEditor.None);
        images.Value.NotNull().Icon.Be("list");
        images.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Images:*"]);

        TreeNode<SchemaItemData> item = images.Children[0];
        item.Value.NotNull().Kind.Be(SchemaItemKind.CollectionItem);
        item.Value.NotNull().Text.Be("Images [*]");
        item.Value.NotNull().Icon.Be("folder");
        (item.Value.NotNull().DataType == typeof(Image)).BeTrue();
        ReferenceEquals(images, item.Parent).BeTrue();
        item.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Images:*:ImageKey", "Images:*:AltText", "Images:*:Tags"]);
        item.Children.All(x => ReferenceEquals(item, x.Parent)).BeTrue();

        SchemaItemData imageKey = store.GetItem("Images:*:ImageKey").NotNull();
        imageKey.Text.Be("Image Key");
        imageKey.IsRequired.BeTrue();
        imageKey.MaxLength.Be(50);

        SchemaItemData tag = store.GetItem("Tags:*").NotNull();
        tag.Kind.Be(SchemaItemKind.CollectionItem);
        tag.Editor.Be(ModelEditor.Text);
        tag.MaxLength.Be(10);
        store.Find("Tags:*").NotNull().IsLeaf.BeTrue();
    }

    [Fact]
    public void Build_ShouldCreateNestedCollectionPaths()
    {
        var store = new SchemaDataStore<Product>();

        SchemaItemData imageTag = store.GetItem("Images:*:Tags:*").NotNull();
        imageTag.Kind.Be(SchemaItemKind.CollectionItem);
        imageTag.Text.Be("Image Tags [*]");
        store.Find("Images:*:Tags:*").NotNull().IsLeaf.BeTrue();

        var grid = new SchemaDataStore<Grid>();
        grid.Nodes.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Rows", "Rows:*", "Rows:*:*"]);
        grid.GetItem("Rows:*").NotNull().Editor.Be(ModelEditor.None);
        grid.GetItem("Rows:*:*").NotNull().Editor.Be(ModelEditor.Number);
    }

    [Fact]
    public void Build_ShouldExpandNestedObjectsWithoutInstance()
    {
        var store = new SchemaDataStore<Product>();

        TreeNode<SchemaItemData> mainImage = store.Find("MainImage").NotNull();
        mainImage.Value.NotNull().Kind.Be(SchemaItemKind.Object);
        mainImage.Value.NotNull().Icon.Be("data_object");
        mainImage.Children.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["MainImage:ImageKey", "MainImage:AltText", "MainImage:Tags"]);
        store.Exists("MainImage:Tags:*").BeTrue();
    }

    [Fact]
    public void Build_ShouldUseWildcardForDictionaryValues()
    {
        var store = new SchemaDataStore<Lookup>();

        store.List("Values").Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Values:*"]);
        store.Exists("Values:*:ImageKey").BeTrue();
        store.Find("Values:first:ImageKey").NotNull().Value.NotNull().JsonPath.Be("Values:*:ImageKey");
    }

    [Fact]
    public void Build_ShouldStopOnRecursiveTypes()
    {
        var node = new SchemaDataStore<Node>();
        node.Nodes.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Name", "Next"]);
        node.Find("Next").NotNull().IsLeaf.BeTrue();

        var category = new SchemaDataStore<Category>();
        category.Nodes.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Name", "Children", "Children:*"]);
        category.Find("Children:*").NotNull().IsLeaf.BeTrue();

        var owner = new SchemaDataStore<Owner>();
        owner.Nodes.Select(x => x.Value.NotNull().JsonPath).ToArray().Be(["Pet", "Pet:Name", "Pet:Owner"]);
        owner.Find("Pet:Owner").NotNull().IsLeaf.BeTrue();
    }

    [Fact]
    public void Build_ShouldExpandSameTypeInSiblingBranches()
    {
        var store = new SchemaDataStore<Product>();

        store.Exists("Images:*:ImageKey").BeTrue();
        store.Exists("MainImage:ImageKey").BeTrue();
    }

    [Fact]
    public void Build_ShouldCacheSchemaPerType()
    {
        TreeNode<SchemaItemData> schema = SchemaTypeBuilder.Build<Product>();

        ReferenceEquals(schema, SchemaTypeBuilder.Build<Product>()).BeTrue();
        ReferenceEquals(schema, new SchemaDataStore<Product>().Root).BeTrue();
        ReferenceEquals(schema, SchemaTypeBuilder.Build<Lookup>()).BeFalse();

        var results = new ConcurrentBag<TreeNode<SchemaItemData>>();
        Parallel.For(0, 50, _ => results.Add(SchemaTypeBuilder.Build<Grid>()));
        results.Distinct().Count().Be(1);
    }

    [Fact]
    public void Find_ShouldResolveDataPathsAndConfigurationPathStyle()
    {
        var store = new SchemaDataStore<Product>();

        store.Find("images/0/imagekey").NotNull().Value.NotNull().JsonPath.Be("Images:*:ImageKey");
        store.Find("Images:5:Tags:2").NotNull().Value.NotNull().JsonPath.Be("Images:*:Tags:*");
        store.Find("Images/*/ImageKey").NotNull().Value.NotNull().JsonPath.Be("Images:*:ImageKey");
        store.Find("RENAMEDVALUE").NotNull().Value.NotNull().Text.Be("Renamed");
        store.Find("Images:0:Missing").BeNull();
        store.Find("MainImage:0").BeNull();
        store.Find("Name:Missing").BeNull();
        store.TryFind("Missing", out _).BeFalse();
        store.GetItem("Missing").BeNull();

        Verify.Throws<ArgumentException>(() => store.Find("Images::0"));
        Verify.Throws<ArgumentNullException>(() => store.Find(null!));
    }

    [Fact]
    public void List_ShouldReturnChildren()
    {
        var store = new SchemaDataStore<Product>();

        store.List().Count.Be(store.Root.Children.Count);
        store.List("Images:*").Select(x => x.Value.NotNull().Text).ToArray().Be(["Image Key", "Alt Text", "Image Tags"]);
        store.List("Images:3").Count.Be(3);
        store.List("Name").Count.Be(0);
        store.List("Missing").Count.Be(0);
    }

    [Fact]
    public void Nodes_ShouldBeDepthFirstAndMatchJsonDataStorePaths()
    {
        Product product = CreateProduct();
        var store = new SchemaDataStore<Product>();
        var json = new JsonDataStore().Load(product);

        store.Nodes.Count.Be(store.Count);
        store.Nodes.Select(x => x.Value.NotNull().JsonPath).Take(12).ToArray()
            .Be(["ProductKey", "Name", "PriceCents", "Currency", "Status", "CreatedUtc", "Images", "Images:*", "Images:*:ImageKey", "Images:*:AltText", "Images:*:Tags", "Images:*:Tags:*"]);

        // Bind every collection wildcard to the first item, all schema paths must exist in the data
        store.Nodes
            .Select(x => x.Value.NotNull().JsonPath.Replace("*", "0"))
            .All(json.Exists)
            .BeTrue();

        json.GetValue<string>("Images:1:ImageKey").Be("i1");
        store.GetItem("Images:1:ImageKey").NotNull().JsonPath.Be("Images:*:ImageKey");
    }
}
