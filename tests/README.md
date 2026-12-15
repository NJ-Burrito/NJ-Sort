# Sort regression tests

On Windows with .NET Framework 4, run `tests\run.cmd` from the repository root.
The script compiles the existing C# sources and the test entry point together,
using the same compiler and framework references as the application.
No SDK or NuGet packages are needed.

Tests exercise the existing TSV store in an isolated temporary directory and
the real Windows natural-name comparison used by the planner. They never
launch the application or move desktop icons. The GitHub Actions workflow runs
the same command on Windows.

Issue #4 mentions JSON, but the current application persists sorts as TSV.
These tests intentionally preserve that format.
