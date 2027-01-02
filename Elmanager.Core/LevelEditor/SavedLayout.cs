using System;
using System.Collections.Generic;
using System.Linq;

namespace Elmanager.LevelEditor;

public sealed record SavedLayout(SavedView? View, SavedSplit? Split)
{
    public SavedLayout? KeepTabs(Predicate<int> isAvailable)
    {
        if (Split is { } split)
        {
            var first = split.First?.KeepTabs(isAvailable);
            var second = split.Second?.KeepTabs(isAvailable);
            return first is null || second is null
                ? first ?? second
                : new SavedLayout(null, split with { First = first, Second = second });
        }

        var tabs = View?.Tabs?.Where(tab => isAvailable(tab)).Distinct().ToList();
        return View is null || tabs is null or []
            ? null
            : new SavedLayout(View with { Tabs = tabs }, null);
    }
}

public sealed record SavedView(List<int>? Tabs, int SelectedTab, bool IsActive);

public sealed record SavedSplit(bool IsVertical, double Ratio, SavedLayout? First, SavedLayout? Second);
