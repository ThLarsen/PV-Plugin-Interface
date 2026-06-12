# AGENTS.md

## Scope
- This repository contains scoring plugin infrastructure and related DTO models.
- Prefer minimal, non-breaking changes unless explicitly asked for refactors.

## Key files
- `ScoringPlugin.cs`: interfaces and test context (`IScoringPlugin`, `IPluginContext`, etc.).
- `ScoringPluginBase.cs`: base execution pipeline; reads host context keys into `ScoringPluginResult`.
- `ExampleScorePlugin.cs`: concrete plugin example (`RunPlugin` logic only).
- `Models.cs`: POCO DTOs used for plugin payload structures.
- `ListPLuginVariables.txt`: migration/reference notes; not runtime code.

## Conventions
- Keep namespace consistency (`SNNF.BQ.Plugins.Scoring` and `.Models` where already used).
- Preserve external context key names exactly (e.g., `Decision`, `PartVarList`, `FKI_{n}/Year`).
- Prefer auto-properties and initialize list properties to avoid null collections.
- Keep model classes as DTOs (no business logic inside DTOs).

## Scoring plugin build guide (PreView DLL)

- Plugins are compiled as **Class Library DLLs** and loaded by **PreView**.
- A concrete plugin must:
  - be a `public` class
  - inherit `ScoringPluginBase`
  - implement `PluginName`, `ClassName`, and `RunPlugin()`
- `ClassName` should resolve to the fully qualified type name (`typeof(MyPlugin).FullName`).
- Runtime flow:
  1. PreView loads DLL and resolves plugin type
  2. Host calls `Execute(IPluginContext, ISystemParameters)`
  3. Base reads context keys into `ScoringPluginResult`
  4. `RunPlugin()` applies decision/scoring logic
  5. Result is returned to host

### Host-compatibility rules
- Keep external context key names unchanged (`Decision`, `PartVarList`, `FKI_{n}/Year`, etc.).
- Do not change `ScoringPluginBase.Execute()` pipeline unless explicitly requested.
- Keep DTOs in `Models.cs` as pure data containers (no behavior).

### Build/deploy checklist
- Build as DLL with a target framework compatible with the PreView host runtime.
- Ensure no duplicate public type names across files/assemblies.
- Confirm plugin type is discoverable (public, correct namespace/class name).
- Configure host/system params to point to:
  - `PluginName`
  - `ClassName`
  - assembly location (deployment-specific)

### Testing approach
- Use `DictionaryPluginContext` for deterministic unit tests.
- Validate:
  - empty/missing input behavior
  - FKI loop stop condition (`FKI_{n}/Year` missing => stop)
  - expected `Result.Decision/Score/...` output mapping

## Safe change workflow
1. Make smallest possible change for requested behavior.
2. Do not rename or remap plugin context keys without explicit request.
3. Keep `ScoringPluginBase.Execute()` flow intact unless request requires pipeline changes.
4. If splitting files, keep public types and namespaces unchanged to avoid integration breaks.

## Validation checklist
- Build compiles with current target framework.
- No duplicate type definitions across files.
- `ExampleScoringPlugin` still inherits `ScoringPluginBase`.
- Financial key parsing loop still stops on missing `FKI_{n}/Year`.

## Pitfalls
- `ListPLuginVariables.txt` contains legacy snippets and duplicates; treat as reference only.
- Some host integrations rely on exact property/type names.
- Avoid introducing nullable/list regressions in DTOs.

## Why there are two interfaces

- `IBqCC` is the **PreView host integration interface**.  
  PreView discovers the DLL and calls this contract directly.
- `IScoringPlugin` (with `IPluginContext` and `ISystemParameters`) is an **internal architecture interface** for typed, testable scoring logic.
- Both can coexist:
  - direct `IBqCC` implementation for legacy/host-native compatibility
  - adapter approach where `IBqCC` delegates to `ScoringPluginBase`/`IScoringPlugin`

## Why direct `IBqCC` implementation works

- PreView integration point is the host interface (`IBqCC`).
- If a DLL exposes a valid `public` class implementing `IBqCC`, PreView can call it directly.
- This bypasses `ScoringPluginBase` entirely, which is acceptable for PoC/testing and simple integrations.
- The plugin stays stable when:
  - required methods return valid values
  - structured fields return valid payloads (e.g., XML/JSON, even empty)
  - field names expected by host/UI are preserved

### `IBqCC` vs `ScoringPluginBase`

- Use **`IBqCC` directly** when matching legacy/host-native flow or building fast PoCs.
- Use **`ScoringPluginBase`** when you want cleaner internal architecture (typed result model + centralized field mapping).
- If needed, create an adapter: `IBqCC` class delegates to a `ScoringPluginBase` implementation.
