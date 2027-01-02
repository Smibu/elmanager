using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Layout;

namespace Elmanager.SLE.UI;

internal sealed class SplitLayout<T>(T firstItem) where T : class
{
    private Node _root = new Leaf(firstItem);

    public IReadOnlyList<T> Items => GetItems(_root).ToList();

    public IReadOnlyList<Branch> Branches => GetBranches(_root).ToList();

    public void Split(T item, Orientation orientation, T newItem, double ratio = 0.5, bool newItemFirst = false)
    {
        if (!Items.Contains(item))
        {
            throw new ArgumentException("The item to split is not in the layout.", nameof(item));
        }

        var (first, second) = newItemFirst ? (newItem, item) : (item, newItem);
        _root = Replace(_root, item, new Branch(orientation, ratio, new Leaf(first), new Leaf(second)));
    }

    public void Remove(T item)
    {
        if (_root is Leaf)
        {
            throw new InvalidOperationException("The last item cannot be removed.");
        }

        _root = Without(_root, item);
    }

    public TResult Aggregate<TResult>(Func<T, TResult> onItem, Func<Branch, TResult, TResult, TResult> onBranch) =>
        Aggregate(_root, onItem, onBranch);

    public Dictionary<T, Rect> Arrange(Rect bounds, double gap)
    {
        var result = new Dictionary<T, Rect>();
        Arrange(_root, bounds, gap, result);
        return result;
    }

    private static void Arrange(Node node, Rect bounds, double gap, Dictionary<T, Rect> result)
    {
        switch (node)
        {
            case Leaf leaf:
                result[leaf.Item] = bounds;
                break;
            case Branch branch:
                branch.Arrange(bounds, gap);
                Arrange(branch.First, branch.FirstBounds, gap, result);
                Arrange(branch.Second, branch.SecondBounds, gap, result);
                break;
        }
    }

    private static Node Replace(Node node, T item, Node replacement)
    {
        switch (node)
        {
            case Leaf leaf:
                return ReferenceEquals(leaf.Item, item) ? replacement : node;
            case Branch branch:
                branch.First = Replace(branch.First, item, replacement);
                branch.Second = Replace(branch.Second, item, replacement);
                return node;
        }

        return node;
    }

    private static Node Without(Node node, T item)
    {
        if (node is not Branch branch)
        {
            return node;
        }

        if (IsLeafOf(branch.First, item))
        {
            return branch.Second;
        }

        if (IsLeafOf(branch.Second, item))
        {
            return branch.First;
        }

        branch.First = Without(branch.First, item);
        branch.Second = Without(branch.Second, item);
        return node;
    }

    private static bool IsLeafOf(Node node, T item) => node is Leaf leaf && ReferenceEquals(leaf.Item, item);

    private static TResult Aggregate<TResult>(
        Node node, Func<T, TResult> onItem, Func<Branch, TResult, TResult, TResult> onBranch) => node switch
        {
            Leaf leaf => onItem(leaf.Item),
            Branch branch => onBranch(
                branch,
                Aggregate(branch.First, onItem, onBranch),
                Aggregate(branch.Second, onItem, onBranch))
        };

    private static IEnumerable<T> GetItems(Node node) => node switch
    {
        Leaf leaf => [leaf.Item],
        Branch branch => GetItems(branch.First).Concat(GetItems(branch.Second))
    };

    private static IEnumerable<Branch> GetBranches(Node node) => node switch
    {
        Leaf => [],
        Branch branch => GetBranches(branch.First).Concat(GetBranches(branch.Second)).Prepend(branch)
    };

    internal union Node(Leaf, Branch);

    internal sealed record Leaf(T Item);

    internal sealed class Branch(Orientation orientation, double ratio, Node first, Node second)
    {
        private const double MinRatio = 0.1;
        private Rect _bounds;
        private double _gap;

        public Orientation Orientation { get; } = orientation;
        public double Ratio { get; private set; } = Math.Clamp(ratio, MinRatio, 1 - MinRatio);
        public Node First { get; set; } = first;
        public Node Second { get; set; } = second;
        public Rect FirstBounds { get; private set; }
        public Rect GapBounds { get; private set; }
        public Rect SecondBounds { get; private set; }

        public void Arrange(Rect bounds, double gap)
        {
            _bounds = bounds;
            _gap = gap;
            if (Orientation == Orientation.Horizontal)
            {
                var available = Math.Max(0, bounds.Width - gap);
                var width = Math.Round(available * Ratio);
                FirstBounds = bounds.WithWidth(width);
                GapBounds = new Rect(bounds.X + width, bounds.Y, gap, bounds.Height);
                SecondBounds = new Rect(bounds.X + width + gap, bounds.Y, available - width, bounds.Height);
            }
            else
            {
                var available = Math.Max(0, bounds.Height - gap);
                var height = Math.Round(available * Ratio);
                FirstBounds = bounds.WithHeight(height);
                GapBounds = new Rect(bounds.X, bounds.Y + height, bounds.Width, gap);
                SecondBounds = new Rect(bounds.X, bounds.Y + height + gap, bounds.Width, available - height);
            }
        }

        public void MoveGapTo(Point position)
        {
            var (offset, length) = Orientation == Orientation.Horizontal
                ? (position.X - _bounds.X, _bounds.Width)
                : (position.Y - _bounds.Y, _bounds.Height);
            var available = length - _gap;
            if (available > 0)
            {
                Ratio = Math.Clamp((offset - (_gap / 2)) / available, MinRatio, 1 - MinRatio);
            }
        }
    }
}
