using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Elmanager.LevelEditor;

public sealed record SavedLayout(SavedNode Root, int ActiveView)
{
    public SavedLayout? KeepTabs(Predicate<int> isAvailable)
    {
        if (Root.KeepTabs(isAvailable) is not { } root)
        {
            return null;
        }

        var activeView = Root.Views.Take(ActiveView).Count(view => view.Tabs.Exists(isAvailable));
        return new SavedLayout(root, Math.Min(activeView, root.Views.Count() - 1));
    }
}

[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
public union SavedNode(SavedNode.View, SavedNode.Split)
{
    [JsonIgnore]
    public IEnumerable<View> Views => this switch
    {
        View view => [view],
        Split split => split.First.Views.Concat(split.Second.Views)
    };

    public SavedNode? KeepTabs(Predicate<int> isAvailable) => this switch
    {
        View view => KeepTabs(view, isAvailable),
        Split split => KeepTabs(split, isAvailable)
    };

    private static SavedNode? KeepTabs(View view, Predicate<int> isAvailable)
    {
        var tabs = view.Tabs.FindAll(isAvailable).Distinct().ToList();
        if (tabs is [])
        {
            return null;
        }

        return new View(tabs, tabs.Contains(view.SelectedTab) ? view.SelectedTab : tabs[0]);
    }

    private static SavedNode? KeepTabs(Split split, Predicate<int> isAvailable)
    {
        var first = split.First.KeepTabs(isAvailable);
        var second = split.Second.KeepTabs(isAvailable);
        return first is { } keptFirst && second is { } keptSecond
            ? split with { First = keptFirst, Second = keptSecond }
            : first ?? second;
    }

    public sealed record View(List<int> Tabs, int SelectedTab);

    public sealed record Split(bool IsVertical, double Ratio, SavedNode First, SavedNode Second);
}
