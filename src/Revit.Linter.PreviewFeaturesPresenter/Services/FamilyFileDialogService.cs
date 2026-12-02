using Microsoft.Win32;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Shows the standard Windows open-file dialog for family files.</summary>
internal sealed class FamilyFileDialogService : IFamilyFileDialogService
{
    public IReadOnlyList<string> ShowOpenDialog(string title, string filter)
    {
        OpenFileDialog dialog = new()
        {
            CheckFileExists = true,
            Multiselect = true,
            Title = title,
            Filter = filter,
        };

        return dialog.ShowDialog() == true ? dialog.FileNames : [];
    }
}
