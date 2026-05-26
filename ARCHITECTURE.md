# Chaos World — Architecture (Foundation)

Unity 6 · URP · C# · 2D sandbox combat · Windows first / future mobile branch.

This document defines the project skeleton only. **No gameplay exists yet.**

---

## 1. Folder tree

```
Assets/
└── _Project/
    ├── Bootstrap/                       ← composition root (only allowed singleton)
    │   ├── Bootstrap.cs
    │   └── ChaosWorld.Bootstrap.asmdef
    ├── Core/                            ← pure C#, no UnityEngine
    │   ├── ChaosWorld.Core.asmdef
    │   ├── Save/
    │   │   ├── ISaveService.cs
    │   │   ├── SaveVersion.cs
    │   │   ├── SaveMetadata.cs
    │   │   ├── SaveTrigger.cs
    │   │   ├── SaveOutcome.cs
    │   │   └── LoadOutcome.cs
    │   └── Events/
    │       ├── IEvent.cs
    │       ├── IEventBus.cs
    │       ├── IEventHandler.cs
    │       ├── SubscriptionToken.cs
    │       └── Domain/
    │           ├── EnemyKilled.cs
    │           ├── OreMined.cs
    │           ├── BlockPlaced.cs
    │           ├── DamageTaken.cs
    │           ├── DamageDealt.cs
    │           ├── DashUsed.cs
    │           ├── ParrySucceeded.cs
    │           ├── BossDefeated.cs
    │           └── SkillUnlocked.cs
    ├── Data/                            ← runtime state + flat configs
    │   ├── ChaosWorld.Data.asmdef
    │   ├── Save/                         ← persistence DTOs (mutable, JsonUtility-friendly)
    │   │   ├── SaveState.cs
    │   │   ├── PlayerState.cs
    │   │   ├── WorldState.cs
    │   │   ├── WeaponState.cs
    │   │   └── BossState.cs
    │   ├── Runtime/                      ← immutable runtime data model
    │   │   ├── Common/
    │   │   │   ├── Position2D.cs
    │   │   │   ├── HealthState.cs
    │   │   │   ├── CheckpointState.cs
    │   │   │   └── ChunkKey.cs
    │   │   ├── PlayerState.cs
    │   │   ├── WeaponState.cs
    │   │   ├── BossState.cs
    │   │   ├── WorldState.cs
    │   │   ├── InventoryState.cs
    │   │   ├── SkillState.cs
    │   │   ├── StatsState.cs
    │   │   ├── TelemetryState.cs
    │   │   └── WorldEcologyState.cs
    │   └── Tests/
    │       ├── ChaosWorld.Data.Tests.asmdef
    │       ├── PlayerStateTests.cs
    │       ├── WeaponStateTests.cs
    │       ├── WorldStateTests.cs
    │       ├── CounterStateTests.cs
    │       └── CollectionStateTests.cs
    ├── Content/                         ← authored SO data (flat, no chains)
    │   └── ChaosWorld.Content.asmdef
    ├── Gameplay/                        ← mechanics (the verbs)
    │   ├── ChaosWorld.Gameplay.asmdef
    │   ├── World/
    │   │   └── ChaosWorld.Gameplay.World.asmdef
    │   ├── Weapon/
    │   │   └── ChaosWorld.Gameplay.Weapon.asmdef
    │   └── Boss/
    │       └── ChaosWorld.Gameplay.Boss.asmdef
    ├── Infrastructure/                  ← cross-cutting services
    │   ├── Save/                        ← serialization only
    │   │   ├── ChaosWorld.Infrastructure.Save.asmdef
    │   │   ├── ISaveWriter.cs
    │   │   ├── ISaveReader.cs
    │   │   ├── SaveSnapshot.cs
    │   │   ├── SaveSerializer.cs
    │   │   ├── SaveMigration.cs
    │   │   ├── SaveService.cs
    │   │   ├── Json/
    │   │   │   ├── JsonSaveWriter.cs
    │   │   │   └── JsonSaveReader.cs
    │   │   ├── Storage/
    │   │   │   ├── AtomicFileStore.cs
    │   │   │   └── SlotPaths.cs
    │   │   └── Tests/
    │   │       ├── ChaosWorld.Infrastructure.Save.Tests.asmdef
    │   │       ├── SaveServiceTests.cs
    │   │       ├── SaveSerializerTests.cs
    │   │       ├── AtomicFileStoreTests.cs
    │   │       └── SaveMigrationTests.cs
    │   └── Event/                       ← typed event bus
    │       ├── ChaosWorld.Infrastructure.Event.asmdef
    │       ├── EventBus.cs
    │       ├── EventRecorder.cs
    │       ├── EventReplay.cs
    │       ├── EventScope.cs
    │       └── Tests/
    │           ├── ChaosWorld.Infrastructure.Event.Tests.asmdef
    │           ├── EventBusTests.cs
    │           ├── EventRecorderTests.cs
    │           ├── EventReplayTests.cs
    │           └── EventScopeTests.cs
    ├── Presentation/                    ← user-facing surface
    │   └── UI/                          ← presentation only
    │       └── ChaosWorld.Presentation.UI.asmdef
    └── Tools/                           ← editor-only tooling
        └── Editor/
            ├── ChaosWorld.Tools.Editor.asmdef
            ├── ArchitectureValidator.cs
            ├── Save/                    ← editor-only Save tooling
            │   ├── ChaosWorld.Tools.Editor.Save.asmdef
            │   └── SaveDebugWindow.cs
            └── Event/                   ← editor-only Event tooling
                ├── ChaosWorld.Tools.Editor.Event.asmdef
                └── EventDebugWindow.cs
```

> **Naming convention.** Every asmdef satisfies
> `name == rootNamespace == "ChaosWorld." + <folder path relative to _Project>`.
> The validator (§6) enforces this.

Notes on this layout:

- `Infrastructure/Event/` is a placeholder. No asmdef, no code — added so the
  shape of the future event bus has a home but does not commit to a design.
  The "no event implementation yet" rule still holds.
- `Systems` no longer exists. The previous orchestration layer was empty and
  was removed; if orchestration is needed later, it will be reintroduced as
  an explicit module rather than a catch-all bucket.
- `Gameplay/{World, Weapon, Boss}` keeps its previous shape — those are
  gameplay subdomains, not infrastructure or presentation.

---

## 2. Assembly Definition tree

```
ChaosWorld.Core                     (noEngineReferences: true)
ChaosWorld.Data                     → Core
ChaosWorld.Infrastructure.Save      → Core, Data
ChaosWorld.Content                  → Core, Data
ChaosWorld.Gameplay                 → Core, Data
├── ChaosWorld.Gameplay.World       → Core, Data, Gameplay
├── ChaosWorld.Gameplay.Weapon      → Core, Data, Gameplay
└── ChaosWorld.Gameplay.Boss        → Core, Data, Gameplay
ChaosWorld.Presentation.UI          → Core, Data
ChaosWorld.Infrastructure.Event     → Core   (noEngineReferences: true)
ChaosWorld.Bootstrap                → Core, Data, Infrastructure.Save, Content,
                                       Gameplay, Gameplay.World,
                                       Gameplay.Weapon, Gameplay.Boss,
                                       Presentation.UI
                                       (Bootstrap is currently architecture-locked;
                                       a future iteration adds Infrastructure.Event.)
ChaosWorld.Tools.Editor             (Editor only) → Core, Data, Bootstrap
ChaosWorld.Tools.Editor.Save        (Editor only) → Core, Data, Infrastructure.Save
ChaosWorld.Tools.Editor.Event       (Editor only) → Core, Infrastructure.Event
ChaosWorld.Infrastructure.Save.Tests  (Tests) → Core, Data, Infrastructure.Save,
                                                 UnityEngine.TestRunner,
                                                 UnityEditor.TestRunner
ChaosWorld.Infrastructure.Event.Tests (Tests) → Core, Infrastructure.Event,
                                                 UnityEngine.TestRunner,
                                                 UnityEditor.TestRunner
ChaosWorld.Data.Tests                 (Tests) → Data,
                                                 UnityEngine.TestRunner,
                                                 UnityEditor.TestRunner
```

Per-editor-asmdef allow-lists are explicit and the validator enforces
them. New editor tools get their own asmdef under `Tools/Editor/<Name>/`
with a minimal allow-list — runtime code never uses `#if UNITY_EDITOR`.

Every asmdef sets `autoReferenced: false`; dependencies must be declared
explicitly. Accidental cross-module references fail at compile time.

---

## 3. Dependency graph

Edges point in the direction of `references`. The graph is a DAG.

```
                        ┌──────────────────────────┐
                        │        Bootstrap         │   (composition root,
                        │   ChaosWorld.Bootstrap   │    only singleton)
                        └──────────────────────────┘
              ┌─────────┬─────────┬──────────┬─────────┬─────────┬─────────┐
              ▼         ▼         ▼          ▼         ▼         ▼
       Infra.Save   Content  Present.UI  G.World  G.Weapon  G.Boss
              │         │         │          │         │         │
              │         │         │          └────┬────┴────┬────┘
              │         │         │               ▼         ▼
              │         │         │            ┌────────────┐
              │         │         │            │  Gameplay  │
              │         │         │            └────────────┘
              │         │         │                   │
              └─────────┴─────────┴────────┬──────────┘
                                           ▼
                                      ┌────────┐
                                      │  Data  │
                                      └────────┘
                                           │
                                           ▼
                                      ┌────────┐
                                      │  Core  │
                                      └────────┘

Editor only:
    Tools.Editor ──► Core, Data, Bootstrap   (minimal allow-list)
```

### Crucial non-edges (deliberately absent)

| From          | To                              | Why absent                                                       |
| ------------- | ------------------------------- | ---------------------------------------------------------------- |
| Presentation.UI | Gameplay (any)                | UI talks to gameplay only via `Core` interfaces; Bootstrap wires.|
| Gameplay.*    | Presentation.UI                 | Mechanics never reach into presentation.                         |
| Gameplay.*    | Gameplay.*                      | Sibling subdomains never see each other; cross via `Core`.       |
| Content       | Gameplay                        | Content is authored data, not behavior.                          |
| Content       | Bootstrap                       | Content is a leaf; the composition root references it, not vice versa. |
| Content       | Infrastructure (Save / Event)   | Authored data must not depend on cross-cutting services.         |
| Tools.Editor  | Gameplay / Content / Infra / Presentation | Editor tooling reads asmdefs as JSON; it does not need to compile against any of those modules. |
| Data          | (any except Core)               | Data is leaf-ish; downstream of nothing but `Core`.              |
| Core          | (any)                           | Core is the absolute root. Pure C#.                              |

If any of these edges ever shows up in an asmdef, the architecture is broken
and the validator (see §6) will fail.

---

## 4. Bootstrap flow

`Bootstrap.cs` (in `ChaosWorld.Bootstrap`) is a `MonoBehaviour` placed in the
boot scene. It is the only allowed singleton. Composition runs in seven
strictly ordered phases:

```
RuntimeInitializeOnLoadMethod (BeforeSceneLoad)
        │
        ▼
   Boot scene loads, Bootstrap.Awake() runs
        │
        ▼
 ┌─────────────────────────────────────────────────────────────────┐
 │ Phase 1  Data            build runtime state containers         │
 │ Phase 2  Infrastructure  construct Save (and later Event)       │
 │ Phase 3  Content         load + index ScriptableObject catalogs │
 │ Phase 4  Gameplay        instantiate gameplay services that     │
 │                          implement Core interfaces              │
 │                          (Gameplay.World / .Weapon / .Boss)     │
 │ Phase 5  Wiring          inject phase-2..4 impls behind their   │
 │                          Core interfaces                        │
 │ Phase 6  Presentation    construct UI; bind read-only Data +    │
 │                          Core command interfaces                │
 │ Phase 7  Start           hand control to run controller         │
 └─────────────────────────────────────────────────────────────────┘
        │
        ▼
   Game runs
        │
        ▼
   Bootstrap.OnDestroy() — reverse-order shutdown (7 → 1)
```

`Bootstrap.cs` contains the phase comments and nothing else. **Composition
only. No logic. No runtime behavior.**

---

## 5. Rules

| Rule                                            | How it is enforced                                                                                                  |
| ----------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| Core has no engine dependency                   | `ChaosWorld.Core.asmdef` sets `noEngineReferences: true`. Compile error if a UnityEngine type is imported.          |
| Data is states + configs only                   | Data references only Core. SOs in Data inherit directly from `ScriptableObject`. No behavior.                       |
| Content is data only                            | Content references only Core + Data. Must not reference Gameplay, Bootstrap, or Infrastructure. Enforced by validator. |
| Gameplay is mechanics                           | Gameplay (+ World/Weapon/Boss) reference Core + Data + Gameplay-root. No upward edges to UI.                        |
| UI is presentation only                         | UI references only Core + Data. Cannot call Gameplay. Bootstrap wires UI → Core command interfaces.                 |
| Save is serialization only                      | `ChaosWorld.Infrastructure.Save` references only Core + Data. Implements `Core.ISaveService`.                       |
| Event has no implementation yet                 | `Infrastructure/Event/` is an empty folder. No asmdef, no code.                                                     |
| No singleton except Bootstrap                   | `Bootstrap.Instance` is the only static instance in the project. Validator scans for `public static T Instance`.    |
| No static manager                               | Validator scans for `static class *Manager`.                                                                        |
| No ScriptableObject inheritance chains          | Convention; to be enforced by a future Tools.Editor analyzer.                                                       |
| No direct cross-module references               | Enforced by asmdef edges + validator.                                                                               |
| Bootstrap is composition only                   | `Bootstrap.cs` contains phase comments and no runtime logic. Reviewed in PRs.                                       |

---

## 6. Validation

`Assets/_Project/Tools/Editor/ArchitectureValidator.cs` is an editor-only
validator that runs the rules above against the live asmdef graph and
source tree.

Triggers:
- Editor menu: **Tools → Architecture → Validate** (`ChaosWorld.Tools.Editor.ArchitectureValidator.ValidateFromMenu`).
- CI / batchmode: `ChaosWorld.Tools.Editor.ArchitectureValidator.ValidateForCI()` returns `0` on pass, `1` on fail.

Checks:

1. **No asmdef cycles** — DFS over the asmdef reference graph.
2. **Namespace matches folder** — for every asmdef, both `name` and `rootNamespace` equal `"ChaosWorld." + <folder path relative to _Project>` (path separators replaced with dots).
3. **Tools.Editor minimal references** — `ChaosWorld.Tools.Editor`'s references are a subset of `{ ChaosWorld.Core, ChaosWorld.Data, ChaosWorld.Bootstrap }`.
4. **No Gameplay → Presentation.UI** edge.
5. **No Presentation.UI → Gameplay** (root or subdomain) edge.
6. **No Content → Gameplay** edge.
7. **No Content → Bootstrap** edge.
8. **No Content → Infrastructure** edge.
9. **No sibling cross-edges** between `Gameplay.World`, `Gameplay.Weapon`, `Gameplay.Boss`.
10. **No static manager** — regex scan for `static class *Manager` outside test/editor folders.
11. **No public static Instance** outside `Bootstrap.cs`.
12. **Bootstrap is the only composition referrer** — only `ChaosWorld.Bootstrap` may reference the leaf modules `Infrastructure.Save`, `Presentation.UI`, `Gameplay.World`, `Gameplay.Weapon`, `Gameplay.Boss`.
13. **Expected layout** — each asmdef lives in its expected folder; legacy names `ChaosWorld.UI`, `ChaosWorld.Save`, `ChaosWorld.Systems` are absent; legacy folders `Systems/`, top-level `Save/`, top-level `UI/` are absent.

The validator currently reports **PASS** for the foundation in this commit.

---

## 7. Save Infrastructure

The save module is the first concrete service to land on this skeleton.
Architecture rules above are unchanged.

### 7.1 Contract (Core)

`ChaosWorld.Core.Save` defines pure-C# types only:

- `ISaveService<TState>` — generic so Core does not need to reference Data.
  `SaveService` (Infrastructure) implements `ISaveService<SaveState>`.
- `SaveVersion` — `readonly struct`, monotonic `int`. `SaveVersion.Current = v1`.
- `SaveMetadata` — slot, schema version, label, trigger, timestamps, play time.
- `SaveTrigger` — `Manual | Checkpoint | ApplicationQuit`.
- `SaveOutcome` / `LoadOutcome<T>` — immutable result objects.

### 7.2 State (Data)

`ChaosWorld.Data.Save` holds the serialized run shape:

- `SaveState` — aggregate root: `player`, `world`, `weapon`, `boss`.
- `PlayerState`, `WorldState`, `WeaponState`, `BossState` — `[Serializable]`
  POCOs. **No** `UnityEngine.Object` references, **no** MonoBehaviour,
  **no** events.

Field order is the on-disk order and must not be reordered between
versions. Adding a field is non-breaking (JsonUtility defaults missing
fields on load). Removing or renaming a field is a breaking change and
requires an `ISaveMigrationStep`.

### 7.3 Implementation (Infrastructure.Save)

```
ISaveWriter / ISaveReader   format adapters (currently json/1; binary future)
SaveSnapshot                schemaVersion + SaveMetadata + SaveState
SaveSerializer              serializer/deserializer + migration glue
SaveMigration               ordered chain of ISaveMigrationStep (empty for v1)
AtomicFileStore             atomic write + backup rotation
SlotPaths                   <root>/slotNN/save.json{,.tmp,.bak}
SaveService                 ISaveService<SaveState>; stamps metadata,
                            owns serializer + store + paths
Json/JsonSaveWriter         JsonUtility-backed; pretty-printed UTF-8 no BOM
Json/JsonSaveReader         full / metadata-only / schema-version-only reads
```

### 7.4 Requirements coverage

| Requirement              | How it is met                                                                                                                      |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------------- |
| JSON                     | `JsonSaveWriter` / `JsonSaveReader` using `UnityEngine.JsonUtility`.                                                               |
| Versioning               | `SaveVersion` struct; `schemaVersion` lives both at the document root and in `SaveMetadata`. `SaveVersion.Current` is the build's. |
| Migration                | `SaveMigration` is an ordered list of `ISaveMigrationStep`. Empty for v1. Future steps bump `schemaVersion` as they run.           |
| Atomic write             | `AtomicFileStore.WriteAtomic` writes to `*.tmp`, `Flush(true)`, then `File.Replace` (atomic on NTFS/APFS) with `*.bak` rotation. Manual fallback preserves the invariant on platforms without `File.Replace`. |
| Partial load             | `ISaveReader.ReadMetadata` deserializes only `schemaVersion + metadata` (JsonUtility ignores unknown fields). `SaveService.TryReadMetadata` / `ListSlots` use it. |
| Backup                   | `<slot>/save.json.bak` always reflects the previous successful save. `SaveService.Load` automatically restores from the backup if the primary is missing. |
| Save slots               | `slotNN` folder convention (`SlotPaths`). `ListSlots` returns metadata ordered by slot index.                                      |
| Deterministic ordering   | JsonUtility serializes fields in declaration order; metadata timestamps are passed in by caller (or by injected `Func<DateTime>`) so equal inputs produce byte-identical output. |
| Future binary adapter    | `ISaveWriter` / `ISaveReader` abstract the format. `SaveSerializer` is format-agnostic. Plug in `BinarySaveWriter` later without touching `SaveService`. |
| Compression (optional)   | The Stream-based writer/reader allows wrapping with `GZipStream`. The current adapter ships uncompressed; toggling it is one constructor option away. |

### 7.5 Triggers

| Trigger          | Caller                                       | Notes                                                                  |
| ---------------- | -------------------------------------------- | ---------------------------------------------------------------------- |
| Manual           | UI command → Bootstrap → `Save(slot, state, Manual)` | Player-initiated save (menu, hotkey).                                  |
| Checkpoint       | Gameplay event → Bootstrap → `Save(slot, state, Checkpoint)` | System save at a designated checkpoint.                                |
| ApplicationQuit  | Unity quit signal → Bootstrap → `Save(autosaveSlot, state, ApplicationQuit)` | Best-effort save during shutdown. Atomic write keeps the previous slot intact if the quit save fails. |

### 7.6 Load

| Moment    | Caller                                                                                          |
| --------- | ----------------------------------------------------------------------------------------------- |
| Startup   | Bootstrap (Phase 2 — Infrastructure): `service.Load(lastSlot)` after Save is constructed. State is then injected into Phase 4 (Gameplay) for run init. |

### 7.7 Tests

`ChaosWorld.Infrastructure.Save.Tests` (NUnit, `UNITY_INCLUDE_TESTS`)
covers:

- `AtomicFileStoreTests` — first write, backup rotation, restore, delete.
- `SaveSerializerTests` — roundtrip, deterministic output, partial
  metadata read, schema-version peek.
- `SaveMigrationTests` — no-op at target, missing-step throw, chained
  application + version bump.
- `SaveServiceTests` — save/load roundtrip, atomic + backup files on
  disk, partial-load metadata, slot listing order, delete, fallback
  restore from backup, input validation.

Test asmdef references = `{ ChaosWorld.Core, ChaosWorld.Data,
ChaosWorld.Infrastructure.Save, UnityEngine.TestRunner,
UnityEditor.TestRunner }` — minimal, validator-enforced.

### 7.8 Editor tooling

`ChaosWorld.Tools.Editor.Save` (Editor-only) exposes
`Tools → Save → Debug Window` (a `SaveDebugWindow : EditorWindow`).
It re-uses the same `SaveService` runtime stack on a configurable root
directory — no `#if UNITY_EDITOR` lives in the runtime modules.

---

## 8. Event Infrastructure

A typed, in-process event bus. No `UnityEvent`, no static event, no
singleton, no save integration — per the implementation contract.

### 8.1 Contract (Core)

`ChaosWorld.Core.Events` exposes pure-C# abstractions that anyone
depending on Core can use:

- `IEvent` — marker interface; all events are `struct` and implement it.
- `IEventBus` — `Subscribe<T>(Action<T>)`, `Subscribe<T>(IEventHandler<T>)`, `Unsubscribe(token)`, `Publish<T>(in T)`.
- `IEventHandler<T>` — object-style handler with `void Handle(in T evt)`.
- `SubscriptionToken` — opaque `readonly struct` returned by `Subscribe`; comparable, equatable, with a `None` sentinel.

### 8.2 Domain events (Core)

Each concrete event is a `[Serializable] readonly struct` under
`ChaosWorld.Core.Events.Domain`:

```
EnemyKilled  OreMined  BlockPlaced  DamageTaken  DamageDealt
DashUsed     ParrySucceeded         BossDefeated SkillUnlocked
```

They live in Core because the only modules permitted to *publish* domain
events (Gameplay subdomains, when written) may reference only Core +
Data. Each struct overrides `ToString()` so the debug view stays
reflection-free.

### 8.3 Implementation (Infrastructure.Event)

```
EventBus        : IEventBus
EventRecorder   captures events into an ordered in-memory history
EventReplay     dispatches a captured history onto a target bus
EventScope      IDisposable group of subscriptions for batch detach
```

`ChaosWorld.Infrastructure.Event` has `noEngineReferences: true` and
references only `ChaosWorld.Core`. No `MonoBehaviour`, no
`UnityEngine.Object`, no statics.

Internals (private to `EventBus`):

- One typed `Channel<T>` per concrete event type, keyed by `typeof(T)`
  in a `Dictionary<Type, IChannel>`.
- Subscriptions stored in two parallel lists (delegates vs object
  handlers) so the publish loop never wraps or boxes the event.
- `Unsubscribe` during `Publish` tombstones the slot and the channel
  prunes after the current dispatch completes — safe re-entrant
  subscribe/unsubscribe.

### 8.4 Requirements coverage

| Requirement              | How it is met                                                                                                                                                |
| ------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Typed only               | Every API is `<T> where T : struct, IEvent`. No `object` or `Type` parameters. JIT specializes each call site.                                               |
| No reflection            | Type discrimination uses `typeof(T)` (a cached `Type` reference) and dictionary lookups. Replay dispatches through a typed record interface, not reflection. |
| Minimal allocation       | Publish path: one dictionary lookup, one list scan, struct events passed by value/`in`. No closures, no boxing. Subscribe/Unsubscribe avoid allocations except for normal list growth. |
| Thread safety            | Not required and not provided. Single-threaded contract documented on `IEventBus`.                                                                           |
| Publish                  | `IEventBus.Publish<T>(in T)`.                                                                                                                                |
| Subscribe / Unsubscribe  | `IEventBus.Subscribe<T>(…)` returning `SubscriptionToken`; `Unsubscribe(token)` returns whether anything was removed.                                        |
| Replay                   | `EventReplay.ReplayAll(recorder)` and `ReplayWhere(recorder, filter)`. Dispatch is typed via the recorder's per-type record.                                 |
| Event history            | `EventRecorder.History` — ordinal-stamped, time-stamped, capacity-bounded ring (oldest evicted on overflow).                                                 |
| Debug view               | `ChaosWorld.Tools.Editor.Event.EventDebugWindow` — editor-only window for record / replay / sample publishing.                                               |

### 8.5 Publish flow

```
Caller                       EventBus                       Channel<T>
  │                             │                              │
  │ Publish<T>(in evt)          │                              │
  │ ──────────────────────────▶ │                              │
  │                             │ _channels.TryGetValue(T)     │
  │                             │ ──────────────────────────▶  │
  │                             │ Channel<T>.Publish(in evt)   │
  │                             │ ──────────────────────────▶ ─┤
  │                             │                              │ _publishing = true
  │                             │                              │ for each ActionEntry: invoke
  │                             │                              │ for each HandlerEntry: handler.Handle(in evt)
  │                             │                              │ _publishing = false
  │                             │                              │ if _dirty: Prune()
  │                             │ ◀──────────────────────────  │
  │ ◀────────────────────────── │                              │
```

If `Unsubscribe` is called from within a handler:
1. The channel marks the slot null (tombstone) and sets `_dirty`.
2. The current dispatch keeps iterating; later slots still fire.
3. After the loop exits, `Prune` collapses tombstones in one pass.

### 8.6 Rules followed (per the task contract)

| Rule                  | How                                                                            |
| --------------------- | ------------------------------------------------------------------------------ |
| No `UnityEvent`       | Bus uses `Action<T>` and a typed `IEventHandler<T>`; nothing from UnityEvents. |
| No static event       | Bus is an instance type. No `static event ...` anywhere.                       |
| No singleton          | No `public static T Instance`. Validator scan confirms.                        |
| No gameplay           | Implementation lives in Infrastructure; events are pure data carriers in Core. |
| No save integration   | `Infrastructure.Event` references only Core. No dependency on Save.            |

### 8.7 Tests

`ChaosWorld.Infrastructure.Event.Tests` (NUnit, `UNITY_INCLUDE_TESTS`)
covers:

- `EventBusTests` — dispatch to actions and `IEventHandler<T>`,
  unsubscribe, isolation between event types, registration-order
  guarantee, no-op publish with no subscribers, re-entrant subscribe /
  unsubscribe during publish, null-handler argument validation, live
  subscriber counting.
- `EventRecorderTests` — watch + start/stop, idempotent watch, clear
  resets ordinals, shared ordinal stream across types, unwatch detaches
  cleanly, capacity-bounded eviction.
- `EventReplayTests` — replay preserves order, replay of empty history,
  filtered replay by type name, replay terminates when the recorder is
  attached to the same bus.
- `EventScopeTests` — `using` block detaches every subscription,
  multiple scopes are independent, double-dispose is safe, subscribe
  after dispose throws `ObjectDisposedException`.

Test asmdef references = `{ ChaosWorld.Core,
ChaosWorld.Infrastructure.Event, UnityEngine.TestRunner,
UnityEditor.TestRunner }` — minimal, validator-enforced.

### 8.8 Editor tooling

`ChaosWorld.Tools.Editor.Event` (Editor-only) exposes
`Tools → Event → Debug Window`. It owns its own `EventBus`,
`EventRecorder` and `EventReplay` so it can be exercised without any
runtime composition — useful for manual verification before Bootstrap
gets unlocked to wire the real bus through.

---

## 9. Runtime Data Model

The runtime data model lives under `ChaosWorld.Data.Runtime`. It is **distinct
from** the persistence DTOs under `ChaosWorld.Data.Save` — that split is
deliberate and is what `Architecture rules → "no save coupling"` resolves to in
practice:

| Concern                          | Module                       | Shape                                                                                                   |
| -------------------------------- | ---------------------------- | ------------------------------------------------------------------------------------------------------- |
| Persistence DTO (JsonUtility)    | `ChaosWorld.Data.Save.*`     | `[Serializable]` class, **mutable** public fields. Owned by Save. **Schema versioning lives here.**     |
| Runtime data model               | `ChaosWorld.Data.Runtime.*`  | `[Serializable]`, **immutable**, no behavior, no save coupling, **no version stamp** (Save owns that).  |

The two layers are converted at the boundary by whichever orchestration
module eventually owns it (Bootstrap, once it is unlocked). The runtime
model has no `Version` field — versioning is an artifact of the
serialization format and stays in `Infrastructure.Save` / `Data.Save`.

### 9.1 Types

```
ChaosWorld.Data.Runtime
├── Common/
│   ├── Position2D       readonly struct (X, Y : float)
│   ├── HealthState      readonly struct (Current, Maximum) + IsAlive / Ratio
│   ├── CheckpointState  readonly struct (CheckpointId, Position) + HasCheckpoint
│   └── ChunkKey         readonly struct (X, Y : int)
│
├── PlayerState          Position, Health, Checkpoint, Inventory, Skills
├── WeaponState          BaseId, Tier, EvolutionId, Telemetry
├── BossState            LastEncounteredId, CurrentBossId, CurrentPhase,
│                        EncounterCount, DefeatedBossIds  (+ IsActiveEncounter)
├── WorldState           Seed, TimeTicks, ModifiedChunks, Ecology
│                        (ModifiedChunks = persistent world delta; chunk
│                         streaming is a presentation/gameplay concern.)
├── InventoryState       Capacity, Currency, Slots (List<InventoryEntry>)
├── SkillState           SkillPoints, UnlockedSkillIds, ActiveSkillIds
├── StatsState           MaxHealth, AttackPower, Defense, MoveSpeed,
│                        CriticalChance, MagicPower
├── TelemetryState       DamageDealt, DamageTaken, MagicDealt, Parries, DashCount
└── WorldEcologyState    KillCount, ResourceMined, NpcKilled, BlocksPlaced
```

### 9.2 Class diagram

```
                                ┌─────────────────┐
                                │   PlayerState   │
                                └─────────────────┘
                       ┌────────┬───────┬────────┬────────┬────────┐
                       ▼        ▼       ▼        ▼        ▼        
                 Position2D  Health  Checkpoint Inventory Skills
                            State     State     State    State

                                ┌─────────────────┐
                                │   WeaponState   │
                                └─────────────────┘
                                         │
                                         ▼
                                  TelemetryState

                                ┌─────────────────┐
                                │   WorldState    │
                                └─────────────────┘
                                 │              │
                                 ▼              ▼
                       [ChunkKey]              WorldEcologyState
                       (ModifiedChunks
                        = world delta)

   BossState   StatsState   SkillState   InventoryState  ← independent
                                            │
                                            ▼
                                  [InventoryEntry]
```

### 9.3 Rules followed

| Rule                  | How                                                                                                                                                                |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Serializable          | Every class and supporting struct is `[Serializable]`.                                                                                                             |
| Immutable where possible | All public surface is `{ get; }` (readonly properties); fields on supporting structs are `readonly`. Mutation produces a new instance via the `With(...)` method. |
| No behavior           | Only constructors, `With(...)`, computed-property getters (e.g. `HealthState.IsAlive`, `BossState.IsActiveEncounter`), and `ToString`. No commands, no IO, no events.|
| No events             | No `event`, no `UnityEvent`, no reference to `Core.Events`. The data model does not know it is being observed.                                                     |
| No save coupling      | No reference to `ChaosWorld.Data.Save.*` or `ChaosWorld.Infrastructure.Save`. The persistence boundary maps DTOs ↔ runtime states externally.                       |
| No Unity object refs  | No `UnityEngine.Object` derivatives. The only Unity dependency is `[Serializable]` (`System.SerializableAttribute`). No `Vector2`, no `GameObject`, no SO refs.    |
| No version stamp      | Runtime types have no `Version` field and no `CurrentVersion` constant. Versioning is a property of the persistence format (`SaveVersion`, `SaveMetadata.schemaVersion`) and lives only in Save. |

### 9.4 Sample state

```csharp
using ChaosWorld.Data.Runtime;
using ChaosWorld.Data.Runtime.Common;
using Entry = ChaosWorld.Data.Runtime.InventoryState.InventoryEntry;

var player = new PlayerState(
    position:   new Position2D(12.5f, -3f),
    health:     HealthState.Full(100),
    checkpoint: new CheckpointState("village_a", new Position2D(0, 0)),
    inventory:  new InventoryState(
        capacity: 8,
        currency: 250,
        slots: new[]
        {
            new Entry("iron_ore", 7),
            new Entry("wood",     3),
        }),
    skills: new SkillState(
        skillPoints:      2,
        unlockedSkillIds: new[] { "dash", "parry" },
        activeSkillIds:   new[] { "dash" }));

// take a hit, advance counters — no mutation, only new instances:
var hurt = player
    .With(health: player.Health.WithCurrent(70));

var world = new WorldState(
    seed:           1337,
    timeTicks:      System.TimeSpan.FromMinutes(12).Ticks,
    modifiedChunks: new[] { new ChunkKey(0, 0), new ChunkKey(0, 1) },
    ecology:        new WorldEcologyState(killCount: 4, resourceMined: 18));

var sword = new WeaponState(
    baseId:      "sword",
    tier:        2,
    evolutionId: "flame",
    telemetry:   new TelemetryState(damageDealt: 540, parries: 9));
```

### 9.5 Tests

`ChaosWorld.Data.Tests` (NUnit, `UNITY_INCLUDE_TESTS`) covers:

- `PlayerStateTests` — defaults, sub-state composition, `With` immutability,
  `HealthState` clamping, `CheckpointState.HasCheckpoint`.
- `WeaponStateTests` — defaults, full-field construction, `With` partial
  updates, telemetry replacement composes correctly.
- `WorldStateTests` — defaults, full construction, `ModifiedChunks`
  immutability across `With`, persistent-delta semantics (the delta
  survives unrelated `With` calls), ecology advancement, derived `Time`
  from ticks, `ChunkKey` equality.
- `CounterStateTests` — `TelemetryState`, `WorldEcologyState`, `StatsState`:
  empty defaults, `With` produces new instances with merged fields.
- `CollectionStateTests` — `InventoryState` (slots immutability, entry
  validation), `SkillState` (unlocked / active lists), `BossState`
  (`IsActiveEncounter`, defeated list immutability, `EncounterCount`
  increment composes via `With`).

Test asmdef references = `{ ChaosWorld.Data, UnityEngine.TestRunner,
UnityEditor.TestRunner }` — Core not needed (Data already depends on Core
and the runtime types reach no Core API). Validator-enforced.

---

## 10. What this foundation still does *not* decide

Deliberately left open until requested:

- DI container vs. plain constructor injection inside Bootstrap.
- Wiring of `IEventBus` through Bootstrap (Bootstrap is currently
  architecture-locked).
- Input abstraction shape (`Core.IInputSource`).
- Scene structure beyond "there is a boot scene".
- Mobile-branch platform defines and `includePlatforms` tweaks.
- Compression on by default for saves (currently plumbed but disabled).
- Binary save adapter (interface in place; no implementation yet).
- Persisted event log (events do not feed into Save by current contract).

Each of these is a design decision that should be made once gameplay starts
demanding it, not preemptively.
