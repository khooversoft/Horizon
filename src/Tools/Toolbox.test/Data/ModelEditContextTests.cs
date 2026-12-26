using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Toolbox.Data;
using Toolbox.Tools;

namespace Toolbox.test.Data;

public class ModelEditContextTests
{
    private enum Status { Draft, Active }

    private record Image
    {
        [ModelTitle(Title = "Image Key")]
        [ModelEditor(Order = 0)]
        public string? ImageKey { get; init; }

        [ModelTitle(Title = "Alt Text")]
        [ModelEditor(Order = 1)]
        public string? AltText { get; init; }

        [ModelTitle(Title = "Tags")]
        [ModelEditor(Order = 2)]
        public IReadOnlyList<string> Tags { get; init; } = [];
    }

    private record Product
    {
        public long ProductId { get; init; }

        [ModelTitle(Title = "Name")]
        [ModelEditor(Order = 0)]
        public string Name { get; init; } = null!;

        [ModelTitle(Title = "Price")]
        [ModelEditor(Order = 1)]
        public int PriceCents { get; init; }

        [ModelTitle(Title = "Rating")]
        [ModelEditor(Order = 2)]
        public int? Rating { get; init; }

        [ModelTitle(Title = "Status")]
        [ModelEditor(Order = 3)]
        public Status Status { get; init; }

        [ModelTitle(Title = "Images")]
        [ModelEditor(Order = 4)]
        public IReadOnlyList<Image> Images { get; init; } = [];

        [ModelTitle(Title = "Main Image")]
        [ModelEditor(Order = 5)]
        public Image? MainImage { get; init; }

        [ModelTitle(Title = "Attributes")]
        [ModelEditor(Order = 6)]
        public IReadOnlyDictionary<string, string> Attributes { get; init; } = new Dictionary<string, string>();
    }

    private record Contact
    {
        [ModelTitle(Title = "Name")]
        [JsonPropertyName("fullName")]
        public string? Name { get; init; }

        [ModelTitle(Title = "Secret")]
        [JsonIgnore]
        public string? Secret { get; init; }

        public string? Notes { get; init; }
    }

    private const string ProductJson = """{"productId":1,"name":"p1","priceCents":100,"rating":null,"status":"active","images":[{"imageKey":"i0","altText":"a0","tags":["t0","t1"]},{"imageKey":"i1","altText":null,"tags":[]}],"mainImage":null,"attributes":{"color":"red"}}""";

    private static Product CreateProduct() => new()
    {
        ProductId = 1,
        Name = "p1",
        PriceCents = 100,
        Status = Status.Active,
        Images = [new Image { ImageKey = "i0", AltText = "a0", Tags = ["t0", "t1"] }, new Image { ImageKey = "i1" }],
        Attributes = new Dictionary<string, string> { ["color"] = "red" },
    };

    private static JsonSerializerOptions CreateOmitNullOptions() => new(Json.JsonSerializerOptions)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static string ToJson(Product product) => new JsonDataStore().Load(product).ToJson();

    private static string[] ImageKeys(ModelEditContext<Product> context) => context.ToObject().Images.Select(x => x.ImageKey.NotNull()).ToArray();

    // ---------------------------------------------------------------------------------------------------------------
    // Construction (lifecycle step 1)

    [Fact]
    public void Constructor_ShouldLoadModelAndStartUnmodified()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        ReferenceEquals(context.Store.Options, Json.JsonSerializerOptions).BeTrue();
        context.ToJson().Be(ProductJson);
        context.Store.ToJson().Be(ProductJson);
        context.IsModified.BeFalse();
        context.Store.CheckpointCount.Be(0);

        Product result = context.ToObject();
        result.Name.Be("p1");
        result.PriceCents.Be(100);
        result.Status.Be(Status.Active);
        result.Images.Count.Be(2);
        result.Attributes["color"].Be("red");
        ToJson(result).Be(ProductJson);
    }

    [Fact]
    public void Constructor_ShouldCopyModel()
    {
        Product product = CreateProduct();
        var context = new ModelEditContext<Product>(product);

        context.SetValue("Name", "changed");

        product.Name.Be("p1");
        ReferenceEquals(context.ToObject(), context.ToObject()).BeFalse();
    }

    [Fact]
    public void Constructor_ShouldThrowOnNullModel()
    {
        Verify.Throws<ArgumentNullException>(() => new ModelEditContext<Product>(null!));
    }

    [Fact]
    public void Constructor_ShouldUseSerializerOptions()
    {
        JsonSerializerOptions options = CreateOmitNullOptions();
        var context = new ModelEditContext<Product>(CreateProduct(), options);

        ReferenceEquals(context.Store.Options, options).BeTrue();
        context.Exists("Rating").BeFalse();
        context.Exists("MainImage").BeFalse();
        context.Exists("Images:1:AltText").BeFalse();
        ToJson(context.ToObject()).Be(ProductJson);
    }

    [Fact]
    public void Constructor_ShouldSupportOptionsWithoutTypeInfoResolver()
    {
        var context = new ModelEditContext<Product>(CreateProduct(), new JsonSerializerOptions());

        context.GetValue<string>("Name").Be("p1");
        context.SetValue("Name", "p2");
        context.SetValue("Images:1:AltText", "a1");
        Verify.Throws<ArgumentException>(() => context.SetValue("Missing", "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue("PriceCents", "abc"));

        Product result = context.ToObject();
        result.Name.Be("p2");
        result.Images[1].AltText.Be("a1");
    }

    [Fact]
    public void Schema_ShouldBeSharedPerType()
    {
        var context1 = new ModelEditContext<Product>(CreateProduct());
        var context2 = new ModelEditContext<Product>(CreateProduct());

        ReferenceEquals(context1.Schema, context2.Schema).BeTrue();
        ReferenceEquals(context1.Schema.Root, SchemaTypeBuilder.Build<Product>()).BeTrue();
        context1.Schema.Exists("Images:*:ImageKey").BeTrue();
        context1.Schema.Exists("ProductId").BeFalse();
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Reads (lifecycle step 3)

    [Fact]
    public void Reads_ShouldUseDataPaths()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.GetValue<string>("Name").Be("p1");
        context.GetValue<string>("name").Be("p1");
        context.GetValue<int>("PriceCents").Be(100);
        context.GetValue<Status>("Status").Be(Status.Active);
        context.GetValue<string>("Images:1:ImageKey").Be("i1");
        context.GetValue<string>("images/0/tags/1").Be("t1");
        context.GetValue<string>("Attributes:color").Be("red");
        context.GetValue<Image>("Images:0").NotNull().ImageKey.Be("i0");
        context.GetValue<string>("Missing").BeNull();
        context.GetValue<int>("Missing").Be(0);

        context.TryGetValue("Name", out string? name).BeTrue();
        name.Be("p1");
        context.TryGetValue("MainImage", out Image? mainImage).BeTrue();
        mainImage.BeNull();
        context.TryGetValue("Missing", out string? missing).BeFalse();
        missing.BeNull();

        context.Exists("Images:1").BeTrue();
        context.Exists("Images:2").BeFalse();
        context.Exists("MainImage").BeTrue();
        context.Exists("MainImage:ImageKey").BeFalse();

        Verify.Throws<ArgumentNullException>(() => context.GetValue<string>(null!));
        Verify.Throws<ArgumentException>(() => context.Exists("Images::0"));
        context.IsModified.BeFalse();
    }

    [Fact]
    public void GetValue_ShouldReturnCopy()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        JsonObject image = context.GetValue<JsonObject>("Images:0").NotNull();
        image["imageKey"] = "changed";

        context.GetValue<string>("Images:0:ImageKey").Be("i0");
        context.IsModified.BeFalse();
    }

    [Fact]
    public void GetSchemaItem_ShouldResolveDataPaths()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.GetSchemaItem("Images:1:ImageKey").NotNull().JsonPath.Be("Images:*:ImageKey");
        context.GetSchemaItem("images/0/tags/1").NotNull().JsonPath.Be("Images:*:Tags:*");
        context.GetSchemaItem("Attributes:color").NotNull().Kind.Be(SchemaItemKind.CollectionItem);
        context.GetSchemaItem("Status").NotNull().Editor.Be(ModelEditor.DropDown);
        context.GetSchemaItem("ProductId").BeNull();
        context.GetSchemaItem("Missing").BeNull();
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Writes (lifecycle step 2)

    [Fact]
    public void SetValue_ShouldModifyExistingPropertiesAndItems()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.SetValue("Name", "p2");
        context.SetValue("priceCents", 250L);
        context.SetValue("Rating", 4);
        context.SetValue("Status", "draft");
        context.SetValue("Images:1:AltText", "a1");
        context.SetValue("Images/0/Tags/1", "t1b");
        context.SetValue("Attributes:color", "blue");
        context.SetValue("MainImage", new Image { ImageKey = "main" });
        context.SetValue("ProductId", 2);

        context.IsModified.BeTrue();

        Product result = context.ToObject();
        result.ProductId.Be(2);
        result.Name.Be("p2");
        result.PriceCents.Be(250);
        result.Rating.Be(4);
        result.Status.Be(Status.Draft);
        result.Images[1].AltText.Be("a1");
        result.Images[0].Tags.ToArray().Be(["t0", "t1b"]);
        result.Attributes["color"].Be("blue");
        result.MainImage.NotNull().ImageKey.Be("main");

        context.SetValue("MainImage:AltText", "m");
        context.GetValue<string>("MainImage:AltText").Be("m");
    }

    [Fact]
    public void SetValue_ShouldReplaceExistingCollectionItemsAndCollections()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.SetValue("Images:0", new Image { ImageKey = "n0", Tags = ["x"] });
        context.GetValue<string>("Images:0:ImageKey").Be("n0");
        context.GetValue<string>("Images:0:AltText").BeNull();
        context.ToObject().Images[0].Tags.ToArray().Be(["x"]);

        context.SetValue("Images", new[] { new Image { ImageKey = "only" } });
        ImageKeys(context).Be(["only"]);

        context.SetValue("MainImage", null);
        context.ToObject().MainImage.BeNull();
    }

    [Fact]
    public void SetValue_ShouldAcceptJsonNodeValues()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.SetValue("Name", JsonValue.Create("p2"));
        context.SetValue("Images:1", JsonNode.Parse("""{"imageKey":"n1","tags":["a"]}"""));

        Product result = context.ToObject();
        result.Name.Be("p2");
        result.Images[1].ImageKey.Be("n1");
        result.Images[1].Tags.ToArray().Be(["a"]);
    }

    [Fact]
    public void SetValue_ShouldSetPropertyOfTypeMissingFromDataWhenParentExists()
    {
        var context = new ModelEditContext<Product>(CreateProduct(), CreateOmitNullOptions());

        context.SetValue("Rating", 5);
        context.SetValue("Images:1:AltText", "a1");

        context.GetValue<int>("Rating").Be(5);
        context.GetValue<string>("Images:1:AltText").Be("a1");
        context.IsModified.BeTrue();

        Product result = context.ToObject();
        result.Rating.Be(5);
        result.Images[1].AltText.Be("a1");

        // Parent object is missing, the model must create it
        Verify.Throws<ArgumentException>(() => context.SetValue("MainImage:ImageKey", "x"));
        context.Exists("MainImage").BeFalse();
    }

    [Fact]
    public void SetValue_ShouldAddMissingPropertyWithContractName()
    {
        // Case-sensitive deserialization, a property added with the caller's casing would be lost by ToObject
        var options = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        var context = new ModelEditContext<Product>(CreateProduct(), options);

        context.Exists("Rating").BeFalse();
        context.SetValue("rating", 5);
        context.SetValue("images:1:altText", "a1");

        context.ToJson().Contains("\"Rating\":5").BeTrue();
        context.ToJson().Contains("\"AltText\":\"a1\"").BeTrue();

        Product result = context.ToObject();
        result.Rating.Be(5);
        result.Images[1].AltText.Be("a1");
    }

    [Fact]
    public void SetValue_ShouldNotAddPropertiesThatDontExistOnModel()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        string[] paths =
        [
            "Missing",                  // not a property of T
            "Images:0:Missing",         // not a property of a collection item
            "MainImage:Missing",        // not a property of a nested object
            "Name:Length",              // child of a scalar
            "Images:0:Tags:0:Value",    // child of a scalar collection item
            "Attributes:color:Value",   // child of a scalar dictionary value
        ];

        foreach (string path in paths)
        {
            Verify.Throws<ArgumentException>(() => context.SetValue(path, "x"), path);
        }

        context.IsModified.BeFalse();
        context.ToJson().Be(ProductJson);
    }

    [Fact]
    public void SetValue_ShouldUseSerializationContractOfModel()
    {
        var context = new ModelEditContext<Contact>(new Contact { Name = "n1", Secret = "s1" }, CreateOmitNullOptions());

        context.ToJson().Be("""{"fullName":"n1"}""");

        // Json property name, not the CLR name
        context.SetValue("FullName", "n2");
        Verify.Throws<ArgumentException>(() => context.SetValue("Name", "x"));

        // Ignored properties are not part of the model's data
        Verify.Throws<ArgumentException>(() => context.SetValue("Secret", "x"));

        // Property of T without "Model*" attributes, omitted because it's null
        context.Schema.Exists("Notes").BeFalse();
        context.Exists("Notes").BeFalse();
        context.SetValue("Notes", "notes");

        context.ToJson().Be("""{"fullName":"n2","notes":"notes"}""");
        Contact result = context.ToObject();
        result.Name.Be("n2");
        result.Notes.Be("notes");
        result.Secret.BeNull();
    }

    [Fact]
    public void SetValue_ShouldNotAddCollectionItems()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        string[] paths =
        [
            "Images:2",                 // new collection item, index equal to count
            "Images:5",                 // new collection item, index past count
            "Images:2:ImageKey",        // property of a new collection item
            "Images:0:Tags:2",          // new scalar collection item
            "Images:1:Tags:0",          // item of an empty collection
            "Attributes:size",          // new dictionary entry
            "Images:x:ImageKey",        // invalid index
            "MainImage:ImageKey",       // parent object is null
        ];

        foreach (string path in paths)
        {
            Verify.Throws<ArgumentException>(() => context.SetValue(path, "x"), path);
        }

        context.IsModified.BeFalse();
        context.ToJson().Be(ProductJson);
    }

    [Fact]
    public void SetValue_ShouldValidatePath()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        Verify.Throws<ArgumentNullException>(() => context.SetValue(null!, "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue("", "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue("Images::0", "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue("Name:", "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue(":Name", "x"));

        context.IsModified.BeFalse();
    }

    [Fact]
    public void SetValue_ShouldValidateValueType()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        Verify.Throws<ArgumentException>(() => context.SetValue("PriceCents", "abc"));
        Verify.Throws<ArgumentException>(() => context.SetValue("PriceCents", "100"));
        Verify.Throws<ArgumentException>(() => context.SetValue("PriceCents", null));
        Verify.Throws<ArgumentException>(() => context.SetValue("PriceCents", 1.5));
        Verify.Throws<ArgumentException>(() => context.SetValue("ProductId", "abc"));
        Verify.Throws<ArgumentException>(() => context.SetValue("Name", 5));
        Verify.Throws<ArgumentException>(() => context.SetValue("Status", "bogus"));
        Verify.Throws<ArgumentException>(() => context.SetValue("Images", "x"));
        Verify.Throws<ArgumentException>(() => context.SetValue("Images:0", 5));
        Verify.Throws<ArgumentException>(() => context.SetValue("Images:0:Tags", new[] { 1, 2 }));
        Verify.Throws<ArgumentException>(() => context.SetValue("Images:0:Tags:0", JsonValue.Create(1)));
        Verify.Throws<ArgumentException>(() => context.SetValue("Attributes", new[] { "a" }));

        context.IsModified.BeFalse();
        context.ToJson().Be(ProductJson);

        // Compatible values
        context.SetValue("Rating", null);
        context.SetValue("Name", null);
        context.SetValue("Status", 0);
        context.SetValue("PriceCents", JsonValue.Create(300));
        context.SetValue("ProductId", 3);
        context.SetValue("Attributes", new Dictionary<string, string> { ["size"] = "L" });

        Product result = context.ToObject();
        result.Rating.BeNull();
        result.Name.BeNull();
        result.Status.Be(Status.Draft);
        result.PriceCents.Be(300);
        result.ProductId.Be(3);
        result.Attributes["size"].Be("L");
    }

    [Fact]
    public void SetValue_ShouldEditEverySchemaPropertyOfModel()
    {
        var context = new ModelEditContext<Product>(CreateProduct() with { MainImage = new Image { ImageKey = "main" } });

        // Bind every collection wildcard to the first item, every schema property is editable through its data path
        string[] paths = context.Schema.Nodes
            .Where(x => x.Value.NotNull().Kind == SchemaItemKind.Property)
            .Select(x => x.Value.NotNull().JsonPath.Replace("*", "0"))
            .ToArray();

        paths.Be(["Name", "PriceCents", "Rating", "Status", "Images:0:ImageKey", "Images:0:AltText", "MainImage:ImageKey", "MainImage:AltText"]);

        foreach (string path in paths)
        {
            object? value = context.GetSchemaItem(path).NotNull().DataType switch
            {
                Type t when t == typeof(string) => "v",
                Type t when t == typeof(int) || t == typeof(int?) => 9,
                Type t when t == typeof(Status) => Status.Draft,
                _ => throw new InvalidOperationException($"Unexpected type, path={path}"),
            };

            context.SetValue(path, value);
        }

        Product result = context.ToObject();
        result.Name.Be("v");
        result.PriceCents.Be(9);
        result.Rating.Be(9);
        result.Status.Be(Status.Draft);
        result.Images[0].ImageKey.Be("v");
        result.Images[0].AltText.Be("v");
        result.MainImage.NotNull().ImageKey.Be("v");
        result.MainImage.NotNull().AltText.Be("v");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Edit lifecycle (steps 4 and 5)

    [Fact]
    public void Lifecycle_ShouldContinueEditingAfterModelChanges()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        // 2) edit
        context.SetValue("Name", "p2");
        context.IsModified.BeTrue();

        // 4) deserialize, external: add new collection item to the model
        Product product = context.ToObject();
        product.Name.Be("p2");
        product = product with { Images = [.. product.Images, new Image { ImageKey = "i2" }] };

        // Store does not add collection items
        Verify.Throws<ArgumentException>(() => context.SetValue("Images:2:AltText", "a2"));

        // 5) load to continue editing, all state is reset
        ReferenceEquals(context.Load(product), context).BeTrue();
        context.IsModified.BeFalse();
        context.GetValue<string>("Name").Be("p2");
        context.GetValue<string>("Images:2:ImageKey").Be("i2");

        // 2) edit the new item
        context.SetValue("Images:2:AltText", "a2");
        context.IsModified.BeTrue();

        Product result = context.ToObject();
        result.Name.Be("p2");
        ImageKeys(context).Be(["i0", "i1", "i2"]);
        result.Images[2].AltText.Be("a2");

        // Changes are tracked against the last loaded model
        context.RejectChanges();
        context.IsModified.BeFalse();
        context.GetValue<string>("Images:2:AltText").BeNull();
        context.ToJson().Be(ToJson(product));
    }

    [Fact]
    public void Load_ShouldResetAllState()
    {
        var context = new ModelEditContext<Product>(CreateProduct());
        context.SetValue("Name", "p2");
        context.Store.Checkpoint("cp");
        context.SetValue("Name", "p3");

        Product other = CreateProduct() with { Name = "other", Images = [] };
        ReferenceEquals(context.Load(other), context).BeTrue();

        context.IsModified.BeFalse();
        context.Store.CheckpointCount.Be(0);
        context.Store.HasCheckpoint("cp").BeFalse();
        context.ToJson().Be(ToJson(other));
        Verify.Throws<ArgumentException>(() => context.Store.Restore("cp"));

        // The loaded model is the new original
        context.SetValue("Name", "changed");
        context.RejectChanges();
        context.GetValue<string>("Name").Be("other");
        context.IsModified.BeFalse();

        // Loading the same model is not a modification
        context.Load(other);
        context.IsModified.BeFalse();

        Verify.Throws<ArgumentNullException>(() => context.Load(null!));
        context.ToJson().Be(ToJson(other));
    }

    [Fact]
    public void Update_ShouldApplyModelChangesAndResetState()
    {
        var context = new ModelEditContext<Product>(CreateProduct());
        context.SetValue("Name", "p2");
        context.Store.Checkpoint("cp");

        Product? received = null;
        ModelEditContext<Product> returned = context.Update(x =>
        {
            received = x;
            return x with { Images = [.. x.Images.Skip(1)], MainImage = new Image { ImageKey = "main" } };
        });

        ReferenceEquals(returned, context).BeTrue();
        received.NotNull().Name.Be("p2");
        context.IsModified.BeFalse();
        context.Store.CheckpointCount.Be(0);

        Product result = context.ToObject();
        result.Name.Be("p2");
        ImageKeys(context).Be(["i1"]);
        result.MainImage.NotNull().ImageKey.Be("main");

        // Collection items and objects are editable at their new positions
        context.SetValue("Images:0:AltText", "a1");
        context.SetValue("MainImage:AltText", "m");
        context.GetValue<string>("Images:0:AltText").Be("a1");
        context.GetValue<string>("MainImage:AltText").Be("m");
        context.Exists("Images:1").BeFalse();
        Verify.Throws<ArgumentException>(() => context.SetValue("Images:1:AltText", "x"));
    }

    [Fact]
    public void Update_ShouldValidateArguments()
    {
        var context = new ModelEditContext<Product>(CreateProduct());
        context.SetValue("Name", "p2");

        Verify.Throws<ArgumentNullException>(() => context.Update(null!));
        Verify.Throws<ArgumentNullException>(() => context.Update(_ => null!));
        Verify.Throws<InvalidOperationException>(() => context.Update(_ => throw new InvalidOperationException()));

        // Failed updates leave the edit state unchanged
        context.IsModified.BeTrue();
        context.GetValue<string>("Name").Be("p2");
        context.RejectChanges();
        context.ToJson().Be(ProductJson);
    }

    [Fact]
    public void Checkpoint_ShouldRollBackEditsBetweenLoads()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        using (var checkpoint = context.Store.Checkpoint())
        {
            context.SetValue("Name", "p2");
            context.SetValue("Images:0:AltText", "x");
            context.Store.HasCheckpoint(checkpoint).BeTrue();

            // Dispose without commit rolls back, e.g. cancel of an edit dialog
        }

        context.Store.CheckpointCount.Be(0);
        context.IsModified.BeFalse();
        context.ToJson().Be(ProductJson);

        using (var checkpoint = context.Store.Checkpoint())
        {
            context.SetValue("Name", "p2");
            context.Store.Commit(checkpoint);
        }

        context.GetValue<string>("Name").Be("p2");
        context.IsModified.BeTrue();
    }

    [Fact]
    public void AcceptChanges_ShouldMakeCurrentStateOriginal()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.SetValue("Name", "p2");
        context.SetValue("Images:0:AltText", "x");
        context.IsModified.BeTrue();

        context.AcceptChanges();
        context.IsModified.BeFalse();
        string accepted = context.ToJson();

        context.SetValue("Name", "p3");
        context.SetValue("Images", Array.Empty<Image>());
        context.IsModified.BeTrue();

        context.RejectChanges();
        context.IsModified.BeFalse();
        context.ToJson().Be(accepted);
        context.GetValue<string>("Name").Be("p2");
        ImageKeys(context).Be(["i0", "i1"]);
    }

    [Fact]
    public void RejectChanges_ShouldRestoreOriginalModel()
    {
        var context = new ModelEditContext<Product>(CreateProduct());

        context.RejectChanges();
        context.IsModified.BeFalse();

        context.SetValue("Name", "p2");
        context.SetValue("Images:0:Tags:0", "x");
        context.SetValue("Attributes", new Dictionary<string, string> { ["size"] = "L" });

        context.RejectChanges();
        context.IsModified.BeFalse();
        context.ToJson().Be(ProductJson);
        ToJson(context.ToObject()).Be(ProductJson);
    }
}
