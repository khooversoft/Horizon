using System.Text.Json.Nodes;
using Toolbox.Tools;

namespace Toolbox.test.Tools;

public class JsonDataStoreTests
{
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

    private static Settings CreateSettings() => new()
    {
        JobName = "job1",
        MySettings = new MySettings
        {
            ConnectionString = "cs1",
            Servers = [new Server { Name = "s0", Port = 80 }, new Server { Name = "s1", Port = 81 }],
        },
    };

    [Fact]
    public void GetValueUsesConfigurationPaths()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        store.GetValue<string>("JobName").Be("job1");
        store.GetValue<string>("MySettings:ConnectionString").Be("cs1");
        store.GetValue<string>("MySettings:Servers:0:Name").Be("s0");
        store.GetValue<int>("mysettings/servers/1/port").Be(81);
        store.GetValue<string>("MySettings:Servers:2:Name").BeNull();
        store.TryGetValue<string>("Missing", out _).BeFalse();
        store.Exists("MySettings:Servers:1").BeTrue();
        store.IsModified.BeFalse();
    }

    [Fact]
    public void SetValueReplacesAndCreatesIntermediateNodes()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        store.SetValue("JobName", "job2");
        store.SetValue("MySettings:Servers:0:Port", 8080);
        store.SetValue("MySettings:Servers:2", new Server { Name = "s2", Port = 82 });
        store.SetValue("New:Items:0:Name", "n0");

        store.IsModified.BeTrue();
        store.GetValue<string>("New:Items:0:Name").Be("n0");
        (store.SelectNode("New:Items") is JsonArray).BeTrue();

        Settings result = store.Save().NotNull();
        result.JobName.Be("job2");
        result.MySettings.NotNull().Servers.Count.Be(3);
        result.MySettings.Servers[0].Port.Be(8080);
        result.MySettings.Servers[2].Be(new Server { Name = "s2", Port = 82 });
    }

    [Fact]
    public void FailedWriteLeavesTreeUnchanged()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        Verify.Throws<ArgumentException>(() => store.SetValue("New:Items:5:Name", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("MySettings:Servers:3", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("JobName:Child", "x"));
        Verify.Throws<ArgumentException>(() => store.SetValue("MySettings::Servers", "x"));

        store.Exists("New").BeFalse();
        store.IsModified.BeFalse();
    }

    [Fact]
    public void AddNodeInsertsAndRejectsExistingProperty()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        Verify.Throws<ArgumentException>(() => store.AddNode("jobName", "dup"));

        store.AddNode("MySettings:Servers:0", new Server { Name = "first", Port = 1 });
        store.AddNode("Description", "desc");

        store.GetValue<string>("Description").Be("desc");
        store.List("MySettings:Servers").Count.Be(3);
        store.GetValue<string>("MySettings:Servers:0:Name").Be("first");
        store.GetValue<string>("MySettings:Servers:1:Name").Be("s0");
    }

    [Fact]
    public void RemoveNodeRemovesPropertiesAndArrayElements()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        store.RemoveNode("MySettings:Servers:0").BeTrue();
        store.RemoveNode("MySettings:ConnectionString").BeTrue();
        store.RemoveNode("MySettings:ConnectionString").BeFalse();
        store.RemoveNode("Missing:Path").BeFalse();

        store.List("MySettings:Servers").Count.Be(1);
        store.GetValue<string>("MySettings:Servers:0:Name").Be("s1");
        store.Exists("MySettings:ConnectionString").BeFalse();
    }

    [Fact]
    public void ReadsReturnCopiesThatCannotMutateStore()
    {
        var source = JsonNode.Parse("""{ "a": { "b": 1 }, "list": [1, 2] }""").NotNull();
        var store = new JsonDataStore(source);

        source["a"]!["b"] = 99;
        store.SelectNode("a").NotNull()["b"] = 100;
        store.GetRoot()["a"]!["b"] = 101;
        store.List("list")[0].NotNull().AsValue().GetValue<int>().Be(1);
        store.List("a").Count.Be(1);

        store.GetValue<int>("a:b").Be(1);
        store.IsModified.BeFalse();
    }

    [Fact]
    public void CancelAndAcceptChanges()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

        store.SetValue("JobName", "changed");
        store.Cancel();
        store.GetValue<string>("JobName").Be("job1");
        store.IsModified.BeFalse();

        store.SetValue("JobName", "accepted");
        store.AcceptChanges();
        store.IsModified.BeFalse();

        store.SetValue("JobName", "other");
        store.Cancel();
        store.GetValue<string>("JobName").Be("accepted");
    }

    [Fact]
    public void CheckpointRestoreAndCommit()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());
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
    public void CheckpointSnapshotIsIsolatedFromLaterChanges()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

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
        var store = new JsonDataStore<Settings>(CreateSettings());

        store.Checkpoint("a");
        store.SetValue("JobName", "a1");
        store.Checkpoint("b");
        store.SetValue("JobName", "b1");
        store.Checkpoint();
        store.SetValue("JobName", "c1");
        store.CheckpointCount.Be(3);

        Verify.Throws<ArgumentException>(() => store.Checkpoint("a"));
        Verify.Throws<ArgumentException>(() => store.Restore("missing"));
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
        var store = new JsonDataStore<Settings>(CreateSettings());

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
    public void InnerCheckpointScopeIsNoOpAfterOuterUnwind()
    {
        var store = new JsonDataStore<Settings>(CreateSettings());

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
    public async Task ConcurrentReadsAndWritesAreSafe()
    {
        const int count = 1000;
        var store = new JsonDataStore(new JsonObject());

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
}
