using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Revit.Linter.DiagnosticReportPresenter.Infrastructure;

/// <summary>
/// An observable collection that can take many items with a single change notification.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
internal sealed class BatchObservableCollection<T> : ObservableCollection<T>
{
    private const int IndividualRemovalLimit = 10;

    public BatchObservableCollection()
    {
    }

    public BatchObservableCollection(IEnumerable<T> items) : base(items)
    {
    }

    /// <summary>
    /// Appends the items and raises one <see cref="NotifyCollectionChangedAction.Reset"/> notification.
    /// </summary>
    /// <remarks>
    /// A bound collection view re-reads the whole collection on a reset, so this pays off for large
    /// batches and is wasteful for a few items.
    /// </remarks>
    public void AddRange(IReadOnlyCollection<T> items)
    {
        if (items.Count == 0) return;

        CheckReentrancy();
        foreach (T item in items)
            Items.Add(item);

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>
    /// Removes the items and raises one <see cref="NotifyCollectionChangedAction.Reset"/> notification.
    /// </summary>
    /// <remarks>
    /// A row change can name many rows at once; removing them one by one makes the sorted collection
    /// view handle every row separately, which takes quadratic time on a large report.
    /// </remarks>
    public void RemoveRange(IReadOnlyCollection<T> items)
    {
        if (items.Count == 0) return;

        // A few rows are cheaper to remove one by one: the sorted view handles a small incremental
        // change better than a reset that makes it read the whole collection again.
        if (items.Count <= IndividualRemovalLimit)
        {
            foreach (T item in items)
                Remove(item);
            return;
        }

        CheckReentrancy();
        HashSet<T> removeSet = [.. items];
        bool removed = false;
        for (int index = Items.Count - 1; index >= 0; index--)
        {
            if (!removeSet.Contains(Items[index])) continue;

            Items.RemoveAt(index);
            removed = true;
        }

        if (!removed) return;

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}