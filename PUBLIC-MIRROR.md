# Public mirror

This repository is a generated snapshot of the MIT-licensed source of Fixalis.
Development happens in a separate repository; this one is published from it.

## How a snapshot is produced

1. The public files are selected from an allowlist that is reviewed before
   every release.
2. They are read from Git objects, not from a working tree, so untracked files
   cannot slip in.
3. They are scanned for secrets, absolute paths and names that must not be
   published.
4. The snapshot is built, tested, packed, and installed from a clean temporary
   directory.
5. It is committed as a single orphan commit, with no parent and no history,
   and pushed to `main`. A release tag `v<version>` marks it for the GitHub
   Release.

The branch must contain exactly one commit. The sync refuses to push a snapshot
with more than one commit, and the CI workflow repeats the check.

## Version mapping

The public tag is the release version. The mapping between a public version and
the development commit that produced it is not published.

## Issues, not pull requests

Pull requests are disabled on this repository. Issues are the contribution
channel: an accepted change is made in the development repository and appears
in a later snapshot.
