# Fixalis

Fixalis is a Roslyn analyzer package for C#. It reports async, reflection, API
design and code-quality problems as you build, and ships a code fix for
FXL0029.

- Website: <https://fixalis.dev>
- Source and issues: <https://github.com/Rekkonnect/Fixalis>
- NuGet: <https://www.nuget.org/packages/Fixalis>

## Status

The public release is **0.9.0.2**, a beta. The rule IDs and the analyzer API are
close to stable, but breaking changes are still possible before 1.0.0.

## Install

```powershell
dotnet add package Fixalis --version 0.9.0.2
```

The package is a development dependency. It targets `netstandard2.0` and is
picked up by Roslyn 4.14.0 or newer in Visual Studio 17.14+, Rider, and the C#
Dev Kit.

## Source and tests

The MIT-licensed source of the package is public at
<https://github.com/Rekkonnect/Fixalis>, with the tests of every analyzer and of
the code fix. To build it and run the tests:

```powershell
dotnet build Fixalis.Public.sln
dotnet test --project test/Fixalis.Tests/Fixalis.Tests.csproj
```

## License

The package and this repository are licensed under the MIT License. See
<https://github.com/Rekkonnect/Fixalis/blob/main/LICENSE> and
<https://github.com/Rekkonnect/Fixalis/blob/main/NOTICE>.
