using Revit.Linter.PreviewFeaturesPresenter.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>Covers the stored preview-feature mode and the change it publishes.</summary>
public sealed class PreviewFeaturesModeTests
{
    [Fact]
    public void Enabling_the_mode_is_remembered_and_notifies_once()
    {
        var store = new TestStore();
        var mode = new PreviewFeaturesMode(store);
        int changes = 0;
        mode.Changed += (_, _) => changes++;

        mode.SetEnabled(true);

        Assert.True(mode.IsEnabled);
        Assert.True(store.CurrentValue.IsEnabled);
        Assert.Equal(1, changes);

        mode.SetEnabled(true);
        Assert.Equal(1, changes);

        mode.SetEnabled(false);
        Assert.False(mode.IsEnabled);
        Assert.False(store.CurrentValue.IsEnabled);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void A_fresh_store_starts_with_the_mode_off()
    {
        var mode = new PreviewFeaturesMode(new TestStore());

        Assert.False(mode.IsEnabled);
    }
}
