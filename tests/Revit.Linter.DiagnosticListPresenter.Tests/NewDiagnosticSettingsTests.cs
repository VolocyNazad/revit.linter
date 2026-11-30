using Revit.Linter.DiagnosticListPresenter.Models;

namespace Revit.Linter.DiagnosticListPresenter.Tests;

/// <summary>Covers the record of the built-in diagnostics that were offered and seen.</summary>
public sealed class NewDiagnosticSettingsTests
{
    [Fact]
    public void Forget_removes_the_codes_from_every_list()
    {
        NewDiagnosticSettings settings = new()
        {
            KnownCodes = ["DOC001", "DEV001", "DOC002"],
            PendingCodes = ["DEV001", "DOC003"],
            PendingPreviewCodes = ["DEV002"],
            PreviewIntroducedCodes = ["DEV002", "DOC009"],
        };

        settings.Forget(["DEV001", "DEV002"]);

        Assert.Equal(["DOC001", "DOC002"], settings.KnownCodes);
        Assert.Equal(["DOC003"], settings.PendingCodes);
        Assert.Empty(settings.PendingPreviewCodes);
        Assert.Equal(["DOC009"], settings.PreviewIntroducedCodes);
    }

    [Fact]
    public void Forget_keeps_the_other_codes_untouched()
    {
        NewDiagnosticSettings settings = new()
        {
            KnownCodes = ["DOC001"],
            PendingCodes = ["DOC002"],
            PendingPreviewCodes = ["DOC003"],
            PreviewIntroducedCodes = ["DOC004"],
        };

        settings.Forget(["DEV001"]);

        Assert.Equal(["DOC001"], settings.KnownCodes);
        Assert.Equal(["DOC002"], settings.PendingCodes);
        Assert.Equal(["DOC003"], settings.PendingPreviewCodes);
        Assert.Equal(["DOC004"], settings.PreviewIntroducedCodes);
    }
}
