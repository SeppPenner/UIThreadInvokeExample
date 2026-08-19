# Project rules for Claude

## What this is

UIThreadInvokeExample is a small WinForms example executable that shows how to touch the GUI from a
`BackgroundWorker` and from a plain `Thread` without running into a cross thread exception. The whole
point of the repository is the extension method `UiThreadInvoke` plus a form that calls it twice,
once per worker kind. The repository is a code example, it is **not** published as a NuGet package
and it has **no** installer: no `GeneratePackageOnBuild`, no push script, no `Setup` folder, no
`.iss`. Consumers copy `UiThreadInvokeClass.cs` into their own project.

One solution `src/UIThreadInvokeExample.sln` with exactly two projects:

- `src/UIThreadInvokeExample/UIThreadInvokeExample.csproj`, `OutputType` `WinExe`,
  `UseWindowsForms`, `ApplicationIcon` `GUI.ico`, `Company` `Hämmer Electronics` so that the exe
  metadata says the same as the file headers. There is no `StartupObject`, the single `Program.Main`
  is found on its own.
- `src/UIThreadInvokeExample.Tests/UIThreadInvokeExample.Tests.csproj`, MSTest, added in version
  1.0.8.0. It needs `UseWindowsForms` as well, because the tests work on a real `Control`.

Layout inside `src/UIThreadInvokeExample`:

- `UiThreadInvokeClass.cs`: the actual subject of the example. A static class with the single
  extension method `UiThreadInvoke(this Control control, Action code)`, which marshals `code` onto
  the UI thread when `InvokeRequired` says so and otherwise runs it directly.
- `UIThreadInvokeTest.cs`: the form. It holds a `BackgroundWorker` and a `Thread`, both of which run
  the same three steps: disable the controls through `UiThreadInvoke`, burn a million loop
  iterations, write the result back through `UiThreadInvoke` and enable the controls again.
  `DoWork` is the worker path, `DoThreadWork` the thread path, and the two are deliberately near
  duplicates so that both can be read on their own. `ProgressChanged` is the counterpart the thread
  cannot have: it is raised on the thread that called `RunWorkerAsync` and therefore writes to the
  label without any `UiThreadInvoke`. `OnFormClosing` asks both workers to stop, `OnFormClosed`
  disposes the worker.
- `UIThreadInvokeTest.Designer.cs` and `UIThreadInvokeTest.resx`: designer generated. A
  `TableLayoutPanel` with a text box, a label and the two start buttons, plus the icon as base64 in
  the resx.
- `Program.cs`: `Main` with `[STAThread]`, `EnableVisualStyles`,
  `SetCompatibleTextRenderingDefault(false)`, `Application.Run`.
- `GlobalUsings.cs`: the usings of the project, currently `System.ComponentModel` and
  `System.Globalization`.
- `GUI.ico` and a second copy of `License.txt`, which is copied to the output directory with
  `CopyToOutputDirectory=Always`.

Layout inside `src/UIThreadInvokeExample.Tests`:

- `UiThreadInvokeClassTests.cs`: the five tests around `UiThreadInvoke`. Code handed in on the UI
  thread, code handed in from another thread, a disposed control, an exception thrown by the invoked
  code, and a control that has no window handle at all.
- `UiThreadHost.cs`: the fixture the tests need. `InvokeRequired` and `Invoke` only mean something
  when a window handle was created on a different thread, so this class starts an STA thread, creates
  a `Form` there, reads its `Handle` to force the handle without showing the form, and runs
  `Application.Run()` as the message loop. `Dispose` disposes the form on its own thread and then
  ends the loop.
- `GlobalUsings.cs`: all usings of the test project.

Repository root: `README.md` (spelled in capitals, the badges, one sentence about the example and
since version 1.0.9.0 a `Basic usage` sample plus an `Additional information` section, like the
sibling repositories), `Changelog.md`, `License.txt` (MIT), `.gitattributes` and `.gitignore`. The
`.editorconfig` sits in `src`, not in the root. There is no `.github` folder, no `Updating.md`, no
`HowToUse.md` and no screenshots.

## Build

```powershell
dotnet build src/UIThreadInvokeExample.sln
```

```powershell
dotnet test src/UIThreadInvokeExample.sln
```

- Single target framework `net10.0-windows` in both projects, no multi-targeting. There is no
  `RuntimeIdentifiers` and no publish step, `dotnet publish -r win-x64` restores the runtime pack on
  demand if anybody ever needs it.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.10-1` for the first
  commit after tag `1.0.9`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/UIThreadInvokeExample.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/UIThreadInvokeExample.Tests`, which follows the
  same package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 5 tests,
  they need no network and no fixture outside the repository. Every one of them creates its own UI
  thread with an invisible form and ends it again, so a test run leaves nothing behind and nothing
  appears on screen.
- The tests cover `UiThreadInvoke`, they cannot cover the form. A behaviour change in
  `UIThreadInvokeTest.cs` is therefore verified by starting the executable: type something into the
  text box, click both buttons, and check that the label picks up the text plus a random number
  while the controls are disabled during the run. Closing the window while a run is going belongs to
  that check, that path used to end the process with an unhandled exception. The worker run is fast
  enough that its progress steps from `10 %` to `90 %` flash by, so watching them needs a tight
  sampling loop rather than an eye. Never claim a test run or a program start happened without
  running it.

## Code conventions

Follow the surrounding code, it is consistent in every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members and private fields included, no
  exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the namespace
  (`csharp_using_directive_placement=inside_namespace:warning`), which global usings cannot satisfy,
  that is what the pragma is for. Do not add other pragmas. The comment text in that block is German
  because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- The comments inside the two worker methods are unusually dense, they narrate every single step.
  That is the didactic point of an example repository, keep new code in that style instead of
  trimming the comments.
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **Two spellings of the same word.** The namespace, the project and the file names use
  `UIThreadInvoke...` with three capitals, the types use `UiThreadInvoke...`. So
  `UIThreadInvokeTest.cs` contains `class UiThreadInvokeTest` and `UiThreadInvokeClass.cs` contains
  `class UiThreadInvokeClass`. Renaming either side breaks the pairing of the form file with its
  designer file, leave both spellings alone.
- **The extension method sits in a class named after nothing in particular.**
  `UiThreadInvokeClass` is not a `ControlExtensions` and is not going to be renamed, the code
  comments in the form point at that file name.
- **The designer file follows none of the conventions above.** No file header, a block scoped
  namespace, no `this.` qualification in `Dispose`, and the region comments still carry the control
  names from before a rename (`textBox_Test`, `button_Start_Backgroundworker`, `label_Test`). It is
  designer generated, do not reformat it, Visual Studio would undo it on the next change anyway.
- **`DoWork` and `DoThreadWork` are near duplicates on purpose.** Both bodies do the same thing, one
  for the `BackgroundWorker` and one for the `Thread`. Factoring the shared part out would save
  twenty lines and cost the example its point, which is that both worker kinds need the same
  `UiThreadInvoke` call. A change to one of them belongs in the other as well, the progress report is
  the only line that is meant to exist on the worker side alone.
- **Event handlers take `object? sender`.** The delegates declare the parameter as nullable, so a
  handler with a plain `object` produces CS8622, which `TreatWarningsAsErrors` turns into an error.
  Until version 1.0.8.0 a null forgiving `this.DoWork!` papered over that. New handlers follow the
  delegate instead of adding a `!`.
- **The form has no console output.** `OutputType` is `WinExe`, there is no `Console.WriteLine`
  anywhere. Judge a run by the window, not by stdout.
- **`License.txt` exists twice**, once in the repository root and once inside the project, where it
  is copied to the output directory. Both are the same MIT text.
- **The resx is almost entirely boilerplate.** Roughly 2900 of its 2955 lines are the ResX schema
  comment plus the base64 icon, the only real entry is `$this.Icon`.
- **AppVeyor and Snyk badges without any CI in the repository.** `README.md` links an AppVeyor build
  and a Snyk report that are both configured outside of this repository. There is no `.github`
  folder and no pipeline file here.
- **The solution knows `Any CPU` only.** `dotnet sln add` writes `Debug|x64`, `Debug|x86` and their
  release counterparts into the solution as a side effect. Those lines were removed by hand when the
  test project was added, the sibling repositories carry none either. Check the diff of the `.sln`
  after using that command.
- **`src/UIThreadInvokeExample.sln.DotSettings`** is tracked and holds nothing but a single
  ReSharper user dictionary entry (`H_00E4mmer`). It is the one file in the repository whose single
  line break is a bare LF, so a well meant conversion to CRLF shows up as a change. Leave it alone.
- **`.gitattributes` sets `* text=auto`** and has every rule of the Visual Studio template below it
  commented out. Any binary file added later needs its own rule, otherwise git decides by heuristic
  whether it gets its line endings normalized.
- **`.gitignore` ignores `*.exe` and `[Bb]in`.** Nothing built is tracked in this repository, there
  is no force added artifact anywhere.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.10.0 (2026-08-19)** : Short description.`
3. Commit that.
4. Tag the commit with the plain version number, no `v` prefix (`1.0.10`, `1.0.9`, ...). The existing
   tags are lightweight tags, create new ones the same way.
5. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.10.0`), the tag has three (`1.0.10`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.10-1+Branch.master.Sha...`. There is no installer to build and no package to push, so the
release ends with the push.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes**, neither in prose, commit messages, code comments nor documentation.
  Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
