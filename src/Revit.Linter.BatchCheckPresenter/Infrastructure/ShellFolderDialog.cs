using System.Runtime.InteropServices;

namespace Revit.Linter.BatchCheckPresenter.Infrastructure;

/// <summary>Shows the Windows folder picker and returns the selected folders.</summary>
/// <remarks>
/// The shell dialog on Windows Vista and later selects several folders at once. The WPF folder dialog that
/// wraps it exists only in .NET 8, so the shell interface is used directly, and Revit 2021 to 2024 select
/// folders the same way as the newer versions.
/// </remarks>
internal static class ShellFolderDialog
{
    private const uint PickFolders = 0x00000020;
    private const uint ForceFileSystem = 0x00000040;
    private const uint AllowMultiSelect = 0x00000200;
    private const uint PathMustExist = 0x00000800;
    private const uint FileSystemPath = 0x80058000;

    /// <summary>Shows the folder picker.</summary>
    /// <param name="title">The title of the dialog.</param>
    /// <returns>The selected folder paths, or an empty list when the user cancels.</returns>
    public static IReadOnlyList<string> Pick(string title)
    {
        IFileOpenDialog? dialog = null;
        IShellItemArray? results = null;
        try
        {
            dialog = (IFileOpenDialog)new FileOpenDialog();
            dialog.GetOptions(out uint options);
            dialog.SetOptions(options | PickFolders | ForceFileSystem | AllowMultiSelect | PathMustExist);
            dialog.SetTitle(title);
            if (dialog.Show(IntPtr.Zero) != 0) return [];

            dialog.GetResults(out results);
            results.GetCount(out uint count);
            List<string> folders = [with(capacity: (int)count)];
            for (uint index = 0; index < count; index++)
            {
                results.GetItemAt(index, out IShellItem item);
                try
                {
                    item.GetDisplayName(FileSystemPath, out IntPtr name);
                    try
                    {
                        string? path = Marshal.PtrToStringUni(name);
                        if (!string.IsNullOrWhiteSpace(path)) folders.Add(path);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(name);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(item);
                }
            }

            return folders;
        }
        catch (COMException)
        {
            return [];
        }
        finally
        {
            if (results is not null) Marshal.ReleaseComObject(results);
            if (dialog is not null) Marshal.ReleaseComObject(dialog);
        }
    }

#pragma warning disable S3260 // The COM class is cast to its interface; a sealed class cannot be cast.
    [ComImport]
    [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialog
    {
    }
#pragma warning restore S3260

    [ComImport]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);

        void GetParent(out IShellItem ppsi);

        void GetDisplayName(uint sigdnName, out IntPtr ppszName);

        void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

        void Compare(IShellItem psi, uint hint, out int piOrder);
    }

    [ComImport]
    [Guid("b63ea76d-1f85-456f-a19c-48159efa858b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemArray
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppvOut);

        void GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);

        void GetPropertyDescriptionList(IntPtr keyType, ref Guid riid, out IntPtr ppv);

        void GetAttributes(int attribFlags, uint sfgaoMask, out uint psfgaoAttribs);

        void GetCount(out uint pdwNumItems);

        void GetItemAt(uint dwIndex, out IShellItem ppsi);

        void EnumItems(out IntPtr ppenumShellItems);
    }

    // The methods before GetResults belong to IFileDialog and keep its vtable order; the shell calls them
    // through the interface pointer, so a missing or reordered method would call the wrong entry point.
    [ComImport]
    [Guid("d57c7288-d4ad-4768-be02-9d969532d960")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig]
        int Show(IntPtr parent);

        void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);

        void SetFileTypeIndex(uint iFileType);

        void GetFileTypeIndex(out uint piFileType);

        void Advise(IntPtr pfde, out uint pdwCookie);

        void Unadvise(uint dwCookie);

        void SetOptions(uint fos);

        void GetOptions(out uint pfos);

        void SetDefaultFolder(IShellItem psi);

        void SetFolder(IShellItem psi);

        void GetFolder(out IShellItem ppsi);

        void GetCurrentSelection(out IShellItem ppsi);

        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        void GetFileName(out IntPtr pszName);

        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);

        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);

        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);

        void GetResult(out IShellItem ppsi);

        void AddPlace(IShellItem psi, int fdap);

        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);

        void Close(int hr);

        void SetClientGuid(ref Guid guid);

        void ClearClientData();

        void SetFilter(IntPtr pFilter);

        void GetResults(out IShellItemArray ppenum);

        void GetSelectedItems(out IShellItemArray ppsai);
    }
}
