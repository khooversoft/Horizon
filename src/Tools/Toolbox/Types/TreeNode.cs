using System.Collections;
using System.Diagnostics;
using Toolbox.Extensions;
using Toolbox.Tools;

namespace Toolbox.Types;

/// <summary>
/// Represents a node with a value, an optional parent, and an ordered, mutable list of children.
/// <para>
/// A root has no parent; a leaf has no children. The default constructor creates a root with the default value of
/// <typeparamref name="T"/>. A constructor supplied with a parent sets the parent reference but does not add the node
/// to that parent's children.
/// </para>
/// <para>
/// <c>Add(value)</c> creates and adds a child with this node as its parent. <c>Add(node)</c> adds a shallow copy of the
/// supplied node with this node as its parent. <c>WithParent</c> similarly creates a shallow copy but does not add it to
/// the parent. Both copies have a new child list containing the original child references; those children's parent
/// references are not changed. The constructor accepting children also copies the list without changing those references.
/// </para>
/// <para>
/// <c>Remove()</c> removes this node from its parent's child list and clears its parent reference; it requires a non-null
/// parent. Enumeration visits only the immediate children, in list order. The <c>+</c> operator adds a value and returns
/// the original node; unary <c>-</c> removes the node and returns it.
/// </para>
/// <para>
/// <see cref="Children"/> is directly mutable. Callers are responsible for maintaining consistent parent-child
/// relationships and avoiding cycles, especially when sharing children through shallow copies. Concurrent access and
/// mutation require external synchronization.
/// </para>
/// </summary>
/// <typeparam name="T">The type of value stored in the node.</typeparam>
[DebuggerDisplay("Value={Value}, IsRoot={IsRoot}, IsLeaf={IsLeaf}")]
public class TreeNode<T> : IEnumerable<TreeNode<T>>
{
    public TreeNode() { }
    public TreeNode(T? value) { Value = value; }
    public TreeNode(TreeNode<T> parent, T? value) => (Parent, Value) = (parent.NotNull(), value);

    public TreeNode(TreeNode<T> parent, T? value, IEnumerable<TreeNode<T>> children)
    {
        Parent = parent.NotNull();
        Value = value;
        Children = children.ToList();
    }

    public TreeNode<T>? Parent { get; private set; }
    public T? Value { get; }
    public List<TreeNode<T>> Children { get; } = new List<TreeNode<T>>();
    public bool IsRoot => Parent == null;
    public bool IsLeaf => Children.Count == 0;

    public TreeNode<T> Add(T value)
    {
        var node = new TreeNode<T>(this, value);
        Children.Add(node);
        return node;
    }

    public TreeNode<T> Add(TreeNode<T> node)
    {
        node = node.NotNull().WithParent(this);
        Children.Add(node);
        return node;
    }

    public void Remove()
    {
        Parent.NotNull("Parent is is null");
        Parent.Children.Remove(this);
        Parent = null;
    }

    public TreeNode<T> WithParent(TreeNode<T> parent) => new TreeNode<T>(parent, Value, Children);

    public IEnumerator<TreeNode<T>> GetEnumerator() => Children.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static TreeNode<T> operator +(TreeNode<T> subject, T value) => subject.Action(x => x.Add(value));
    public static TreeNode<T> operator -(TreeNode<T> subject) => subject.Action(x => x.Remove());
}