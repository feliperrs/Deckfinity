# Stage 00 — Development environment and version control

Setup date: 2026-12-17

## Project language

English is the primary language of Deckfinity. Use English for documentation, commit messages, file and folder names, Godot nodes and scenes, C# identifiers, comments, tests, and default player-facing text.

## 00.01 — Connect Git to GitHub

Git 2.49.0.windows.1 was already initialized on the local `main` branch with no commits. A commit records a snapshot of the project in local history.

We ran this command once from the repository root.

```powershell
git remote add origin https://github.com/feliperrs/Deckfinity.git
```

Git stores the remote address under the name `origin` in `.git/config`. Adding a remote does not upload files.

Run these checks in PowerShell to inspect the connection and working tree.

```powershell
git remote -v
git ls-remote --symref origin
$LASTEXITCODE
git status --short --branch
```

The fetch and push URLs matched. The remote query returned exit code 0 with no visible references. This confirmed read access. Write access remains untested. In the status output, `??` marks an untracked file.

## 00.02 — Install Godot

The initial search found no Godot executable on PATH or in accessible folders on drives C and D. We found no Godot ZIP in Downloads, on the desktop, or on drive D.

We downloaded `Godot_v4.8-stable_mono_win64.zip` from the [official Windows x64 release](https://github.com/godotengine/godot-builds/releases/tag/4.8-stable) and verified its SHA-512 digest against `SHA512-SUMS.txt`.

Launch `C:\Godot\Godot_4.8_DotNet\Godot_v4.8-stable_mono_win64.exe` to open the editor. Keep the GodotSharp folder beside the executable. We left PATH unchanged.

To test startup without opening a window, run the console executable.

```powershell
$godot = 'C:\Godot\Godot_4.8_DotNet\Godot_v4.8-stable_mono_win64_console.exe'
& $godot --version
& $godot --headless --project-manager --quit --verbose
$LASTEXITCODE
```

Godot reported `4.8.stable.mono.official.6b1d9928d`. The project manager initialized .NET and GodotPlugins and exited with code 0.

## 00.03 — Verify C# compilation and execution

VS Code 1.149.0 already had the C# and C# Dev Kit extensions installed.

GodotSharp 4.8.0 targets `net10.0`. The runtime executes compiled code, while the SDK includes the compiler. The machine already had runtime 10 and SDK 9.0.306. We installed SDK 10.0.405 alongside SDK 9 through WinGet (`Microsoft.DotNet.SDK.10`). Run `dotnet --list-sdks` to check both versions.

A temporary project outside this repository used local Godot packages, `Godot.NET.Sdk/4.8.0`, and `net10.0`. The first run encountered restrictions on logs and certificates. With normal Windows access, `dotnet build --no-restore` finished with zero warnings and zero errors. Godot ran the script headlessly and printed `CSHARP_OK 10.0.16`.

## 00.04 — Ignore generated files

The root `.gitignore` tells Git which untracked files to ignore. It leaves existing files and tracked content intact.

Following the [Godot version control guide](https://docs.godotengine.org/en/stable/tutorials/best_practices/version_control_systems.html), we ignore the `.godot/` cache and generated `*.translation` files. Keep the original CSV files under version control. We reserve `bin/` and `obj/` for .NET build output and exclude local Visual Studio preferences and operating system metadata.

Run this check from the repository root without creating any files.

```powershell
git check-ignore -v --no-index .godot/editor/cache.cfg obj/project.assets.json project.godot
```

Git should list matching rules for the first two paths. The absence of `project.godot` means Git can track it.

## 00.05 — Verify Git identity

The author identifies who wrote the changes. The committer identifies who recorded the snapshot. Run these commands locally to preview both identities before committing.

```powershell
git var GIT_AUTHOR_IDENT
git var GIT_COMMITTER_IDENT
```

Both identities matched the global Git name and email. Git records these details in each commit. Review the email before the first commit if you prefer a GitHub-provided noreply address. We left the settings unchanged and omitted personal details from this document.

## 00.06 — Create the first local commit

The first commit on `main` records the ignore rules and this setup guide. Run these steps only once when initializing the repository.

```powershell
git add -- .gitignore docs/stage-00.md
git diff --cached --stat
git diff --cached --check
git commit -m "Document the development environment and add Godot and .NET ignore rules"
```

`git add` copies the selected files into the staging area. If you edit a file afterward, stage it again to include those edits. Review the staged file summary and check for whitespace errors before committing. The commit saves the staged snapshot locally.

Use `git log -1 --oneline` to see the latest commit and `git status --short --branch` to check for pending changes. A clean working tree shows only the branch line.

## 00.07 — Publish and verify the first commit

On 2026-12-17, the remote had no visible branches. We published the first commit from the repository root.

```powershell
git push -u origin main
```

The push created the remote branch and set `origin/main` as the upstream for local `main`. Future pushes from this branch can use `git push`.

To verify synchronization, compare the full local commit ID with the ID returned directly by GitHub.

```powershell
git rev-parse HEAD
git ls-remote --symref origin HEAD refs/heads/main
git status --short --branch
```

Immediately after the first push, local and remote IDs matched at `70e8f9c`. GitHub's default branch was `main`. The working tree was clean. Later commits will change the IDs, which should still match after each successful push.

## Deferred editor check

- Once a Godot project exists, test opening C# scripts in VS Code from the editor.
