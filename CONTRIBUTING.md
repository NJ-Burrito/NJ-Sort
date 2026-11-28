# Contributing to NJ-Sort

Thanks for helping. Small pull requests with one topic each are easiest to review.

## Start here

- New? Look for issues labelled [good first issue](https://github.com/NJ-Burrito/NJ-Sort/labels/good%20first%20issue).
- Bug or idea: open an issue from the templates first, so we agree on the change before you write it.

## Run the checks

```bat
build.cmd
```

`build.cmd` compiles `NJ-Sort.exe` into `dist` with the `csc` that ships with .NET Framework 4 (no SDK, no NuGet). There is no automated test suite yet: say in the pull request how you checked the change by hand (save a layout, restart File Explorer, confirm the icons come back).

## Rules

- Windows only. Keep the single-exe, no-installer, no-admin promise.
- NJ-Sort only ever moves the desktop's own icons; keep it that way.
- One topic per branch, pull request into `main`.
- Deletions go to the recycle bin, never `rm -rf`.

## Commit messages

Imperative and scoped, for example `site: fix the Arabic footer link`.
