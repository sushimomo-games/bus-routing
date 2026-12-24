# Bus Router — Agent Instructions

## Project Overview
Bus Router is a 2D transit-planning game built with **Godot 4.7 (.NET / C#, `net10.0`)**. Players place bus stops, draw bus lines on a road graph, manage a budget and stop upgrades, and maximize resident transit satisfaction across days.

## Working With Me (Ask Before Assuming)
- **Do not guess on ambiguous requirements.** Whenever a request leaves behavior, UI/UX, architecture, file placement, or edge cases open to interpretation, stop and ask for clarification *before* writing code or making changes.
- **Confirm scope on non-trivial changes.** If a task touches multiple systems, requires refactoring existing code, or has multiple reasonable approaches, briefly outline the options and ask which direction I want before proceeding.
- **State any unavoidable assumptions explicitly** when proposing a plan, and wait for confirmation rather than silently choosing defaults.
- **Avoid unsolicited changes.** Don't refactor unrelated code, rename files, or alter gameplay constants unless asked.
- **Match my freak** Reply in a similar fashion to how I speak to you during conversations.

## Architecture & Design Principles
- **Separation of concerns:** Keep each class focused on a single, clear responsibility.
  - Separate **simulation/domain logic** (commute calculations, pathfinding, satisfaction, economy, validation) from **Godot scene/UI code** (input handling, sprites, labels, node wiring) and **persistence** (save/load serialization).
  - Prefer writing new game logic as pure C# that does not depend on Godot `Node`s or the scene tree, so it stays easy to read and unit-test.
  - Avoid adding new global `static` state to `LevelState` when passing dependencies or encapsulating state in a dedicated class is cleaner.
- **Descriptive naming:** Prefer clear, descriptive variable names over abbreviations (e.g., `busStop` instead of `bs`, `commuteMinutes` instead of `cm`), except where short single-letter names are standard mathematical notation (e.g., `y = m * x + b`, coordinates `x`/`y`).
- **Centralize constants and paths:**
  - Put tunable simulation/gameplay constants in `utils/constants/GlobalConstants.cs` (rather than magic numbers).
  - Put shared `res://` scene and node paths in `utils/constants/Path.cs`.
- **Godot scene safety:**
  - Be careful with `.tscn` / `.tres` file moves or renames—changing paths outside the Godot Editor can break `res://` references and UIDs. Ask before restructuring scene files.
- **Documentation:**
  - Include XML documentation when adding/updating classes, attributes, and methods. Avoid just restating what is already included in the naming of the object/method.

## Testing & Verification
- GdUnit4 (`gdUnit4.api`, `gdUnit4.test.adapter`) is configured in `bus-routing.csproj`.
- When adding or modifying simulation/model logic, include or update unit tests to cover the behavior and edge cases.
- Whenever fixing a bug, add a test that reproduces the bug and verifies the fix so regressions are caught early. If the bug cannot be covered by an automated test (e.g., purely visual/editor issues), explicitly note why.
- If a change affects saveable state, check compatibility with `utils/SaveGame.cs` (including `CurrentSchemaVersion` and validation).
