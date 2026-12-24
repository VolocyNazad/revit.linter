---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Триггеры проверок|Русский]]

# Diagnostic triggers

Triggers start checks by themselves while Revit is running: on a schedule or on a document event. A triggered run only builds and writes a report to the configured destinations; it does not change the findings shown in the panes. The feature is part of the [[Experimental features|experimental features]] and works only while the experimental-feature mode is on.

The triggers live in their own optional file next to `diagnostics.config.yaml` in the [[Configuration file locations|configuration folder]] of the current Revit version:

`Documents\Revit Linter\<year>\triggers.config.yaml`

A missing file means no triggers are active. The app watches the file and reloads it after you edit it. An invalid trigger is skipped and logged; the other triggers keep working. Configuration problems and triggers skipped because their document formula or time source cannot be compiled are shown by an inline notification in the Schedule pane and disappear after the file is fixed. Trigger names must be unique within a file (ignoring case); triggers with a duplicate name are skipped. A file with a version other than `1` or with invalid `defaults` is ignored. The app also reads `examples\triggers.config.yaml` after your file; the welcome window can install it there from the **Diagnostic triggers** part of the **Load examples** step.

## Schedule pane

With the experimental-feature mode on, the shared **Show/Hide** button on the **Panes** ribbon panel opens the Schedule pane together with the other panes; the pane is hidden when the mode is off. The pane lists the resolved triggers with their active state and human-readable conditions, document filters, checks and report destinations in the current UI language; it does not show the `defaults` block or triggers with `isHidden: true`. Clearing **Active** turns a trigger off without deleting it, and the file is updated in place without losing comments. Each row has a button that opens the file that declares the trigger, with the same Open, Open with, Notepad and Show in File Explorer choices as the diagnostics list, and a delete button; deleting asks for confirmation and removes the trigger from its configuration file while keeping the rest of the text, including comments. The list reloads when the file changes, and an external edit shows an inline reload notification in the pane. The pane toolbar hosts the shared run control and opens `triggers.config.yaml` or the configuration folder; if the file does not exist, opening it creates an empty `version: 1` file with `triggers: []`. The table has the shared [[Dockable panes|table controls]]: search by trigger name, condition, document filter, checks and reports; active and inactive filters; sortable columns; column visibility and widths; and a saved view.

## File structure

```yaml
version: 1

defaults:
  checks: ["all"]
  document: "!property('IsFamilyDocument')"
  askBeforeRun: false
  snooze: "15m"
  reportMode: replace
  report:
    - type: local
      format: html
      path: "%DOCUMENTS%/Revit Linter/reports/{doc}-%Y-%m-%d.html"

triggers:
  - name: "After synchronize"
    isActive: true
    when:
      mode: any
      sources:
        - type: documentSynchronized
    checks: ["DOC*", "#Parameters"]
    askBeforeRun: true
    snooze: "10m"
    reportMode: append
    report:
      - type: local
        format: json
        path: "%DOCUMENTS%/Revit Linter/reports/{doc}-sync.json"
  - name: "Daily check"
    when:
      sources:
        - type: time
          timeOfDay: "18:00"
          days: ["Mon", "Tue", "Wed", "Thu", "Fri"]
          runMissed: true
          missedUntil: "20:00"
```

## Common fields

Every field can be set in `defaults`; a trigger inherits every field it does not specify and overrides the ones it does. `version` is the only required top-level key and must be `1`. `triggers` is the list of triggers; `defaults` is optional.

| Field | Values | Meaning |
| --- | --- | --- |
| `name` | text | The trigger name shown in the log, the confirmation prompt and configuration problem notifications. Required for a trigger. |
| `isActive` | `true` or `false` | Whether the trigger fires. Default is `true`. |
| `isHidden` | `true` or `false` | Hides the trigger from the pane and prevents it from running or writing a report. Default is `false`. |
| `window` | object or list | Optional local time window: one interval or a list of intervals with `from` (`HH:mm`, inclusive; default `00:00`) and `to` (`HH:mm` or `24:00`, exclusive; default `24:00`). |
| `when` | object | The conditions and how they combine: recursive `any`/`all` groups or the shorthand `mode`/`sources`. See below. |
| `checks` | list of strings | Which checks the trigger runs. Default is `["all"]`. |
| `document` | formula text | The document filter formula. Empty or absent accepts every document. |
| `askBeforeRun` | `true` or `false` | Whether the user is asked before the run. Default is `false`. |
| `snooze` | duration text | How long to wait before asking again. Default is `"15m"`. |
| `reportMode` | `replace` or `append` | How the trigger `report` relates to the default list. Default is `replace`. |
| `report` | list of destinations | Where the report of the trigger is sent. |

### `when`

`when` is either the shorthand `mode` + `sources` or a recursive group with `any`/`all`. Do not mix `mode`/`sources` with `any`/`all` in the same `when`.

A trigger is one occurrence: it fires once on its event or scheduled moment. `any` chooses the alternatives; `all` requires every child to be satisfied at that same moment. Because an event source is satisfied only during its event and a time source only on its schedule tick, an `all` group that combines different event source types or a time source with an event source cannot fire and is reported with a warning.

```yaml
when:
  any:
    - type: documentSaved
    - type: documentSynchronized
```

The recursive form takes an `any` or `all` list whose entries are sources or nested groups:

```yaml
when:
  any:
    - type: documentSaved
    - all:
        - type: documentSynchronized
        - type: time
          timeOfDay: "18:00"
```

The shown `all` branch is reported as impossible because an event and a scheduled time do not happen at the same moment. Nesting is limited to 8 levels and 64 conditions in one `when`.

### Time window

To run an event only during part of the day, add the trigger-level `window`. It is evaluated at the moment of the event or scheduled tick. An interval has an inclusive `from` (default `00:00`) and an exclusive `to` (default `24:00`), so one bound may be omitted: `from: "18:00"` means the end of the day, and `to: "13:00"` means from midnight to 13:00. The window uses the local time of the computer. `window` may be one interval or a list of intervals; the trigger runs when the moment belongs to any of them.

```yaml
triggers:
  - name: "After synchronize in the evening"
    when:
      sources:
        - type: documentSynchronized
    window:
      from: "18:00"
  - name: "Before lunch"
    when:
      sources:
        - type: documentSaved
    window:
      to: "13:00"
  - name: "Save in working intervals"
    when:
      sources:
        - type: documentSaved
    window:
      - from: "09:00"
        to: "12:00"
      - from: "15:00"
        to: "18:00"
```

The first trigger runs on a synchronization at 18:00 or later on the same day; the second runs from midnight up to, but not including, 13:00; the third runs on a save in either of the two intervals. For a `timeOfDay` source use `missedUntil` for the catch-up boundary instead of `window`; `window` remains the general filter for event and interval sources.

### Sources

Each source has a `type` and the options of that type.

| `type` | When it fires | Options |
| --- | --- | --- |
| `time` | On a local-time schedule. A time trigger checks only the active document. | `interval` or `timeOfDay` (exactly one). `interval` is a duration such as `30m`. `timeOfDay` is `HH:mm`. `days` lists `Mon`–`Sun` or full names; empty means every day. `runMissed` and `missedUntil` apply only to `timeOfDay`. |
| `documentSaved` | After `DocumentSaved` or `DocumentSavedAs` succeeds. | None. |
| `documentSynchronized` | After a successful synchronization with the central model (`DocumentSynchronizedWithCentral`). | None. |
| `documentClosing` | Before the document closes, while it is still open. | None. |
| `documentOpened` | After a document is opened or created. | None. |

Durations used by `interval` and `snooze` are a positive whole number with a unit: `s` for seconds, `m` for minutes, `h` for hours or `d` for days, for example `30m` or `2h`.

`runMissed` (a `time` source option, default `false`) runs a `timeOfDay` trigger once on startup when its scheduled time has already passed. `missedUntil` (`HH:mm` or `24:00`) bounds that catch-up to the same local day; it must be later than `timeOfDay`, and it is valid only together with `runMissed: true` and `timeOfDay`. Without `missedUntil`, the missed occurrence may catch up at any time before the next scheduled occurrence. A catch-up that has no open document is deferred until a document opens, but not after `missedUntil`. Intervals count from the moment the configuration is loaded and do not run a missed occurrence on startup. The schedule uses the local time of the computer.

## Checks

`checks` accepts:

- `all` — every enabled check;
- an exact code such as `DOC001`;
- a mask with `*` and `?` such as `SHRD*`;
- a tag prefixed with `#` such as `#Parameters`.

Preview checks run only when the preview mode is on. A selected check that is disabled or hidden is skipped with a warning in the log. A selector that matches no registered check also produces a warning. When `checks` is omitted, the value from `defaults` is used; when neither is set, every enabled check runs.

## Document filter

`document` accepts the same document formulas as the `takeDocument` rule field, for example `!property('IsFamilyDocument')`. The formula is compiled when the configuration is loaded, not when the trigger fires; a trigger whose formula cannot be compiled is skipped. A trigger value overrides the `defaults` value; an absent or empty value accepts every document.

## Confirmation and snooze

With `askBeforeRun: true`, one modeless notification per document shows the document title, the list of triggers waiting for confirmation, and the **Run**, **Later** and **Skip** buttons. Several triggers that fire for the same document in a short interval share this one notification; the list updates if another trigger joins while it is open.

- **Run** starts every listed trigger immediately.
- **Later** asks again after each trigger's `snooze` duration.
- **Skip** cancels the listed runs.
- If the user does not answer within `snooze`, the prompt closes and the triggers are asked again after `snooze`. Any answer given later still applies.

When closing a document triggers runs, one modal prompt lists all triggers with `askBeforeRun: true` that would run, offers **Run** and **Skip**, and closing waits for the answer. `Later` is not offered for a closing document.

With `askBeforeRun: false`, the trigger runs without asking.

## Reports

`report` is a list of destinations. Each entry uses `type: local` to write a file or `type: http` to send the report over HTTP(S).

| Field | Meaning |
| --- | --- |
| `type` | `local` or `http`. |
| `format` | `html` (default), `csv`, `json` or `yaml`. For `local`, when set, it overrides the extension of the path. |
| `path` | The folder and file name template of a `local` destination. |
| `url` | The absolute `http://` or `https://` address of an `http` destination. |

An `http` destination sends one `POST` request with the report bytes encoded as UTF-8 and the matching `Content-Type`: `text/html`, `text/csv`, `application/json` or `application/yaml`. The request runs off the Revit thread without blocking the user interface; a non-success response or network error is logged and does not stop the other destinations. An HTTP destination can be combined with local ones and with `reportMode: replace` or `append`.

```yaml
report:
  - type: local
    format: json
    path: "%DOCUMENTS%/Revit Linter/reports/{doc}.json"
  - type: http
    format: json
    url: "https://reports.example.test/revit-linter"
```

The path template expands these tokens:

- `%DOCUMENTS%` — the user's Documents folder;
- `{doc}` or `{document}` — the document title with file-name characters replaced by `_`;
- `{date}` — the local date as `yyyy-MM-dd`;
- `%Y`, `%m`, `%d`, `%H`, `%M`, `%S` — year, month, day, hour, minute and seconds of the local time;
- environment variables such as `%LOCALAPPDATA%`.

Missing folders are created. When the target file already exists, a suffix `-2`, `-3` and so on is added before the extension instead of overwriting it.

`reportMode` controls how the trigger `report` relates to the list in `defaults`:

- `replace` (default): the trigger list replaces the default list;
- `append`: the default list and the trigger list are both used.

For example, with `defaults.report` containing a local HTML destination, a trigger with `reportMode: append` and a local JSON destination writes both files; with `replace` it writes only the JSON file.

## Execution

- Trigger runs leave the report panes untouched and only collect findings for their reports.
- Time triggers check only the active document. When no document is active, the occurrence is deferred and runs once when a document is opened.
- The document filter is evaluated for the document of the event (or the active document for a time trigger).
- Trigger runs are serialized in a queue. Repeated events of the same trigger for the same document are coalesced into one queued run. A triggered run waits while a manual diagnostic run or a batch check is active.
- Only one confirmation prompt is open per document; triggers that fire for that document while it is open join the same prompt, and a repeated occurrence of a listed trigger is coalesced. A request that times out closes its prompt and schedules retries after `snooze`.
- A run triggered by closing a document skips checks that run only on an explicit request, because those checks may change the model and the document is closing, and is skipped while a manual diagnostic run or batch check is active.
- When a reloaded trigger file has a file-level error, the previous valid triggers stay active and the problem is shown by an inline notification in the Schedule pane until the file is fixed.
- All triggers are inactive while the experimental-feature mode is off. Turn the mode on in [[Settings]].

## Related pages

- [[Configuration file]]
- [[Experimental features]]
- [[Formula syntax]]
- [[Message placeholders]]

[[Documentation|← Documentation index]]
