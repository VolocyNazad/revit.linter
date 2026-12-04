using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the permanent suppressions behind "Don't show again": a notice is shown until the user suppresses it,
/// and the remembered identity keeps it hidden after that.
/// </summary>
public sealed class SuppressedNoticesTests
{
    [Fact]
    public void A_notice_is_shown_until_the_user_suppresses_it()
    {
        var store = new TestStore();
        var notices = new SuppressedNotices(store);

        Assert.False(notices.IsSuppressed("preview-warning"));

        notices.Suppress("preview-warning");

        Assert.True(notices.IsSuppressed("preview-warning"));
        Assert.False(notices.IsSuppressed("another-warning"));
    }

    [Fact]
    public void Suppressing_the_same_notice_twice_keeps_one_entry()
    {
        var store = new TestStore();
        var notices = new SuppressedNotices(store);

        notices.Suppress("preview-warning");
        notices.Suppress("preview-warning");

        Assert.Equal(["preview-warning"], store.CurrentValue.Ids);
    }

    [Fact]
    public void An_empty_identity_is_ignored()
    {
        var store = new TestStore();
        var notices = new SuppressedNotices(store);

        notices.Suppress(string.Empty);

        Assert.False(notices.IsSuppressed(string.Empty));
        Assert.Empty(store.CurrentValue.Ids);
    }

    private sealed class TestStore : IValueStore<SuppressedNoticesSettings>
    {
        public SuppressedNoticesSettings CurrentValue { get; set; } = new();

        public IDisposable OnChange(Action<SuppressedNoticesSettings> listener) => new Subscription();

        public void Update(Action<SuppressedNoticesSettings> change) => change(CurrentValue);

        private sealed class Subscription : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
