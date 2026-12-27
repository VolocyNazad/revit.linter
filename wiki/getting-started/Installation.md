---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Установка|Русский]]

Revit Linter installs for the current user from one MSI and updates itself through a separate updater.

## Windows

1. Close Revit.
2. Open the [Revit Linter releases](https://github.com/VolocyNazad/revit.linter/releases) page.
3. Download the Revit Linter MSI installer.
4. Run the installer, review the detected Revit versions, and adjust the selected components if needed.

    ![The installer shows the detected Revit versions](assets/installation-versions.png)

5. Start Revit and find the commands on the **Diagnostics** ribbon tab.

The single per-user installer includes Revit 2021 through 2027 builds and the shared updater. It does not require elevation. Application files are installed under the current user's local application data, while Revit manifests are registered separately for each supported year.

Setup cannot update Revit Linter while Revit is running: Windows does not let it replace files that Revit keeps open. Setup stops without changing anything and asks you to close Revit and run it again. Upgrades preserve the previous component selection where Windows Installer can migrate it.

When an update notification's **Download** action is used, the updater saves the MSI and opens Explorer with the file selected. Setup is not started automatically. Close Revit and run the MSI explicitly.

At Revit startup, Revit Linter asks the separate updater whether a newer stable release exists. When one does, a dialog offers:

- **Close** — asks again at the next Revit start;
- **Skip this update** — hides that release from this dialog and from Windows notifications until a newer stable version is published;
- **Update** — opens the GitHub release page in the default browser.

Downloading and installing remain explicit user actions. The startup prompt follows the same check settings and is not shown when checks are disabled.

The updater offers stable releases only. Preview builds are published as pre-releases on the [Revit Linter releases](https://github.com/VolocyNazad/revit.linter/releases) page for testing and are never offered by the updater. Installing a preview replaces the installed build of the same target version on the machine; installing the stable release of that version later replaces the preview.

## Troubleshooting

- If the **Diagnostics** tab is missing, close every Revit process and run the installer again.
- Make sure the Revit version you opened is one of the supported versions listed above.
- If a panel is hidden, use the [[Ribbon buttons|ribbon buttons]] to show it again.

[[Quick start|Continue to Quick start →]]

[[Documentation|← Documentation index]]
