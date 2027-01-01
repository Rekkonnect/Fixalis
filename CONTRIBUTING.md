# Contributing

Fixalis is a generated public mirror. Pull requests are disabled on this
repository; issues are the way to contribute.

## Issues are welcome

Open an issue for:

- a false positive or false negative;
- a crash, hang, or IDE integration problem;
- a missing analyzer idea, with a small before/after example;
- a documentation error;
- a packaging or installation problem.

Please include the Fixalis version, the IDE and version, the target framework,
and a minimal reproduction. Do not paste secrets, customer code, or proprietary
source into an issue. Reduce the repro to the smallest synthetic example you can.

## Tests

The tests of every analyzer and of the FXL0029 code fix are in
`test/Fixalis.Tests`. A false positive or negative is easiest to act on when
the issue includes a test case in the same shape as the existing ones.

```powershell
dotnet test --project test/Fixalis.Tests/Fixalis.Tests.csproj
```

## Proposing a change

The repository is generated from a separate development repository, so a patch
cannot be merged here. Describe the change in an issue instead. If it is
accepted, it is made in the development repository and appears in a later
public snapshot. There is no CLA process because code contributions are not
merged from outside.

## Security

Do not report security issues in a public issue. See [SECURITY.md](SECURITY.md).
