# Deckfinity

## Centered title v0.0.2

Double-click `Play.cmd` on the development PC. It builds the C# project with the .NET 10 SDK and opens Godot 4.8 .NET. The first build needs access to NuGet or cached Godot packages.

The root node in `Main.tscn` runs `Main.cs`. Godot calls `_Ready()` when the node is ready. The method creates a 48 px label, adds it to the scene, and anchors it to the center of the window.

Resize the window to check that Deckfinity stays centered. Close it with Alt+F4.

Tests on 2026-12-17 — the build completed with zero errors and warnings. The label center matched the window center at (480, 270) for 960 × 540 and (640, 360) for 1280 × 720. The Windows launcher opened a responsive window.

The user confirmed that the title stayed centered when maximized and that reopening the game through `Play.cmd` worked.

## Previous window test v0.0.1

On the development PC, double-click `Play.cmd` to run the project with the installed Godot 4.8 .NET editor. The launcher uses the installation path documented in [Stage 00](docs/stage-00.md).

Expect a blank dark gray window titled **Deckfinity (DEBUG)**. Close it with the window's X or Alt+F4. The main scene contains one empty node and no scripts or artwork.

On another PC with Godot 4.8 .NET, import `project.godot` in the project manager and press F5 in the editor.

Windows smoke test, 2026-12-17 — launching through `Play.cmd` created a responsive game window. The user confirmed that the window was visible.
