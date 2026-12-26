using System.Text.Json;
using System.Text.Json.Nodes;
using Toolbox.Data;
using Toolbox.Tools;

namespace Toolbox.test.Data;

public class JsonDataStoreTests
{
    private const string SettingsJson = """{"jobName":"job1","mySettings":{"connectionString":"cs1","servers":[{"name":"s0","port":80},{"name":"s1","port":81}]}}""";

    private record Server
    {
        public string? Name { get; init; }
        public int Port { get; init; }
    }

    private record MySettings
    {
        public string? ConnectionString { get; init; }
        public IReadOnlyList<Server> Servers { get; init; } = [];
    }

    private record Settings
    {
        public string? JobName { get; init; }
        public MySettings? MySettings { get; init; }
    }

    private sealed class ReadableStore(JsonNode jsonNode) : JsonDataStore(jsonNode)
    {
        public TResult ReadLive<TResult>(Func<JsonNode, TResult> reader) => Read(reader);
    }

    private static Settings CreateSettings() => new()
    {
        JobName = "job1",
        MySettings = new MySettings
        {
            ConnectionString = "cs1",
            Servers = [new Server { Name = "s0", Port = 80 }, new Server { Name = "s1", Port = 81 }],
        },
    };

    private static JsonDataStore CreateStore() => new JsonDataStore().Load(CreateSettings());

    private static void VerifySettings(Settings settings)
    {
        settings.JobName.Be("job1");
        MySettings mySettings = settings.MySettings.NotNull();
        mySettings.ConnectionString.Be("cs1");
        mySettings.Servers.ToArray().Be([new Server { Name = "s0", Port = 80 }, new Server { Name = "s1", Port = 81 }]);
    }

    private static string[] ServerNames(JsonDataStore store) =>
        store.List("mySettings:servers").Select(x => x.NotNull()["name"].NotNull().GetValue<string>()).ToArray();

    // ---------------------------------------------------------------------------------------------------------------
    // Construction and loading

    [Fact]
    public void DefaultConstructorCreatesEmptyDocument()
    {
        var store = new JsonDataStore();

        ReferenceEquals(store.Options, Json.JsonSerializerOptions).BeTrue();
        store.ToJson().Be("{}");
        (store.GetRoot() is JsonObject { Count: 0 }).BeTrue();
        store.IsModified.BeFalse();
        store.CheckpointCount.Be(0);
        store.Exists("any").BeFalse();
        store.List("any").Count.Be(0);
    }

    [Fact]
    public void CreateDocumentFromScratch()
    {
        var store = new JsonDataStore();

        store.SetValue("jobName", "job1");
        store.SetValue("mySettings:connectionString", "cs1");
        store.SetValue("mySettings:servers:0:name", "s0");
        store.SetValue("mySettings:servers:0:port", 80);
        store.AddNode("mySettings/servers/1", new Server { Name = "s1", Port = 81 });

        store.IsModified.BeTrue();
        (store.SelectNode("mySettings") is JsonObject).BeTrue();
        (store.SelectNode("mySettings:servers") is JsonArray).BeTrue();
        (store.SelectNode("mySettings:servers:0") is JsonObject).BeTrue();

        store.ToJson().Be(SettingsJson);
        JsonNode.DeepEquals(store.GetRoot(), CreateStore().GetRoot()).BeTrue();
        VerifySettings(store.ToObject<Settings>());

        store.SetOriginalToRoot();
        store.IsModified.BeFalse();
    }

    [Fact]
    public void CreateArrayDocumentFromScratch()
    {
        var store = new JsonDataStore(new JsonArray());

        store.SetValue("0", "a");
        store.SetValue("1:name", "b");
        store.AddNode("0", 1);
        store.SetValue("3:0", true);

        store.ToJson().Be("""[1,"a",{"name":"b"},[true]]""");
        store.GetValue<string>("2:NAME").Be("b");
        store.GetValue<bool>("3:0").BeTrue();
    }

    [Fact]
    public void ScalarRootIsReadOnlyThroughPaths()
    {
        var store = new JsonDataStore(JsonValue.Create(5));

        store.ToObject<int>().Be(5);
        store.Exists("a").BeFalse();
        store.RemoveNode("a").BeFalse();
        Verify.Throws<ArgumentException>(() => store.SetValue("a", 1));
        Verify.Throws<ArgumentException>(() => store.AddNode("0", 1));
        store.IsModified.BeFalse();
    }

    [Fact]
    public void ConstructorWithNodeCopiesSource()
    {
        Verify.Throws<ArgumentNullException>(() => new JsonDataStore((JsonNode)null!));

        JsonNode source = JsonNode.Parse(SettingsJson).NotNull();
        var store = new JsonDataStore(source);

        source["jobName"] = "changed";

        store.GetValue<string>("jobName").Be("job1");
        store.ToJson().Be(SettingsJson);
        store.IsModified.BeFalse();
    }

    [Fact]
    public void LoadModelReplacesStateAndReturnsStore()
    {
        var store = new JsonDataStore();
        store.SetValue("old", 1);
        store.Checkpoint("cp");

        ReferenceEquals(store.Load(CreateSettings()), store).BeTrue();

        store.Exists("old").BeFalse();
        store.IsModified.BeFalse();
        store.CheckpointCount.Be(0);
        store.HasCheckpoint("cp").BeFalse();
        store.ToJson().Be(SettingsJson);
        VerifySettings(store.ToObject<Settings>());

        Verify.Throws<ArgumentNullException>(() => store.Load((Settings)null!));
        Verify.Throws<ArgumentNullException>(() => store.Load((JsonNode)null!));
        store.ToJson().Be(SettingsJson);
    }

    [Fact]
    public void LoadJsonNodeCopiesSource()
    {
        var source = new JsonObject { ["a"] = new JsonObject { ["b"] = 1 } };

        // Statically typed JsonObject binds to Load<T>, must still be treated as JSON and not as a model
        var store = new JsonDataStore().Load(source);
        source["a"].NotNull()["b"] = 2;
        store.GetValue<int>("a:b").Be(1);

        store.SetValue("a:b", 3);
        source["a"].NotNull()["b"].NotNull().GetValue<int>().Be(2);

        store.Load((JsonNode)source);
        store.GetValue<int>("a:b").Be(2);
        store.IsModified.BeFalse();
    }

    [Fact]
    public void SerializerOptionsAreUsedForModelsValuesAndJson()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var store = new JsonDataStore(options).Load(CreateSettings());

        ReferenceEquals(store.Options, options).BeTrue();
        store.ToJson().Be("""{"JobName":"job1","MySettings":{"ConnectionString":"cs1","Servers":[{"Name":"s0","Port":80},{"Name":"s1","Port":81}]}}""");

        store.SetValue("mySettings:servers:2", new Server { Name = "s2", Port = 82 });
        store.GetRoot()["MySettings"].NotNull()["Servers"].NotNull()[2].NotNull().AsObject().Select(x => x.Key).ToArray().Be(["Name", "Port"]);
        store.GetValue<Server>("mySettings:servers:2").Be(new Server { Name = "s2", Port = 82 });
        store.ToObject<Settings>().MySettings.NotNull().Servers.Count.Be(3);

        var nodeStore = new JsonDataStore(JsonNode.Parse("{}").NotNull(), options);
        ReferenceEquals(nodeStore.Options, options).BeTrue();
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Reads

    [Fact]
    public void GetValueUsesConfigurationPaths()
    {
        var store = CreateStore();

        store.GetValue<string>("JobName").Be("job1");
        store.GetValue<string>("MySettings:ConnectionString").Be("cs1");
        store.GetValue<string>("MySettings:Servers:0:Name").Be("s0");
        store.GetValue<int>("mysettings/servers/1/port").Be(81);
        store.GetValue<string>("MySettings:Servers:2:Name").BeNull();
        store.GetValue<int>("Missing").Be(0);
        store.GetValue<Server>("mySettings:servers:1").Be(new Server { Name = "s1", Port = 81 });
        store.IsModified.BeFalse();
    }

    [Fact]
    public void TryGetValueDistinguishesMissingFromNull()
    {
        var store = new JsonDataStore(JsonNode.Parse("""{ "a": null, "b": 0 }""").NotNull());

        store.TryGetValue("a", out string? a).BeTrue();
        a.BeNull();
        store.TryGetValue("missing", out string? missing).BeFalse();
        missing.BeNull();
        store.TryGetValue("B", out int b).BeTrue();
        b.Be(0);

        store.Exists("a").BeTrue();
        store.GetValue<int>("a").Be(0);
        store.SelectNode("a").BeNull();
        store.List("a").Count.Be(0);
    }

    [Fact]
    public void ExistsFollowsObjectsAndArraysOnly()
    {
        var store = CreateStore();

        store.Exists("JOBNAME").BeTrue();
        store.Exists("mySettings:servers").BeTrue();
        store.Exists("mySettings:servers:1:port").BeTrue();
        store.Exists("mySettings:servers:2").BeFalse();
        store.Exists("mySettings:servers:name").BeFalse();
        store.Exists("mySettings:servers:-1").BeFalse();
        store.Exists("jobName:length").BeFalse();
        store.Exists("missing").BeFalse();
    }

    [Fact]
    public void ListReturnsChildren()
    {
        var store = CreateStore();

        ServerNames(store).Be(["s0", "s1"]);

        IReadOnlyList<JsonNode?> mySettings = store.List("MySettings");
        mySettings.Count.Be(2);
        mySettings[0].NotNull().GetValue<string>().Be("cs1");
        (mySettings[1] is JsonArray { Count: 2 }).BeTrue();

        store.List("jobName").Count.Be(0);
        store.List("missing").Count.Be(0);
    }

    [Fact]
    public void ReadsReturnCopiesThatCannotMutateStore()
    {
        var store = CreateStore();

        store.SelectNode("mySettings").NotNull()["connectionString"] = "x";
        store.GetRoot()["jobName"] = "x";
        store.GetValue<JsonObject>("mySettings").NotNull()["connectionString"] = "x";
        store.List("mySettings:servers")[0].NotNull()["name"] = "x";
        store.ToObject<JsonObject>()["jobName"] = "x";

        store.IsModified.BeFalse();
        store.ToJson().Be(SettingsJson);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a::b")]
    [InlineData(":a")]
    [InlineData("a:")]
    [InlineData("a//b")]
    [InlineData("/")]
    public void InvalidPathsThrow(string? path)
    {
        var store = CreateStore();

        Verify.Throws<ArgumentException>(() => store.Exists(path!));
        Verify.Throws<ArgumentException>(() => store.GetValue<string>(path!));
        Verify.Throws<ArgumentException>(() => store.TryGetValue<string>(path!, out _));
        Verify.Throws<ArgumentException>(() => store.SelectNode(path!));
        Verify.Throws<ArgumentException>(() => store.List(path!));
        Verify.Throws<ArgumentException>(() => store.SetValue(path!, "x"));
        Verify.Throws<ArgumentException>(() => store.AddNode(path!, "x"));
        Verify.Throws<ArgumentException>(() => store.RemoveNode(path!));

        store.IsModified.BeFalse();
    }

    [Fact]
    public void ReadExecutesAgainstLiveTree()
    {
        var store = new ReadableStore(JsonNode.Parse(SettingsJson).NotNull());

        store.ReadLive(x => x.AsObject().Count).Be(2);
        store.SetValue("extra", 1);
        store.ReadLive(x => x["extra"].NotNull().GetValue<int>()).Be(1);

        Verify.Throws<ArgumentNullException>(() => store.ReadLive<int>(null!));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Writes

    [Fact]
    public void SetValueReplacesAndCreatesIntermediateNodes()
    {
        var store = CreateStore();

        store.SetValue("JobName", "job2");
        store.SetValue("MySettings:Servers:0:Port", 8080);
        store.SetValue("MySettings:Servers:2", new Server { Name = "s2", Port = 82 });
        store.SetValue("New:Items:0:Name", "n0");

        store.IsModified.BeTrue();
        store.GetValue<string>("New:Items:0:Name").Be("n0");
        (store.SelectNode("New") is JsonObject).BeTrue();
        (store.SelectNode("New:Items") is JsonArray).BeTrue();

        Settings result = store.ToObject<Settings>();
        result.JobName.Be("job2");
        result.MySettings.NotNull().Servers.Count.Be(3);
        result.MySettings.Servers[0].Port.Be(8080);
        result.MySettings.Servers[2].Be(new Server { Name = "s2", Port = 82 });
    }

    [Fact]
    public void SetValuePreservesExistingPropertyName()
    {
        var store = CreateStore();

        store.SetValue("JOBNAME", "x");

        store.GetRoot().AsObject().Select(x => x.Key).ToArray().Be(["jobName", "mySettings"]);
        store.GetValue<string>("jobName").Be("x");
    }

    [Fact]
    public void SetValueHandlesNullsAndNodes()
    {
        var store = CreateStore();

        store.SetValue("jobName", null);
        store.Exists("jobName").BeTrue();
        store.GetValue<string>("jobName").BeNull();

        // A JSON null intermediate is replaced by a container
        store.SetValue("jobName:first", "x");
        store.GetValue<string>("jobName:first").Be("x");

        store.SetValue("mySettings:servers:0", null);
        store.SetValue("mySettings:servers:0:name", "replaced");
        ServerNames(store).Be(["replaced", "s1"]);

        // Node values (even ones attached to another tree) are copied in
        JsonNode other = JsonNode.Parse("""{ "child": { "v": 1 } }""").NotNull();
        store.SetValue("attached", other["child"]);
        other["child"].NotNull()["v"] = 2;
        store.GetValue<int>("attached:v").Be(1);
    }

    [Fact]
    public void FailedWriteLeavesTreeUnchanged()
    {
        var store = CreateStore();

        Verify.Throws<ArgumentException>(() => store.SetValue("New:Items:5:Name", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("New:List:1", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("mySettings:servers:3", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("mySettings:servers:name", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("mySettings:servers:x:name", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("jobName:child", "x"));
        Verify.Throws<ArgumentException>(() => store.AddNode("New:Items:1", "x"));
        Verify.Throws<ArgumentException>(() => store.AddNode("mySettings:CONNECTIONSTRING", "x"));

        store.Exists("New").BeFalse();
        store.IsModified.BeFalse();
        store.ToJson().Be(SettingsJson);
    }

    [Fact]
    public void AddNodeInsertsAppendsAndRejectsExistingProperty()
    {
        var store = CreateStore();

        Verify.Throws<ArgumentException>(() => store.AddNode("jobName", "dup"));

        store.AddNode("MySettings:Servers:0", new Server { Name = "first", Port = 1 });
        store.AddNode("MySettings:Servers:3", new Server { Name = "last", Port = 3 });
        store.AddNode("Description", "desc");
        store.AddNode("tags:0", "t0");
        store.AddNode("tags:0", "t-1");

        ServerNames(store).Be(["first", "s0", "s1", "last"]);
        store.GetValue<string>("Description").Be("desc");
        store.GetValue<string[]>("tags").Be(["t-1", "t0"]);
    }

    [Fact]
    public void RemoveNodeRemovesPropertiesAndArrayElements()
    {
        var store = CreateStore();

        store.RemoveNode("MySettings:Servers:0").BeTrue();
        store.RemoveNode("MYSETTINGS:CONNECTIONSTRING").BeTrue();
        store.RemoveNode("mySettings:connectionString").BeFalse();
        store.RemoveNode("Missing:Path").BeFalse();
        store.RemoveNode("mySettings:servers:1").BeFalse();
        store.RemoveNode("mySettings:servers:name").BeFalse();
        store.RemoveNode("jobName:child").BeFalse();

        ServerNames(store).Be(["s1"]);
        store.Exists("mySettings:connectionString").BeFalse();

        store.RemoveNode("jobName").BeTrue();
        store.ToJson().Be("""{"mySettings":{"servers":[{"name":"s1","port":81}]}}""");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Change tracking

    [Fact]
    public void IsModifiedComparesAgainstOriginal()
    {
        var store = CreateStore();

        store.SetValue("jobName", "x");
        store.IsModified.BeTrue();

        store.SetValue("jobName", "job1");
        store.IsModified.BeFalse();
    }

    [Fact]
    public void RestoreToOriginalAndSetOriginalToRoot()
    {
        var store = CreateStore();

        store.SetValue("JobName", "changed");
        store.RestoreToOriginal();
        store.GetValue<string>("JobName").Be("job1");
        store.IsModified.BeFalse();

        store.SetValue("JobName", "accepted");
        store.SetOriginalToRoot();
        store.IsModified.BeFalse();

        store.SetValue("JobName", "other");
        store.RestoreToOriginal();
        store.GetValue<string>("JobName").Be("accepted");
    }

    [Fact]
    public void RestoreToOriginalKeepsCheckpoints()
    {
        var store = CreateStore();

        store.SetValue("jobName", "beforeCheckpoint");
        store.Checkpoint("cp");
        store.SetValue("jobName", "afterCheckpoint");

        store.RestoreToOriginal();
        store.GetValue<string>("jobName").Be("job1");
        store.HasCheckpoint("cp").BeTrue();

        store.Restore("cp");
        store.GetValue<string>("jobName").Be("beforeCheckpoint");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Checkpoints

    [Fact]
    public void CheckpointRestoreAndCommit()
    {
        var store = CreateStore();
        Verify.Throws<ArgumentException>(() => store.Restore());
        Verify.Throws<ArgumentException>(() => store.Commit());

        store.Checkpoint();
        store.SetValue("JobName", "changed");
        store.CheckpointCount.Be(1);
        store.Restore();
        store.CheckpointCount.Be(0);
        store.GetValue<string>("JobName").Be("job1");
        store.IsModified.BeFalse();

        store.Checkpoint();
        store.SetValue("JobName", "committed");
        store.Commit();
        store.CheckpointCount.Be(0);
        store.GetValue<string>("JobName").Be("committed");
        store.IsModified.BeTrue();
    }

    [Fact]
    public void CheckpointRejectsInvalidIds()
    {
        var store = CreateStore();

        Verify.Throws<ArgumentException>(() => store.Checkpoint(""));
        Verify.Throws<ArgumentException>(() => store.Checkpoint(" "));
        Verify.Throws<ArgumentException>(() => store.HasCheckpoint(""));
        Verify.Throws<ArgumentException>(() => store.Commit("missing"));

        store.Checkpoint("a");
        Verify.Throws<ArgumentException>(() => store.Checkpoint("a"));
        Verify.Throws<ArgumentException>(() => store.Commit("missing"));
        Verify.Throws<ArgumentException>(() => store.Restore("missing"));
        store.CheckpointCount.Be(1);
    }

    [Fact]
    public void CommitAndRestoreWithoutIdAffectOnlyMostRecent()
    {
        var store = CreateStore();

        store.Checkpoint("a");
        store.SetValue("jobName", "a1");
        store.Checkpoint("b");
        store.SetValue("jobName", "b1");

        store.Commit();
        store.CheckpointCount.Be(1);
        store.HasCheckpoint("a").BeTrue();
        store.GetValue<string>("jobName").Be("b1");

        store.Checkpoint("c");
        store.SetValue("jobName", "c1");
        store.Restore();
        store.CheckpointCount.Be(1);
        store.GetValue<string>("jobName").Be("b1");

        store.Restore();
        store.CheckpointCount.Be(0);
        store.GetValue<string>("jobName").Be("job1");
    }

    [Fact]
    public void CheckpointSnapshotIsIsolatedFromLaterChanges()
    {
        var store = CreateStore();

        store.Checkpoint();
        store.SetValue("MySettings:Servers:0:Port", 9000);
        store.RemoveNode("MySettings:Servers:1").BeTrue();
        store.Restore();

        store.GetValue<int>("MySettings:Servers:0:Port").Be(80);
        store.List("MySettings:Servers").Count.Be(2);

        store.SetValue("JobName", "after");
        store.GetValue<string>("JobName").Be("after");
    }

    [Fact]
    public void NestedCheckpointsUnwindToId()
    {
        var store = CreateStore();

        store.Checkpoint("a");
        store.SetValue("JobName", "a1");
        store.Checkpoint("b");
        store.SetValue("JobName", "b1");
        store.Checkpoint();
        store.SetValue("JobName", "c1");
        store.CheckpointCount.Be(3);

        store.Restore("b");
        store.CheckpointCount.Be(1);
        store.HasCheckpoint("a").BeTrue();
        store.HasCheckpoint("b").BeFalse();
        store.GetValue<string>("JobName").Be("a1");

        store.Checkpoint("b");
        store.SetValue("JobName", "b2");
        store.Checkpoint("c");
        store.SetValue("JobName", "c2");

        store.Commit("b");
        store.CheckpointCount.Be(1);
        store.GetValue<string>("JobName").Be("c2");

        store.Restore("a");
        store.CheckpointCount.Be(0);
        store.GetValue<string>("JobName").Be("job1");
    }

    [Fact]
    public void CheckpointScopeRollsBackOnDisposeUnlessCommitted()
    {
        var store = CreateStore();

        using (store.Checkpoint())
        {
            store.SetValue("JobName", "rolledBack");
        }

        store.GetValue<string>("JobName").Be("job1");
        store.CheckpointCount.Be(0);

        using (var checkpoint = store.Checkpoint("scope"))
        {
            checkpoint.Value.Be("scope");
            store.SetValue("JobName", "committed");
            store.Commit(checkpoint);
        }

        store.GetValue<string>("JobName").Be("committed");
        store.CheckpointCount.Be(0);

        using (var checkpoint = store.Checkpoint())
        {
            store.SetValue("JobName", "cancelled");
            checkpoint.Cancel();
            store.CheckpointCount.Be(0);
        }

        store.GetValue<string>("JobName").Be("cancelled");
    }

    [Fact]
    public void CheckpointScopeExposesGeneratedIdAndCompletesOnce()
    {
        var store = CreateStore();

        var scope = store.Checkpoint();
        string id = scope;
        id.Be(scope.Value);
        Guid.TryParse(id, out _).BeTrue();
        store.HasCheckpoint(id).BeTrue();
        scope.IsCompleted.BeFalse();

        var second = store.Checkpoint();
        second.Value.NotBe(id);
        store.SetValue("jobName", "changed");

        scope.Dispose();
        scope.IsCompleted.BeTrue();
        second.IsCompleted.BeFalse();
        store.CheckpointCount.Be(0);
        store.GetValue<string>("jobName").Be("job1");

        store.SetValue("jobName", "kept");
        scope.Dispose();
        second.Dispose();
        store.GetValue<string>("jobName").Be("kept");
    }

    [Fact]
    public void InnerCheckpointScopeIsNoOpAfterOuterUnwind()
    {
        var store = CreateStore();

        using (var outer = store.Checkpoint())
        {
            store.SetValue("JobName", "outer");
            var inner = store.Checkpoint();
            store.SetValue("JobName", "inner");

            store.Commit(outer);
            store.CheckpointCount.Be(0);

            inner.Dispose();
            store.GetValue<string>("JobName").Be("inner");
        }

        store.GetValue<string>("JobName").Be("inner");
    }

    [Fact]
    public void OuterScopeDisposeRollsBackInnerCheckpoints()
    {
        var store = CreateStore();
        FinalizeScope<string> inner;

        using (store.Checkpoint())
        {
            store.SetValue("jobName", "outer");
            inner = store.Checkpoint();
            store.SetValue("jobName", "inner");
        }

        store.CheckpointCount.Be(0);
        store.GetValue<string>("jobName").Be("job1");

        inner.Dispose();
        store.GetValue<string>("jobName").Be("job1");
    }

    [Fact]
    public void InnerScopeCancelKeepsOuterCheckpoint()
    {
        var store = CreateStore();

        using (var outer = store.Checkpoint())
        {
            using (var inner = store.Checkpoint())
            {
                store.SetValue("jobName", "inner");
                inner.Cancel();
            }

            store.CheckpointCount.Be(1);
            store.HasCheckpoint(outer).BeTrue();
            store.GetValue<string>("jobName").Be("inner");
        }

        store.CheckpointCount.Be(0);
        store.GetValue<string>("jobName").Be("job1");
    }

    [Fact]
    public void StaleScopeDoesNotUnwindReusedCheckpointId()
    {
        var store = CreateStore();

        var stale = store.Checkpoint("x");
        store.Restore("x");

        store.Checkpoint("x");
        store.SetValue("jobName", "changed");

        stale.Dispose();

        store.HasCheckpoint("x").BeTrue();
        store.CheckpointCount.Be(1);
        store.GetValue<string>("jobName").Be("changed");
    }

    [Fact]
    public void LoadDiscardsOutstandingCheckpointScopes()
    {
        var store = CreateStore();
        var scope = store.Checkpoint("cp");

        store.Load(JsonNode.Parse("""{ "a": 1 }""").NotNull());
        store.CheckpointCount.Be(0);
        store.HasCheckpoint("cp").BeFalse();

        store.SetValue("a", 2);
        scope.Dispose();

        store.GetValue<int>("a").Be(2);
        store.Checkpoint("cp").Value.Be("cp");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Concurrency

    [Fact]
    public async Task ConcurrentReadsAndWritesAreSafe()
    {
        const int count = 1000;
        var store = new JsonDataStore();

        var writers = Enumerable.Range(0, count).Select(i => Task.Run(() => store.SetValue($"values:k{i}", i)));
        var readers = Enumerable.Range(0, count).Select(i => Task.Run(() =>
        {
            store.List("values");
            store.ToJson();
            store.IsModified.ToString();
        }));

        await Task.WhenAll(writers.Concat(readers));

        store.List("values").Count.Be(count);
        Enumerable.Range(0, count).All(i => store.GetValue<int>($"values:k{i}") == i).BeTrue();
    }

    [Fact]
    public async Task ConcurrentCommittedCheckpointScopesKeepAllWrites()
    {
        const int count = 200;
        var store = new JsonDataStore();

        var tasks = Enumerable.Range(0, count).Select(i => Task.Run(() =>
        {
            using var scope = store.Checkpoint();
            store.SetValue($"values:k{i}", i);
            scope.Cancel();
        }));

        await Task.WhenAll(tasks);

        store.CheckpointCount.Be(0);
        store.List("values").Count.Be(count);
    }
}
