using Microsoft.Win32;
using Revit.Linter.BatchCheckPresenter.Abstractions.Services;
using Revit.Linter.BatchCheckPresenter.Infrastructure;

namespace Revit.Linter.BatchCheckPresenter.Services;

/// <summary>Shows the standard Windows dialogs for family files and folders.</summary>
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

    public IReadOnlyList<string> ShowFolderDialog(string title) => ShellFolderDialog.Pick(title);
}
