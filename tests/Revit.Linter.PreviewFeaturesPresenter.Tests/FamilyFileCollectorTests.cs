using Revit.Linter.PreviewFeaturesPresenter.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>Covers the folder walk that turns a selected folder into family files.</summary>
public sealed class FamilyFileCollectorTests
{
    [Fact]
    public void Collect_reads_family_files_and_follows_subfolders_only_when_asked()
    {
        string root = Path.Combine(Path.GetTempPath(), "revit-linter-" + Guid.NewGuid().ToString("N"));
        string subfolder = Path.Combine(root, "Sub");
        Directory.CreateDirectory(subfolder);
        try
        {
            File.WriteAllText(Path.Combine(root, "Door.rfa"), string.Empty);
            File.WriteAllText(Path.Combine(root, "Note.txt"), string.Empty);
            File.WriteAllText(Path.Combine(subfolder, "Window.rfa"), string.Empty);

            IReadOnlyList<string> topLevel = FamilyFileCollector.Collect(root, includeSubfolders: false);
            IReadOnlyList<string> all = FamilyFileCollector.Collect(root, includeSubfolders: true);

            Assert.Single(topLevel);
            Assert.EndsWith("Door.rfa", topLevel[0], StringComparison.OrdinalIgnoreCase);
            Assert.Equal(2, all.Count);
            Assert.Contains(all, path => path.EndsWith("Window.rfa", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
