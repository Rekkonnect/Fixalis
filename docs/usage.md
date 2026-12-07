# Usage

## Package

The package is called `Fixalis`.

```powershell
dotnet add package Fixalis --version 0.9.0.2
```

This adds the package to the selected project. Repeat it for every project that
should run the analyzers.

## Diagnostics

The analyzers run during design-time analysis in Visual Studio, Rider and the
C# Dev Kit, and during build. If the diagnostics do not appear immediately,
restart the IDE or rebuild the solution.

Diagnostics are reported only in projects that reference the package, directly
or transitively.

## Code fixes

A code fix is offered when the package contains one for the reported
diagnostic; the capability matrix lists them. The package uses the standard
Roslyn fix-all provider where the fix is document-local and the diagnostics do
not overlap.

## Fix-all limitations

The standard Roslyn batch fixer applies fixes computed against the original
snapshot and drops fixes whose spans overlap, which suits document-local fixes.
