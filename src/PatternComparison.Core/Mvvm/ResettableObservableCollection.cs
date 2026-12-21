using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace PatternComparison.Core.Mvvm;

/// <summary>
/// ObservableCollection that replaces its contents with one Reset notification.
/// The collection instance remains stable for WPF bindings.
/// </summary>
public sealed class ResettableObservableCollection<T> : ObservableCollection<T>
{
    public void ReplaceAll(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (ReferenceEquals(items, this)) return;

        CheckReentrancy();
        Items.Clear();
        for (var index = 0; index < items.Count; index++)
        {
            Items.Add(items[index]);
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
