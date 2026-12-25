using System.Collections;
using Toolbox.Tools;
using Toolbox.Types;

namespace Toolbox.test.Types;

public class TreeNodeTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateEmptyRoot()
    {
        var subject = new TreeNode<string>();

        subject.Value.BeNull();
        subject.Parent.BeNull();
        subject.Children.Count.Be(0);
        subject.IsRoot.BeTrue();
        subject.IsLeaf.BeTrue();
    }

    [Fact]
    public void ValueConstructor_ShouldCreateRootWithValue()
    {
        var subject = new TreeNode<string>("root");

        subject.Value.Be("root");
        subject.Parent.BeNull();
        subject.IsRoot.BeTrue();
        subject.IsLeaf.BeTrue();
    }

    [Fact]
    public void ParentConstructor_ShouldCreateLeafWithParent()
    {
        var parent = new TreeNode<string>("parent");
        var subject = new TreeNode<string>(parent, "child");

        ReferenceEquals(parent, subject.Parent).BeTrue();
        subject.Value.Be("child");
        subject.IsRoot.BeFalse();
        subject.IsLeaf.BeTrue();
    }

    [Fact]
    public void ParentAndChildrenConstructor_ShouldCopyChildren()
    {
        var parent = new TreeNode<string>("parent");
        var child = new TreeNode<string>("child");
        var children = new List<TreeNode<string>> { child };

        var subject = new TreeNode<string>(parent, "subject", children);
        children.Clear();

        ReferenceEquals(parent, subject.Parent).BeTrue();
        subject.Value.Be("subject");
        subject.Children.Count.Be(1);
        ReferenceEquals(child, subject.Children[0]).BeTrue();
        subject.IsLeaf.BeFalse();
    }

    [Fact]
    public void ParentConstructors_ShouldThrow_WhenParentIsNull()
    {
        Verify.Throws<ArgumentNullException>(() => new TreeNode<string>(null!, "child"));
        Verify.Throws<ArgumentNullException>(() => new TreeNode<string>(null!, "child", []));
    }

    [Fact]
    public void CollectionInitializer_ShouldAddValuesAndNodes()
    {
        var sourceNode = new TreeNode<string>("4")
        {
            "4-1",
            "4-2"
        };

        var subject = new TreeNode<string>
        {
            "1",
            "2",
            "3",
            sourceNode
        };

        subject.Children.Select(x => x.Value).ToArray().Be(["1", "2", "3", "4"]);
        subject.Children.All(x => ReferenceEquals(subject, x.Parent)).BeTrue();
        subject.Children[3].Children.Select(x => x.Value).ToArray().Be(["4-1", "4-2"]);
        ReferenceEquals(sourceNode, subject.Children[3]).BeFalse();
    }

    [Fact]
    public void AddValue_ShouldReturnAddedChild()
    {
        var subject = new TreeNode<string>("root");

        TreeNode<string> child = subject.Add("child");

        subject.Children.Count.Be(1);
        ReferenceEquals(child, subject.Children[0]).BeTrue();
        ReferenceEquals(subject, child.Parent).BeTrue();
        child.Value.Be("child");
    }

    [Fact]
    public void AddNode_ShouldCloneNodeWithNewParent()
    {
        var subject = new TreeNode<string>("root");
        var grandchild = new TreeNode<string>("grandchild");
        var source = new TreeNode<string>("child") { grandchild };

        TreeNode<string> child = subject.Add(source);

        ReferenceEquals(source, child).BeFalse();
        subject.Children.Count.Be(1);
        ReferenceEquals(child, subject.Children[0]).BeTrue();
        ReferenceEquals(subject, child.Parent).BeTrue();
        child.Value.Be("child");
        child.Children.Count.Be(1);
        ReferenceEquals(source.Children[0], child.Children[0]).BeTrue();
        source.Parent.BeNull();
    }

    [Fact]
    public void AddNode_ShouldThrow_WhenNodeIsNull()
    {
        var subject = new TreeNode<string>();

        Verify.Throws<ArgumentNullException>(() => subject.Add((TreeNode<string>)null!));
    }

    [Fact]
    public void Remove_ShouldRemoveNodeFromParent()
    {
        var parent = new TreeNode<string>("parent");
        TreeNode<string> subject = parent.Add("child");

        subject.Remove();

        parent.Children.Count.Be(0);
    }

    [Fact]
    public void WithParent_ShouldReturnCopyWithSpecifiedParent()
    {
        var originalParent = new TreeNode<string>("original");
        var newParent = new TreeNode<string>("new");
        var subject = new TreeNode<string>(originalParent, "child", [new TreeNode<string>("grandchild")]);

        TreeNode<string> result = subject.WithParent(newParent);

        ReferenceEquals(subject, result).BeFalse();
        ReferenceEquals(newParent, result.Parent).BeTrue();
        result.Value.Be(subject.Value);
        result.Children.Be(subject.Children);
        ReferenceEquals(subject.Children, result.Children).BeFalse();
    }

    [Fact]
    public void WithParent_ShouldThrow_WhenParentIsNull()
    {
        var subject = new TreeNode<string>("child");

        Verify.Throws<ArgumentNullException>(() => subject.WithParent(null!));
    }

    [Fact]
    public void Enumerators_ShouldEnumerateChildren()
    {
        var subject = new TreeNode<string> { "first", "second" };

        using IEnumerator<TreeNode<string>> genericEnumerator = subject.GetEnumerator();
        var genericValues = subject.Select(x => x.Value).ToArray();
        var nonGenericValues = new List<string?>();

        foreach (TreeNode<string> child in (IEnumerable)subject)
        {
            nonGenericValues.Add(child.Value);
        }

        genericEnumerator.MoveNext().BeTrue();
        genericValues.Be(["first", "second"]);
        nonGenericValues.ToArray().Be(genericValues);
    }

    [Fact]
    public void Operators_ShouldAddAndRemoveChild()
    {
        var parent = new TreeNode<string>("parent");

        TreeNode<string> addResult = parent + "child";
        parent.Children.Count.Be(1);
        TreeNode<string> child = parent.Children[0];
        TreeNode<string> removeResult = -child;

        ReferenceEquals(parent, addResult).BeTrue();
        ReferenceEquals(child, removeResult).BeTrue();
        parent.Children.Count.Be(0);
    }
}
