using Revit.Linter.Infrastructure.Services;

namespace Revit.Linter.Tests;

/// <summary>
/// Covers the counter that keeps the documents a batch check opens unseen by the panes and a guided session.
/// </summary>
public sealed class DocumentEventSuppressionTests
{
    [Fact]
    public void Events_stay_suppressed_until_the_last_scope_ends()
    {
        var suppression = new DocumentEventSuppression();

        Assert.False(suppression.IsActive);

        IDisposable first = suppression.Suppress();
        IDisposable second = suppression.Suppress();
        Assert.True(suppression.IsActive);

        first.Dispose();
        Assert.True(suppression.IsActive);

        second.Dispose();
        Assert.False(suppression.IsActive);
    }

    [Fact]
    public void A_scope_can_be_disposed_twice()
    {
        var suppression = new DocumentEventSuppression();
        IDisposable scope = suppression.Suppress();

        scope.Dispose();
        scope.Dispose();

        Assert.False(suppression.IsActive);
    }

    [Fact]
    public void An_extra_release_does_not_suppress_later_events()
    {
        var suppression = new DocumentEventSuppression();
        IDisposable scope = suppression.Suppress();
        scope.Dispose();
        scope.Dispose();

        using IDisposable later = suppression.Suppress();

        Assert.True(suppression.IsActive);
    }
}
