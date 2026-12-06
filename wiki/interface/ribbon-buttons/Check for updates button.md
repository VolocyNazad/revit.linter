---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Кнопка проверки обновлений|Русский]]

# Check for updates button

The **Updates** button starts the standalone Revit Linter updater in manual mode. Manual checks ignore the 24-hour automatic-check interval and report both an up-to-date result and a failure.

Revit Linter also checks silently at every Revit start. When a newer stable release exists, a dialog offers:

- **Close** — asks again at the next start;
- **Skip this update** — hides that release until a newer stable version is published;
- **Update** — opens the GitHub release page in the browser.

When a newer release is available, Windows shows a local notification with:

- **Download** — fetches the MSI from the matching GitHub release and shows the downloaded file in Explorer;
- **What's new** — opens the release page;
- **Later** — allows the same release to be offered after the next scheduled check;
- **Skip this version** — suppresses that release until a newer stable version is published.

Downloading does not start the installer; installation remains an explicit user action. Notifications are skipped when Windows does not support them, they are disabled, or the updater is running elevated.

If the updater executable is missing, Revit Linter asks you to repair or reinstall the application.

[[Ribbon buttons|← Ribbon buttons]]

[[Documentation|← Documentation index]]
