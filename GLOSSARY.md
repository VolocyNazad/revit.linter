# Revit Linter

The vocabulary this repository shares between its code, its documentation and its tests. It names the product concepts, not the code that implements them.

## Checks

**Check**:
One rule the product applies to a model. The user runs selected checks and reads their findings in the report. The Revit ribbon tab that contains the commands is **Diagnostics**.
_Avoid_: Diagnostic (for one rule), diagnostic rule, diagnostic item

**Built-in check**:
A check that ships with Revit Linter. Its code, description, default severity and tags come from the product; a `builtIn` configuration entry can override its activity, severity or visibility.
_Avoid_: Built-in diagnostic

**User rule**:
A check declared in the configuration file with `type: custom`, `collision` or `parameter`.
_Avoid_: User diagnostic, custom diagnostic

**Check code**:
The stable identifier of a check, written as `[Prefix][Number]`.
_Avoid_: Diagnostic code

**Finding**:
One reported problem produced by a check for a document or an element. The Russian Wiki calls it «замечание».
_Avoid_: Diagnostic result, finding row, находка

**Severity**:
The `severity` field of a check: `Message`, `Warning` or `Error`. The Russian Wiki calls it «серьёзность».
_Avoid_: Importance, важность

**Pane**:
A dockable Revit window that Revit Linter owns. Use its UI title: **Diagnostic list**, **Warnings**, **Fix list** or **Ignore list**; in Russian **Проверки**, **Предупреждения**, **Исправления** or **Игнорирования**.
_Avoid_: Panel, results pane, diagnostics pane, diagnostic reports pane

**Ignore**:
A stored suppression of a check for one element or for the whole document. It is not the same as turning a check off.
_Avoid_: Disable, switch off, отключение

**Standard**:
A project or company requirement described by a user rule. The Russian Wiki calls it «стандарт».
_Avoid_: Requirement, требование

**Pipeline**:
A named sequence of visualization or fix steps declared by a check. The Russian Wiki calls it «пайплайн».
_Avoid_: Scenario, script

**Configuration file**:
The `diagnostics.config.yaml` file for one Revit version. It holds the user rules and the built-in overrides.
_Avoid_: Config, settings file

## Triggers

**Trigger**:
A configured rule that starts selected checks while Revit is running, by a local schedule or by a document event, and sends a report to its destinations without changing the panes. The rules live in `triggers.config.yaml`. The Russian Wiki calls it «триггер».
_Avoid_: Scenario, script, scheduled task

## Onboarding

**Onboarding**:
The first-use experience that introduces Revit Linter and offers its optional setup; it spans the welcome wizard and the practical tour.
_Avoid_: Welcome experience, first-run flow, tutorial flow

**Onboarding state**:
The per-user record of which onboarding steps a user has seen, which examples were offered and how far the practical tour progressed.
_Avoid_: Welcome settings, tour progress file

**Welcome wizard**:
The modal, one-shot flow that shows the setup steps a user has not seen yet, installs the optional example configuration and decides whether the practical tour starts.
_Avoid_: Welcome window, welcome dialog, intro wizard

**Practical tour**:
The optional modeless guided session that follows the real workflow and advances only from actions the user has already performed; it never runs checks, changes the model or applies fixes by itself.
_Avoid_: Walkthrough, tutorial, guided mode, onboarding tour

**Training check**:
The managed check that gives the practical tour a real finding to inspect; it exists only for the tour and is removed when the tour completes or the user opts out.
_Avoid_: Demo diagnostic, test rule, tutorial diagnostic

**Managed configuration file**:
A check configuration file whose content and lifetime the product owns: it is installed, refreshed in the current format and removed without the user editing it.
_Avoid_: Generated configuration, system configuration, installed configuration

**Example configuration**:
The optional configuration shipped with the product and installed on request to demonstrate built-in and user-defined rules.
_Avoid_: Sample configuration, preset, template configuration

**Tutorial sample**:
A disposable copy of an official Autodesk sample model that the practical tour starts from; the official sample itself is never opened for modification.
_Avoid_: Demo model, example project, training file

## Preview

**Preview check**:
A built-in check that is still in development; the preview-check mode shows it and lets it run. It carries the `Preview` tag and the flask icon.
_Avoid_: Experimental rule, beta check

**Experimental feature**:
Whole new functionality that is still in development, shown only while the experimental-feature mode is on. A preview check is not an experimental feature: one is a check, the other is a feature.
_Avoid_: Beta feature, preview feature, preview functionality

**Experimental-feature mode**:
The per-user switch that makes the experimental features available in the **Settings** window. It is a separate setting from the preview-check mode.
_Avoid_: Experimental mode, preview-feature mode, preview mode when the checks are meant

**Batch check**:
One run over several saved family files: Revit opens each file in memory, checks it and closes it without saving, and one report covers every processed file.
_Avoid_: Batch run, folder check, multi-file check

## Fixing

**Opaque fix**:
A fix whose effect the finding and the fix name do not tell: it creates, changes or deletes a file outside the document, or it makes a choice the name does not describe, such as keeping one of several equal elements. It asks for confirmation before it opens a transaction.
_Avoid_: Hidden fix, destructive fix, surprising fix
