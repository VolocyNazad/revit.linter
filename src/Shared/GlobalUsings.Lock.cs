// System.Threading.Lock exists only in .NET 9 and later. The same source also builds for net48
// (Revit 2021-2024) and net8.0-windows (Revit 2025-2026), where a lock field has to stay object.
// Declaring the field with this alias keeps one name for every target framework.
#if NET9_0_OR_GREATER
global using Lock = System.Threading.Lock;
#else
global using Lock = System.Object;
#endif
