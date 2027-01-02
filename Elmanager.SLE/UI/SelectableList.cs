using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Elmanager.SLE.UI;

internal sealed class SelectableList<T> where T : class
{
    private readonly ObservableCollection<T> _items;

    public SelectableList(IEnumerable<T> items, T selected)
    {
        _items = new ObservableCollection<T>(items);
        Items = new ReadOnlyObservableCollection<T>(_items);
        Selected = GetExisting(selected);
    }

    public event Action? Changed;

    public ReadOnlyObservableCollection<T> Items { get; }
    public T Selected { get; private set; }
    public bool IsChanging { get; private set; }

    public void Select(T item)
    {
        GetExisting(item);
        Change(() => Selected = item);
    }

    public void Insert(int index, T item) => Change(() => _items.Insert(index, item));

    public void Move(T item, int index)
    {
        GetExisting(item);
        Change(() => _items.Move(_items.IndexOf(item), index));
    }

    public void Remove(T item)
    {
        GetExisting(item);
        var selected = ReferenceEquals(item, Selected) ? GetReplacement(item) : Selected;
        Change(() =>
        {
            Selected = selected;
            _items.Remove(item);
        });
    }

    public T GetReplacement(T item)
    {
        if (_items.Count == 1)
        {
            throw new InvalidOperationException("The last item cannot be replaced.");
        }

        var index = _items.IndexOf(GetExisting(item));
        return _items[index + 1 < _items.Count ? index + 1 : index - 1];
    }

    private T GetExisting(T item) =>
        _items.Contains(item) ? item : throw new ArgumentException("The item is not in the list.", nameof(item));

    private void Change(Action change)
    {
        IsChanging = true;
        try
        {
            change();
            Changed?.Invoke();
        }
        finally
        {
            IsChanging = false;
        }
    }
}
