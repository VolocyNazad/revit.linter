---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Встроенные проверки и пользовательские правила|Русский]]

# Built-in checks and user rules

Revit Linter can check a model in two complementary ways.

| | Built-in checks | User rules |
|---|---|---|
| Best for | Common model-quality problems | Project and company standards |
| Setup | None | YAML files in the configuration folder |
| Maintenance | Updated with Revit Linter | Owned and edited by you |
| First step | Enable a check and run it | Copy an example and change one condition |

## Start with built-in checks

Built-in checks are ready immediately. Open the [[Diagnostic list pane|Diagnostic list]], select the checks that fit the current model, then run them from [[Warnings pane|Warnings]]. This is the quickest path to a useful report and does not require YAML knowledge.

## Add a user rule to describe your own standard

A user rule is defined in the configuration file: a code, a description, a severity, an element selection and a check condition. The complete field, formula, visualization and fix reference is on the [[User checks]] page; the fields shared by every rule are in [[Check parameters]].

Follow [[Create your first rule]] for a small editable example.

[[Checks overview|← Checks overview]]

[[Documentation|← Documentation index]]
