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
    │   ├── World/                        ← runtime world (chunks, generation)
    │   │   ├── ChaosWorld.Gameplay.World.asmdef
    │   │   ├── Block.cs
    │   │   ├── IChunk.cs
    │   │   ├── Chunk.cs
    │   │   ├── CellMutation.cs           ← OldBlock, NewBlock, Timestamp
    │   │   ├── ChunkDelta.cs             ← cell → CellMutation
    │   │   ├── ChunkGenerator.cs
    │   │   ├── ChunkManager.cs
    │   │   ├── WorldSeed.cs              ← + Derive(string stream)
    │   │   ├── WorldClock.cs             ← AdvanceTicks(long), no Tick(TimeSpan)
    │   │   ├── WorldBounds.cs
    │   │   ├── StructurePlacement.cs
    │   │   ├── WorldRuntime.cs           ← AdvanceTicks(long), no Tick(TimeSpan)
    │   │   └── Tests/
    │   │       ├── ChaosWorld.Gameplay.World.Tests.asmdef
    │   │       ├── WorldPrimitivesTests.cs
    │   │       ├── ChunkTests.cs
    │   │       ├── ChunkGeneratorTests.cs
    │   │       ├── ChunkManagerTests.cs
    │   │       └── WorldRuntimeTests.cs
    │   ├── Combat/                        ← runtime combat (attacks, damage, parry, iframes)
    │   │   ├── ChaosWorld.Gameplay.Combat.asmdef
    │   │   ├── Faction.cs                 ← byte-tagged factions (Player / Enemy / …)
    │   │   ├── HitboxShape.cs             ← ForwardLine / Radius / Box
    │   │   ├── AttackPhase.cs             ← Windup → Active → Recovery → Done
    │   │   ├── DamageSource.cs            ← Melee / Projectile / Environment / Reflected
    │   │   ├── IAttacker.cs
    │   │   ├── IDamageable.cs
    │   │   ├── IHitReceiver.cs
    │   │   ├── Cooldown.cs                ← readonly struct, tick-based
    │   │   ├── CombatClock.cs             ← AdvanceTicks(long)
    │   │   ├── AttackDefinition.cs        ← immutable attack data
    │   │   ├── AttackRuntime.cs           ← in-flight attack (phase tracker)
    │   │   ├── AttackSequence.cs          ← combo chain
    │   │   ├── DamageContext.cs           ← resolver → system input
    │   │   ├── DamageResult.cs            ← system → events output
    │   │   ├── Targeting.cs               ← faction + hitbox math (pure)
    │   │   ├── HitResolver.cs             ← candidates → DamageContext stream
    │   │   ├── DamageSystem.cs            ← applies damage, handles iframes
    │   │   ├── CombatRuntime.cs           ← façade: BeginAttack/Dash/Parry, AdvanceTicks
    │   │   ├── Events/                    ← combat-internal IEvent structs
    │   │   │   ├── AttackStarted.cs
    │   │   │   ├── AttackEnded.cs
    │   │   │   ├── HitConfirmed.cs
    │   │   │   ├── IframesGranted.cs
    │   │   │   └── TargetDowned.cs
    │   │   └── Tests/
    │   │       ├── ChaosWorld.Gameplay.Combat.Tests.asmdef
    │   │       ├── TestSupport.cs         ← RecordingBus + TestEntity
    │   │       ├── CooldownTests.cs       (Cooldown + CombatClock)
    │   │       ├── AttackRuntimeTests.cs  (AttackDefinition + AttackRuntime + AttackSequence)
    │   │       ├── DamageSystemTests.cs
    │   │       ├── HitResolverTests.cs    (Targeting + HitResolver)
    │   │       └── CombatRuntimeTests.cs
    │   ├── Weapon/                        ← runtime weapon (tier/profile, no Combat coupling)
    │   │   ├── ChaosWorld.Gameplay.Weapon.asmdef
    │   │   ├── IWeapon.cs
    │   │   ├── IWeaponUser.cs
    │   │   ├── WeaponTier.cs               ← Mundane → Mythic (stat band)
    │   │   ├── WeaponEvolutionProfile.cs   ← {Id, Modifier, Mechanics, Priority} — replaces the enum
    │   │   ├── WeaponMechanics.cs          ← [Flags]: PiercesArmor / AoE / ExtendsParry / GrantsIframes / DashChain
    │   │   ├── WeaponDefinition.cs         ← immutable: id, tier, base damage/range/cooldown
    │   │   ├── WeaponTelemetry.cs          ← snapshot of 5 behavioral counters
    │   │   ├── WeaponModifier.cs           ← stats-only: ForTier / Combine (integer percent math)
    │   │   ├── WeaponContext.cs            ← resolved attack snapshot (façade → Bootstrap)
    │   │   ├── WeaponLoadout.cs            ← per-user mutable state (CurrentEvolutionProfile + cooldown)
    │   │   ├── WeaponResolver.cs           ← pure telemetry → profile (weighted normalization)
    │   │   ├── WeaponRuntime.cs            ← façade: Equip/Unequip/Attack/EvaluateEvolution
    │   │   ├── Events/                     ← weapon-internal IEvent structs
    │   │   │   ├── WeaponEquipped.cs
    │   │   │   ├── WeaponUnequipped.cs
    │   │   │   ├── WeaponEvolved.cs
    │   │   │   └── WeaponAttackPerformed.cs
    │   │   └── Tests/
    │   │       ├── ChaosWorld.Gameplay.Weapon.Tests.asmdef
    │   │       ├── TestSupport.cs          ← RecordingBus + TestUser + TestWeapon
    │   │       ├── WeaponResolverTests.cs
    │   │       ├── WeaponModifierTests.cs
    │   │       ├── WeaponRuntimeEquipTests.cs
    │   │       ├── WeaponRuntimeAttackTests.cs
    │   │       └── WeaponRuntimeEvolutionTests.cs
    │   └── Boss/                          ← runtime boss (phases, behaviors, memory-driven final boss)
    │       ├── ChaosWorld.Gameplay.Boss.asmdef
    │       ├── IBoss.cs
    │       ├── IBossTarget.cs
    │       ├── BossDefinition.cs           ← immutable: id, baseMaxHealth, phases, behaviors
    │       ├── BossPhase.cs                ← {Id, HealthThresholdPercent, DamageMult%, CooldownMult%, BehaviorId}
    │       ├── BossBehavior.cs             ← static patterns + base damage / range / cooldown
    │       ├── BossMemory.cs               ← snapshot of 5 behavioral counters (FromState adapter)
    │       ├── BossReward.cs               ← {BossId, WeaponProfileId, Score, Ts}
    │       ├── BossSnapshot.cs             ← read-only encounter view
    │       ├── BossEncounter.cs            ← per-target mutable state (phase index + behavior)
    │       ├── BossResolver.cs             ← pure: GenerateFinalBoss / ResolveReward / ResolveWeaponProfileId
    │       ├── BossRuntime.cs              ← façade: Start / Advance / Complete / GenerateFinalBoss
    │       ├── Events/                     ← boss-internal IEvent structs
    │       │   ├── BossEncounterStarted.cs
    │       │   ├── BossPhaseAdvanced.cs
    │       │   └── BossEncounterCompleted.cs
    │       └── Tests/
    │           ├── ChaosWorld.Gameplay.Boss.Tests.asmdef
    │           ├── TestSupport.cs          ← RecordingBus + TestTarget + TestBoss + Defs
    │           ├── BossDefinitionTests.cs
    │           ├── BossResolverTests.cs
    │           └── BossRuntimeTests.cs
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
ChaosWorld.Gameplay.World.Tests       (Tests) → Gameplay.World, Data,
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

## 10. World Runtime

First gameplay subdomain to land. Lives in `ChaosWorld.Gameplay.World`
(references: `Core`, `Data`, `Gameplay`). Pure C# at runtime — no
`UnityEngine.*`, no tilemap, no rendering, no AI, no combat, no save
integration.

### 10.1 Public API (façade)

```
WorldRuntime
├── Generate(WorldSeed seed,
│            IReadOnlyList<StructurePlacement> structures = null)
├── Load   (ChunkKey)   → IChunk          // streaming-style: callers decide
├── Unload (ChunkKey)   → bool            // chunk dropped, delta retained
├── GetBlock(int worldX, int worldY)      → Block
├── SetBlock(int worldX, int worldY, Block)        // records CellMutation
├── AdvanceTicks(long ticks)              // → WorldClock.AdvanceTicks
├── ToChunk(worldX, worldY)               → ChunkKey   (static, floor-divides)
├── IsLoaded(ChunkKey)
├── LoadedChunkKeys   : IEnumerable<ChunkKey>
├── ModifiedChunkKeys : IEnumerable<ChunkKey>
└── TryGetDelta(ChunkKey, out ChunkDelta)

WorldSeed
├── Value : ulong
├── DeriveChunkSeed(ChunkKey) → ulong
└── Derive(string stream)     → WorldSeed   e.g. "terrain", "caves",
                                                  "ore", "structure"

WorldClock
├── TimeTicks : long
├── Time      : TimeSpan
├── AdvanceTicks(long ticks)              // ticks ≥ 0
└── Reset(long ticks = 0)

IChunk / Chunk
├── Key, Size, Get(lx,ly), Set(lx,ly,block)
└── IsDirty : bool                        // flips on the first changing Set
                                          // (no `Version` counter)

ChunkDelta
├── Key : ChunkKey
├── Set(lx, ly, Block oldBlock, Block newBlock, long timestamp)
│       // Cumulative: first call records pristine OldBlock; subsequent
│       // calls on the same cell preserve OldBlock and only update
│       // NewBlock + Timestamp.
├── TryGet(lx, ly, out CellMutation)
├── ApplyTo(IChunk)                       // dispatches NewBlock per cell
├── Enumerate() → (lx, ly, CellMutation)
├── MutationCount, IsEmpty, Clear()

CellMutation  (readonly struct, [Serializable])
└── OldBlock : Block,  NewBlock : Block,  Timestamp : long
```

Contract:
1. `Generate(seed)` must be called once before any chunk / block API.
2. Reads of an out-of-bounds cell return `Block.Air`. Writes to an
   out-of-bounds cell throw `ArgumentOutOfRangeException`.
3. Reads / writes targeting an unloaded chunk throw
   `InvalidOperationException`. The runtime never silently loads chunks
   (chunk streaming is a higher-level concern).
4. Identical `(seed, structures, key)` always yields a byte-identical
   chunk (no `System.Random`, no time, no IO in the generator).
5. `SetBlock` is no-op when the new value equals the current cell; the
   chunk is not marked dirty and no `CellMutation` is recorded.

### 10.2 Class diagram

```
                   ┌─────────────────────────┐
                   │      WorldRuntime       │   public façade
                   │ Generate / Load /       │
                   │ GetBlock / SetBlock /   │
                   │ AdvanceTicks(long)      │
                   └─────────────────────────┘
                       │             │
                       ▼             ▼
              ┌─────────────┐    ┌──────────────────┐
              │ ChunkManager│    │   WorldClock     │
              │ • loaded[]  │    │ • TimeTicks(long)│
              │ • deltas[]  │    │ • AdvanceTicks   │
              └─────────────┘    └──────────────────┘
                  │       │
                  ▼       ▼
        ┌────────────┐   ┌─────────────────────────┐
        │ChunkGener. │   │       ChunkDelta        │ (per chunk; survives unload)
        │ • terrain  │   │ Key                     │
        │ • caves    │   │ Set(lx,ly, old, new, t) │
        │ • ore      │   │ TryGet → CellMutation   │
        │ • structure│   │ ApplyTo(IChunk)         │
        │ (4 streams │   └─────────────────────────┘
        │  via Derive│              │  contains
        │  ("name")) │              ▼
        └────────────┘     ┌─────────────────────┐
              │            │   CellMutation      │ readonly struct
              │ Generate   │ OldBlock : Block    │ [Serializable]
              │            │ NewBlock : Block    │
              │            │ Timestamp: long     │
              ▼            └─────────────────────┘
            ┌─────────────────────┐
            │       Chunk         │  Block[Size*Size]
            │  • Key (ChunkKey)   │  IsDirty : bool
            │  • Size = 32        │  (no Version counter)
            │  • Get / Set / Raw  │
            └─────────────────────┘
                       ▲ implements
                       │
                  ┌──────────┐
                  │  IChunk  │  Key, Size, Get, Set, IsDirty
                  └──────────┘

Supporting value types (all readonly struct, all [Serializable]):
   WorldSeed        Mix64, DeriveChunkSeed, Derive(string) ← named streams
   WorldBounds      Unbounded | Box(min,max).Contains
   StructurePlacement   (id, anchorChunk, lx,ly, w,h, blockId).OverlapsChunk
   Block            (ushort Id)        + BlockId.{Air, Stone, Dirt,
                                          Grass, Ore, Structure}
```

`Chunk.Size = 32` (constant edge length, block-space).

### 10.3 Chunk lifecycle

```
caller                WorldRuntime              ChunkManager           ChunkGenerator
  │                       │                          │                       │
  │  Generate(seed)       │                          │                       │
  │ ────────────────────▶ │                          │                       │
  │                       │ new ChunkGenerator(seed, structs)                │
  │                       │ new ChunkManager(gen, bounds)                    │
  │                       │                          │                       │
  │  Load(key)            │                          │                       │
  │ ────────────────────▶ │  Load(key)               │                       │
  │                       │ ───────────────────────▶ │                       │
  │                       │                          │  bounds.Contains(key) │
  │                       │                          │  cached? → return     │
  │                       │                          │  else:                │
  │                       │                          │   Generate(key) ──────▶ │
  │                       │                          │ ◀──── pristine Chunk    │
  │                       │                          │  delta.ApplyTo(chunk) (replays mutations)
  │                       │                          │  cache and return     │
  │                       │ ◀────── IChunk           │                       │
  │ ◀──────── IChunk      │                          │                       │
  │                       │                          │                       │
  │  SetBlock(wx,wy,b)    │                          │                       │
  │ ────────────────────▶ │ key,lx,ly = ToChunk(wx,wy)                       │
  │                       │ chunk = mgr.GetLoaded(key)  (throws if null)     │
  │                       │ old = chunk.Get(lx,ly); if old == b → return     │
  │                       │ chunk.Set(lx,ly,b)       (flips IsDirty)         │
  │                       │ mgr.GetOrCreateDelta(key)                        │
  │                       │   .Set(lx,ly, old, b, Clock.TimeTicks)           │
  │                       │   → records CellMutation(old, b, t)              │
  │                       │                          │                       │
  │  Unload(key)          │                          │                       │
  │ ────────────────────▶ │  Unload(key)             │                       │
  │                       │ ───────────────────────▶ │ remove from loaded[]  │
  │                       │                          │ delta[key] retained   │
  │                       │                          │                       │
  │  Load(key)  again     │                          │                       │
  │ ────────────────────▶ │ → Generate again → delta.ApplyTo → return        │
  │                       │ (deterministic re-creation: same seed, same key, │
  │                       │  same generator → same pristine chunk, then the  │
  │                       │  retained delta is re-applied.)                  │
```

### 10.4 Generation passes

The master `WorldSeed` is split into four independent streams via
`WorldSeed.Derive(string)` at generator construction:

| Stream name   | Used by                                              |
| ------------- | ---------------------------------------------------- |
| `"terrain"`   | `SurfaceHeight(terrainSeed, globalX)` (pass 1)       |
| `"caves"`     | per-cell carve hash (pass 2)                         |
| `"ore"`       | per-cell ore hash (pass 3)                           |
| `"structure"` | reserved for future fixed-placement procgen (pass 4) |

`Derive` hashes the stream name through FNV-1a 64-bit (stable across
runtimes — `string.GetHashCode` is **not** used) and XORs / mixes it
with the master seed. The contract is "different names diverge, same
name converges". Adding or changing the carving algorithm cannot
accidentally shift terrain or ore.

The generator runs in this fixed order per chunk:

| # | Pass         | Source       | Behaviour                                                                                                |
| - | ------------ | ------------ | -------------------------------------------------------------------------------------------------------- |
| 1 | Terrain      | procedural   | `SurfaceHeight(terrainSeed, globalX)` ∈ [-16, 16]. Air above, Grass at the line, Dirt for 3 cells, Stone below. |
| 2 | Caves        | procedural   | Per-cell hash against `caveSeed`; if `hash & 0xFF < 14` (~5.5%) and cell is solid → Air.                  |
| 3 | Resources    | procedural   | Per-cell hash against `oreSeed`; if `hash & 0xFF < 4` (~1.5%) and cell is Stone → Ore.                    |
| 4 | Structures   | fixed        | Every `StructurePlacement` whose footprint overlaps the chunk is stamped on top. Multi-chunk OK.          |

All hashes go through `WorldSeed.Mix64` (SplitMix64 finalizer). No
`System.Random`, no clock, no IO. The output is byte-stable across runs,
machines and platforms.

### 10.5 ChunkDelta vs `WorldState.ModifiedChunks`

| Layer                      | Type                                                        | Purpose                                                                                                                                                              |
| -------------------------- | ----------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Runtime (Gameplay.World)   | `ChunkDelta` — `Dictionary<cellIdx, CellMutation>` per chunk | Mutation tracker that survives unload/reload **in memory**. Each entry is a `CellMutation { OldBlock, NewBlock, Timestamp }`, cumulative from the pristine value.    |
| Persistence (Data.Runtime) | `WorldState.ModifiedChunks : IReadOnlyList<ChunkKey>`       | The set of chunks the player has touched, intended for serialisation.                                                                                                |

`ChunkDelta` and `WorldState` know nothing about each other. Mapping
between them is a future boundary concern owned by whichever module
eventually wires save integration (currently locked).

`CellMutation` semantics:
- `OldBlock` — the pristine value at the moment the cell was **first**
  mutated. Repeated writes to the same cell preserve this — the field
  always represents the diff against the generator.
- `NewBlock` — the current overridden value (latest write).
- `Timestamp` — `WorldClock.TimeTicks` at the latest write
  (`long` ticks; same scale as `TimeSpan.Ticks`).

### 10.6 Rules followed (per the task contract)

| Rule                  | How                                                                                                                       |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| 2D only               | All addressing is `(x, y)` over `int`. No depth, no Z, no 3D types anywhere in the API surface.                            |
| Deterministic gen     | `WorldSeed.Mix64`, per-cell hashing, no `System.Random`, no time, no IO. Test asserts identical chunks for identical seed. |
| Seed based            | `Generate(WorldSeed seed, …)` is the only entry; the seed flows through `DeriveChunkSeed(key)` into every pass.            |
| Chunk streaming ready | `Load` / `Unload` are explicit. The runtime never auto-loads on read. `Get/SetBlock` throw on an unloaded chunk.            |
| No combat / AI        | Module has no health, damage, agent, behaviour tree, or perception type.                                                  |
| No save integration   | No reference to `Infrastructure.Save` or `Core.Save`. `ChunkDelta` is in-memory only.                                     |
| No rendering          | No `MonoBehaviour`, no `UnityEngine.Object`, no mesh / sprite / camera type.                                              |
| No tilemap            | No reference to `UnityEngine.Tilemaps.*`. Block grid is a plain `Block[]`.                                                |
| Immutable WorldState  | Zero references to `ChaosWorld.Data.Runtime.WorldState` from this module.                                                 |
| Hybrid gen            | Passes 1–3 = procedural (terrain / caves / resources); pass 4 = fixed (`StructurePlacement` for boss zones / landmarks).  |

### 10.7 Tests

`ChaosWorld.Gameplay.World.Tests` (NUnit, `UNITY_INCLUDE_TESTS`) covers:

- `WorldPrimitivesTests` — `WorldSeed.DeriveChunkSeed` determinism +
  distinctness; **`WorldSeed.Derive(string)`** determinism per stream,
  different streams diverge, different master seeds diverge, null throws;
  `WorldBounds` (unbounded vs box, invalid box throws);
  **`WorldClock`** — zero start, `AdvanceTicks` accumulates, negative
  delta throws, zero is a no-op, `Reset`; `StructurePlacement`
  (full-inside-anchor overlap, multi-chunk border overlap, invalid size
  throws).
- `ChunkTests` — `Chunk` (default = all Air, not dirty; `Set` marks the
  chunk dirty; setting an unchanged cell does not mark dirty;
  out-of-range throws); **`ChunkDelta`** + **`CellMutation`** (empty
  default; `Set` records `(OldBlock, NewBlock, Timestamp)`; repeated
  `Set` on the same cell preserves the pristine `OldBlock` and updates
  `NewBlock` + `Timestamp`; `ApplyTo` writes each `NewBlock` and marks
  the chunk dirty; applying a delta to a foreign chunk throws;
  out-of-range throws; `Enumerate` yields one tuple per cell;
  `CellMutation` equality and default value).
- `ChunkGeneratorTests` — determinism (same seed/key → identical chunk),
  different seeds → at least one different cell, pristine chunk reports
  `IsDirty == false`, surface row contains `Grass`/`Air` (using
  `seed.Derive("terrain")`), structure stamp hits the expected cells,
  structure outside chunk has no effect, multi-chunk structure stamps
  both sides of the border.
- `ChunkManagerTests` — `Load` caches and is idempotent; `Load`
  out-of-bounds throws; `Unload` drops the cached chunk but retains the
  delta; reload after unload reapplies the delta on top of regen;
  `ModifiedChunkKeys` lists every chunk with a non-empty delta;
  `DiscardDelta` removes it.
- `WorldRuntimeTests` — every API throws before `Generate`; `Get/SetBlock`
  on an unloaded chunk throws; after `Load` they work; `SetBlock` records
  a `CellMutation` with the pristine `OldBlock`, the requested `NewBlock`,
  and the current `WorldClock.TimeTicks` as `Timestamp`; repeated writes
  on the same cell preserve `OldBlock` and update `NewBlock` + `Timestamp`;
  same-value `SetBlock` is a no-op (no mutation recorded, no dirty flip);
  modified chunks show up in `ModifiedChunkKeys`; unload + reload
  preserves player-placed blocks; out-of-bounds reads return `Block.Air`,
  out-of-bounds writes throw; `ToChunk` floor-divides correctly across
  negative coords; **`AdvanceTicks(long)`** advances `WorldClock`,
  negative delta throws; two `WorldRuntime` instances with the same seed
  produce identical chunks (end-to-end determinism).

Test asmdef references = `{ ChaosWorld.Gameplay.World, ChaosWorld.Data,
UnityEngine.TestRunner, UnityEditor.TestRunner }` — minimal,
validator-enforced.

---

## 11. Combat Runtime

`Gameplay/Combat/` — 2D, deterministic, no animation, no VFX, no AI, no
save integration, no UI, no physics engine. Pure C# orchestration of
attacks, damage, parry, iframes, and combat-time events.

### 11.1 Public API (façade)

```
CombatRuntime
├── ctor(IEventBus bus, CombatClock clock = null)
├── Clock : CombatClock        // AdvanceTicks(long)
├── Damage : DamageSystem
├── Hits   : HitResolver
├── RegisterTarget(IDamageable)
├── UnregisterTarget(IDamageable)
├── BeginAttack(IAttacker, in AttackDefinition) → AttackRuntime (null if on cooldown)
├── CancelAttack(AttackRuntime)
├── BeginDash(IDamageable, dirX, dirY, distance, iframeTicks, cooldownTicks) → bool
├── GrantIframes(IDamageable, iframeTicks, sourceTag)
├── BeginParry(IDamageable, windowTicks, cooldownTicks) → bool
├── IsParryActive(IDamageable) → bool
├── GetCooldown(actorId, actionKey) → Cooldown
└── AdvanceTicks(long ticks)     // drives clock, attack phases, hit resolution,
                                 // parry-window expiry, AttackEnded
```

Contract:

1. Every combat **action** publishes events. Action ↔ event matrix:

   | Action                            | Events published                                                                |
   | --------------------------------- | ------------------------------------------------------------------------------- |
   | `BeginAttack` (succeeds)          | `AttackStarted`                                                                 |
   | Active tick, target hit           | `HitConfirmed`, `DamageDealt`, `DamageTaken` (per **newly-resolved** target)    |
   | Active tick, kills target         | (above) + `TargetDowned`                                                        |
   | Active tick, parried              | `ParrySucceeded`                                                                |
   | Attack reaches Done               | `AttackEnded` (`Cancelled = false`)                                             |
   | `CancelAttack`                    | `AttackEnded` (`Cancelled = true`)                                              |
   | `BeginDash`                       | `DashUsed` + `IframesGranted` (`SourceTag = "dash"`)                            |
   | `GrantIframes`                    | `IframesGranted` (caller-supplied source tag)                                    |

   The Active phase may span multiple ticks; resolution runs **every
   tick** the attack is Active but each target is processed at most once
   per swing. The dedup gate is `AttackRuntime.ResolvedTargets` — see §11.3.
   `AttackEnded` carries no hit count: combat itself stores no
   telemetry; a downstream subscriber aggregates `HitConfirmed` if needed.

   `DamageDealt`, `DamageTaken`, `DashUsed`, `ParrySucceeded` live in
   `Core.Events.Domain` (cross-cutting, telemetry-shared).
   `AttackStarted`, `AttackEnded`, `HitConfirmed`, `IframesGranted`,
   `TargetDowned` live in `Gameplay.Combat.Events` (combat-runtime-only).

2. **Determinism**: no `System.Random`, no wall clock, no IO. Crits are
   a flag on `AttackDefinition`, not RNG. `HitResolver` preserves the
   candidate iteration order so identical (registry, attack) pairs
   produce byte-identical event sequences.

3. **Streaming-equivalent** of `WorldRuntime`: combat never invents
   actors — callers register `IDamageable` targets explicitly via
   `RegisterTarget`.

4. **No engine coupling**: positions are `Data.Runtime.Common.Position2D`
   (pure C# struct, no `Vector2`). No `MonoBehaviour`, no
   `UnityEngine.Object`, no coroutines, no `UnityEvent`.

5. Combat depends only on `Core` (event contracts + cross-cutting event
   structs) and `Data` (`Position2D`, `HealthState`). Bootstrap injects
   the concrete `EventBus` from `Infrastructure.Event` at composition
   time; combat itself does **not** reference `Infrastructure.Event`,
   keeping the dependency graph clean.

### 11.2 Class diagram

```
                       ┌──────────────────────────────┐
                       │        CombatRuntime         │   public façade
                       │  BeginAttack / Dash / Parry  │
                       │  AdvanceTicks(long)          │
                       └──────────────────────────────┘
                            │      │      │      │
            ┌───────────────┘      │      │      └──────────────────┐
            ▼                      ▼      ▼                         ▼
     ┌────────────┐         ┌────────────┐  ┌──────────────────┐   ┌────────────┐
     │CombatClock │         │HitResolver │  │  DamageSystem    │   │  IEventBus │
     │ TimeTicks  │         │ Resolve →  │  │ Apply(in ctx) →  │   │  (Core)    │
     │ Advance…   │         │ DmgContext │  │ DamageResult     │   └────────────┘
     └────────────┘         └────────────┘  │ Parried(in ctx)  │
                                ▲           └──────────────────┘
                                │ uses
                                ▼
                          ┌────────────────┐
                          │   Targeting    │  pure: faction + hitbox math
                          └────────────────┘

   In-flight attacks
   ─────────────────
        ┌─────────────────────┐         ┌────────────────────┐
        │   AttackRuntime     │ holds → │ AttackDefinition   │ readonly struct
        │ Phase / Elapsed     │         │ Id, BaseDamage,    │ Windup/Active/
        │ ResolvedTargets     │         │ Hitbox, Range,     │ Recovery/Cooldown
        │   (HashSet<string>) │         │ IsCritical, Source │
        │ HasResolvedTarget   │         └────────────────────┘
        │ MarkTargetResolved  │     ← per-target dedup; no count, no telemetry
        └─────────────────────┘

        ┌───────────────────┐
        │  AttackSequence   │ combo chain: list<AttackDefinition> + ChainWindowTicks
        └───────────────────┘

   Cooldowns (per actor × action key)
   ──────────────────────────────────
        ┌───────────────────┐
        │   Cooldown        │ readonly struct: ExpiresAtTicks
        │   IsReady(now)    │ + TriggerAt(now, duration)
        └───────────────────┘

   Interfaces (implemented outside Combat)
   ───────────────────────────────────────
        IAttacker     { AttackerId, Position, FacingX/Y, Faction }
        IDamageable   { TargetId, Position, Faction, Health, MaxHealth,
                        IsAlive, IsIframed, IframeUntilTicks,
                        ReceiveDamage(int), GrantIframes(long) }
        IHitReceiver  { TryParry(in DamageContext) → bool,
                        OnHit(in DamageResult) }  ← optional behavioural hook

   Events (in Gameplay.Combat.Events, implementing Core.Events.IEvent)
   ──────────────────────────────────────────────────────────────────
        AttackStarted  AttackEnded  HitConfirmed  IframesGranted  TargetDowned
```

### 11.3 Combat loop

```
caller                    CombatRuntime                  DamageSystem / Resolver
  │                            │                                 │
  │ RegisterTarget(damageable) │                                 │
  │ ─────────────────────────▶ │ _targets.Add(t)                 │
  │                            │                                 │
  │ BeginAttack(att, def)      │                                 │
  │ ─────────────────────────▶ │ if cooldown not ready → null    │
  │                            │ new AttackRuntime(att, def, t0) │
  │                            │ trigger cooldown                │
  │                            │ Publish(AttackStarted)          │
  │                            │ (if WindupTicks == 0)           │
  │                            │   ResolveIfActive(atk)          │
  │ ◀──── AttackRuntime        │                                 │
  │                            │                                 │
  │ AdvanceTicks(N)            │                                 │
  │ ─────────────────────────▶ │ Clock.AdvanceTicks(N)           │
  │                            │ for each active attack:         │
  │                            │   atk.AdvanceTicks(N)           │
  │                            │   if Phase == Active:           │
  │                            │     Resolve(atk, _targets) ───▶ │ iterate + filter
  │                            │                                 │   (faction, hitbox)
  │                            │                                 │   → DamageContext[]
  │                            │   for each ctx:                 │
  │                            │     if atk.HasResolvedTarget    │
  │                            │        (ctx.Target.TargetId):   │
  │                            │       continue   ← dedup gate   │
  │                            │     if parry-window OR          │
  │                            │        IHitReceiver.TryParry:   │
  │                            │       DamageSystem.Parried ───▶ │ result.WasParried
  │                            │       Publish(ParrySucceeded)   │
  │                            │     else:                       │
  │                            │       DamageSystem.Apply  ────▶ │ check iframes
  │                            │                                 │ mutate Health
  │                            │     IHitReceiver.OnHit(result)  │
  │                            │     atk.MarkTargetResolved      │
  │                            │       (ctx.Target.TargetId)     │
  │                            │     if result.Connected:        │
  │                            │       Publish(HitConfirmed)     │
  │                            │       Publish(DamageDealt)      │
  │                            │       Publish(DamageTaken,      │
  │                            │         remaining =             │
  │                            │           ctx.Target.Health)    │
  │                            │       if TargetDowned:          │
  │                            │         Publish(TargetDowned)   │
  │                            │   if Phase == Done:             │
  │                            │     Publish(AttackEnded)        │
  │                            │     remove from active list     │
  │                            │ Expire stale parry windows      │
```

> The Active phase may span many ticks; resolution re-runs each tick.
> The dedup gate (`HasResolvedTarget`) is what prevents duplicate hits,
> replacing the prior one-shot `HitsResolved` flag.
> `DamageResult` no longer carries `RemainingHealth`; `CombatRuntime`
> reads it directly from the target after `DamageSystem.Apply` mutates
> health (still required because `Core.Events.Domain.DamageTaken` keeps
> that field — and Event is locked).

### 11.4 Rules followed (per the task contract)

| Rule                  | How                                                                                                                       |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| 2D only               | Positions are `Position2D` (X, Y). Hitboxes are 2D circle / box / forward-line. No 3D types.                              |
| Deterministic         | No `System.Random`. Crits are flagged on `AttackDefinition`, not rolled. `HitResolver` preserves candidate order.          |
| No animation          | Combat has no `AnimationClip`, no playback hook, no animator coupling. `AttackPhase` is a pure timing concept.             |
| No VFX                | No particle / trail / postFX reference. `DamageResult` carries data, never visuals.                                       |
| No AI                 | No behaviour tree, no perception, no decision-maker. Combat is told who attacks whom and resolves the rules.               |
| No save               | No reference to `Infrastructure.Save` or `Core.Save`. State is in-memory only.                                            |
| No UI                 | No reference to `Presentation.UI`. Events surface state; UI subscribes downstream.                                        |
| No physics engine     | No `UnityEngine.Physics*`, no raycast, no Rigidbody. Hitbox tests are pure math in `Targeting`.                            |
| Telemetry-ready       | Every action emits an event. `DamageDealt`, `DamageTaken`, `DashUsed`, `ParrySucceeded` carry the telemetry-shaped fields. |
| No weapon evolution   | No reference to weapon tier, evolution, upgrade. `AttackDefinition` is the only damage source and is immutable.            |
| No boss               | No reference to boss type. `IDamageable` is faction-agnostic; `TargetDowned` does not imply "enemy".                       |

### 11.5 Tests

`ChaosWorld.Gameplay.Combat.Tests` (NUnit, `UNITY_INCLUDE_TESTS`):

- `CooldownTests` — `Cooldown.Ready` is always ready; `TriggerAt`
  expires at `now + duration` (boundary tested); `Remaining` never
  negative; zero duration is immediately ready; negative throws;
  equality by expiry. Plus `CombatClockTests`: zero start, `AdvanceTicks`
  accumulates, negative throws, `Reset`.
- `AttackRuntimeTests` — `AttackDefinition` total = w+a+r; invalid
  active throws. `AttackRuntime` phase transitions across boundaries
  (Windup→Active→Recovery→Done); zero windup starts Active; `AdvanceTicks`
  is a no-op past Done; negative throws; `ResolvedTargets` starts empty;
  `MarkTargetResolved` adds (returns `true` first time, `false` for
  duplicate); `MarkTargetResolved(null)` throws; `Cancel` jumps to Done.
  `AttackSequence` walks steps, `Advance` returns false past the last,
  `Reset` rewinds, empty steps throw, negative chain window throws.
- `DamageSystemTests` — `Apply` reduces health by base damage; crit
  doubles; iframed target absorbs (no damage, `WasIframed = true`);
  damage > health clamps and sets `TargetDowned`; dead target is no-op;
  negative base damage is clamped to zero; `Parried` returns zero damage
  with `WasParried = true` and never mutates the target.
- `HitResolverTests` — `Targeting` rejects same-faction, neutral, and
  dead targets and accepts cross-faction live ones. Hitbox shapes:
  radius (in / on rim / out), box (inside / corner / outside),
  forward-line (in-front yes, behind no, lateral no). `HitResolver`
  preserves candidate iteration order, filters by faction and range,
  and stamps `AttackId` + `TimestampTicks` on every emitted
  `DamageContext`.
- `CombatRuntimeTests` — `BeginAttack` publishes `AttackStarted`
  immediately; hits resolve when Active is reached (`HitConfirmed` +
  `DamageDealt` + `DamageTaken`); a multi-tick Active phase does **not**
  double-hit the same target (per-target dedup via `ResolvedTargets`);
  a target registered mid-swing is still picked up on the next Active
  tick (proves resolution runs every tick, not as a one-shot);
  `AttackEnded` fires on Done; cooldown gates a second `BeginAttack`;
  iframes absorb cleanly with no `DamageDealt`; `BeginDash` grants
  iframes and publishes `DashUsed` + `IframesGranted`
  (with `SourceTag = "dash"`); dash cooldown is gated; `BeginParry`
  converts the next incoming hit into `ParrySucceeded` and consumes the
  window; parry windows expire on tick boundary; lethal damage publishes
  `TargetDowned`; two identical scenarios produce equal per-type event
  counts (determinism smoke); `CancelAttack` removes the attack and
  publishes `AttackEnded(Cancelled = true)`.

Test asmdef references = `{ ChaosWorld.Gameplay.Combat, ChaosWorld.Core,
ChaosWorld.Data, UnityEngine.TestRunner, UnityEditor.TestRunner }` —
validator-enforced. The test asmdef ships a minimal in-memory
`RecordingBus` (in `TestSupport.cs`) because `Infrastructure.Event` is a
Bootstrap-only leaf and is therefore unavailable to tests by policy.

---

## 12. Weapon Runtime

`Gameplay/Weapon/` — deterministic, no XP, no crafting, no upgrade
materials. The weapon's *form* is a function of how the player has been
playing: a snapshot read over the same five `TelemetryState` counters
that already feed the runtime data model. There is no progression
ladder — if the player's behavior mix changes, the weapon's evolution
changes with it.

Evolution is no longer an enum. The module resolves a
`WeaponEvolutionProfile` (a named, immutable `{Id, Modifier, Mechanics,
Priority}` bundle) by **weighted normalization** over all five
counters — every counter contributes to every profile's score, not
just the dominant one. `Priority` is the tie-break when scores match.

Architecturally the module sits strictly **upstream** of Combat: it
does **not** reference `Gameplay.Combat`. `WeaponRuntime.Attack`
returns a `WeaponContext` describing the resolved swing (carries
`ProfileId` + effective stats + mechanic flags); Bootstrap is
responsible for translating that into a `Combat.AttackDefinition` and
calling `CombatRuntime.BeginAttack`. The gameplay-sibling rule is
preserved by construction.

### 12.1 Public API (façade)

```
WeaponRuntime
├── ctor(IEventBus bus, WeaponResolver resolver = null)
├── Loadouts : IReadOnlyDictionary<string, WeaponLoadout>
├── Resolver : WeaponResolver
│
├── Equip(IWeaponUser, IWeapon, long timestampTicks)
│       → WeaponLoadout
│   - replaces any existing loadout for the user
│   - publishes WeaponUnequipped (old, if any) THEN WeaponEquipped (new)
│   - new loadout starts on Resolver.DefaultProfile
│
├── Unequip(IWeaponUser, long timestampTicks) → bool
│   - publishes WeaponUnequipped on success
│
├── GetLoadout(IWeaponUser) → WeaponLoadout | null
│
├── Attack(IWeaponUser, long timestampTicks) → WeaponContext?
│   - null if not equipped OR still on cooldown
│   - on success: advances cooldown, publishes WeaponAttackPerformed
│   - mechanics on the context come entirely from the current profile
│
└── EvaluateEvolution(IWeaponUser, in WeaponTelemetry, long ts)
        → WeaponEvolutionProfile
    - re-evaluates the loadout's profile from the snapshot
    - publishes WeaponEvolved ONLY on Id-level transitions
    - returns Resolver.DefaultProfile if the user isn't equipped
```

### 12.2 Class diagram

```
Static data
───────────
  enum WeaponTier : byte  { Mundane … Mythic }            ← stat band
  [Flags] WeaponMechanics { None / PiercesArmor / AoE /
                            ExtendsParry / GrantsIframes / DashChain }

  readonly struct WeaponDefinition
    { Id, Tier, BaseDamage, BaseRange, BaseCooldownTicks }

  readonly struct WeaponTelemetry
    { DamageDealt, DamageTaken, MagicDealt, Parries, DashCount }
    static FromState(TelemetryState) → WeaponTelemetry    ← Data adapter

  readonly struct WeaponModifier               ← STATS ONLY (no mechanics)
    { DamageFlat, DamagePercent, RangePercent, CooldownPercent }
    static Identity
    static ForTier(WeaponTier)                 ← stat band per tier
    static Combine(in a, in b)                 ← flats add, percents multiply

  sealed class WeaponEvolutionProfile          ← replaces the enum
    { Id, Modifier, Mechanics, Priority }
    Equals/GetHashCode by Id (Ordinal)         ← identity-by-Id

  readonly struct WeaponContext                ← resolved attack snapshot
    { UserId, WeaponId, Tier,
      ProfileId,            ← which profile produced this snapshot
      Modifier,             ← combined tier + profile stats (no mechanics)
      Mechanics,            ← from the profile (tier contributes none)
      EffectiveDamage, EffectiveRange, EffectiveCooldownTicks,
      TimestampTicks }

Per-user state
──────────────
  sealed class WeaponLoadout
    { User, Weapon, CurrentEvolutionProfile,
      LastAttackTicks, NextReadyTicks }
    IsReady(t) = t >= NextReadyTicks
    (mutators are `internal` — only WeaponRuntime advances state)

Pure function + catalogue
─────────────────────────
  sealed class WeaponResolver
    DefaultProfile : WeaponEvolutionProfile
    Profiles       : IReadOnlyList<WeaponEvolutionProfile>
    Resolve(in WeaponTelemetry) → WeaponEvolutionProfile

  Built-in catalogue (default first, then ordered by Priority desc):
    default    prio  0  mods Identity   mx None
    berserker  prio 50  mods +2 130% _ _   mx PiercesArmor
    bulwark    prio 40  mods  0  85% 90 110 mx ExtendsParry
    arcane     prio 30  mods  0 110% 130 _ mx AoE
    counter    prio 20  mods +1 115% _  90 mx ExtendsParry
    cyclone    prio 10  mods  0  95% _  80 mx GrantsIframes|DashChain

  Affinity table (per-profile weights against the 5 counters; rows
  sum to 15 so the uniform-telemetry case is a pure Priority tie-break):
                  DmgDlt DmgTkn MagDlt Parry DashCnt
    berserker        10     1      2     1     1
    bulwark           1    10      1     2     1
    arcane            2     1     10     1     1
    counter           1     2      1    10     1
    cyclone           1     1      2     1    10

Orchestrator
────────────
  sealed class WeaponRuntime
    owns Dictionary<userId, WeaponLoadout>
    Equip / Unequip / Attack / EvaluateEvolution
    publishes IEvents via injected IEventBus

Interfaces
──────────
  interface IWeapon      { WeaponDefinition Definition }
  interface IWeaponUser  { string UserId }

Events  (live in ChaosWorld.Gameplay.Weapon.Events,
         since Core.Events.Domain is locked)
──────
  WeaponEquipped       (userId, weaponId, tier, ts)
  WeaponUnequipped     (userId, weaponId, ts)
  WeaponEvolved        (userId, weaponId,
                        previousProfileId, currentProfileId, ts)
  WeaponAttackPerformed(userId, weaponId, profileId,
                        damage, range, cooldownTicks, mechanics, ts)
```

### 12.3 Resolver flow (weighted normalization)

```
Caller                       WeaponRuntime                Resolver
  │ Equip(user, w, t0)            │                          │
  │ ─────────────────────────────▶│ remove any old loadout   │
  │                               │ publish WeaponUnequipped │ (if any)
  │                               │ new WeaponLoadout {       │
  │                               │   profile = DefaultProfile│
  │                               │ }                         │
  │                               │ publish WeaponEquipped   │
  │ ◀──── WeaponLoadout           │                          │
  │                               │                          │
  │ EvaluateEvolution(user, tel, t)                          │
  │ ─────────────────────────────▶│ Resolve(tel) ───────────▶│ weighted norm
  │                               │                          │ → Profile
  │                               │ ◀──── newProfile         │
  │                               │ if newProfile.Id ==      │
  │                               │    current.Id: silent    │
  │                               │ else:                    │
  │                               │   loadout.SetProfile     │
  │                               │   publish WeaponEvolved  │
  │ ◀──── newProfile              │                          │
  │                               │                          │
  │ Attack(user, t)               │                          │
  │ ─────────────────────────────▶│ if !equipped → null      │
  │                               │ if !IsReady(t) → null    │
  │                               │ profile = loadout.       │
  │                               │           CurrentProfile │
  │                               │ tierMod = ForTier(def)   │
  │                               │ statMod = Combine(       │
  │                               │   tierMod, profile.Mod)  │
  │                               │ mechanics = profile.Mech │
  │                               │ effDmg = (base+flat)*d%  │
  │                               │ effRng = base*r% / 100   │
  │                               │ effCd  = base*cd% / 100  │
  │                               │ loadout.RecordAttack(t)  │
  │                               │ publish WeaponAttack-    │
  │                               │         Performed        │
  │ ◀──── WeaponContext           │                          │
  │ (Bootstrap then builds a Combat.AttackDefinition from this and       │
  │  invokes CombatRuntime.BeginAttack — outside this module's reach.)   │
```

`WeaponResolver.Resolve(in WeaponTelemetry)` decision rule, restated:

```
total = DamageDealt + DamageTaken + MagicDealt + Parries + DashCount
if total == 0:                                   return DefaultProfile

for each non-default profile p in catalogue:
    score(p) = DamageDealt * w(p, DmgDlt)
             + DamageTaken * w(p, DmgTkn)
             + MagicDealt  * w(p, MagDlt)
             + Parries     * w(p, Parry)
             + DashCount   * w(p, DashCnt)

winner = argmax_score, with ties broken by higher Priority,
         and further ties broken by catalogue iteration order
         (deterministic by construction).
```

Properties this preserves:

- **All metrics contribute.** Every counter multiplies into every
  profile's score; no profile is "deaf" to any metric.
- **Zero-total short-circuit.** If the player hasn't done anything,
  the catalogue's `default` profile is returned — `Modifier =
  Identity`, `Mechanics = None`, `Priority = 0`.
- **Deterministic.** Integer math only. The catalogue is fixed and
  shared per-resolver-instance, so `Resolve` of the same input is
  reference-stable across calls.
- **Priority is the only tie-break.** Equal scores resolve via
  `Priority` (higher wins). Equal scores *and* equal priorities fall
  back to catalogue order — but that combination is unreachable in
  the built-in catalogue because every non-default profile has a
  distinct `Priority`.

### 12.4 Rules followed (per the task contract)

| Rule                        | How                                                                                              |
| --------------------------- | ------------------------------------------------------------------------------------------------ |
| No XP                       | The resolver reads the current snapshot; no accumulation, no level, no thresholds.               |
| No crafting                 | `WeaponDefinition` is immutable authored data; the module exposes no mutation API on definitions. |
| No upgrade materials        | There are no items, no resources, no inventory in this module.                                   |
| Behavior-driven evolution   | Only the five `TelemetryState` counters feed `WeaponResolver`. Nothing else.                     |
| Tier modifies stats         | `WeaponModifier.ForTier` is stat-only — the struct itself has no `Mechanics` field anymore.      |
| Evolution modifies mechanics| `WeaponEvolutionProfile.Mechanics` is the **only** source of mechanic flags at attack time.       |
| All metrics contribute      | Resolver scores every profile against every counter (weighted dot product, not winner-take-all). |
| Zero-total → default        | Special-cased before the score loop; returns `Resolver.DefaultProfile`.                          |
| Deterministic               | Integer math throughout. No `System.Random`. Percent multipliers truncate-divide by 100.         |
| No save                     | No reference to `Infrastructure.Save`; no DTOs, no serialization, no versioning.                 |
| No UI                       | No reference to `Presentation`; no rendering concerns.                                            |
| No boss                     | No reference to `Gameplay.Boss`; no boss-specific code path.                                      |
| No Combat coupling          | No reference to `Gameplay.Combat`. The handoff to Combat is a `WeaponContext` return value.       |
| All actions emit events     | Equip / Unequip / Evolve / Attack all publish typed `IEvent` structs.                            |

### 12.5 Tests

`Tests/ChaosWorld.Gameplay.Weapon.Tests.asmdef` references the module
under test plus `Core`, `Data`, and the Unity test runners — same
allow-list policy the validator enforces for every `*.Tests` asmdef.

- `WeaponResolverTests` — zero-total returns `DefaultProfile` (the
  same instance, with `Modifier = Identity`, `Mechanics = None`,
  `Priority = 0`); each of the five dominant-counter cases maps to
  its expected profile Id (`berserker` / `bulwark` / `arcane` /
  `counter` / `cyclone`); secondary counters move the result on
  weighted dot product (e.g. `damageDealt=2, dashCount=3` → `cyclone`,
  not `berserker`); ties resolve by `Priority` (`berserker` over
  `bulwark`, `bulwark` over `arcane`); uniform telemetry `(1,1,1,1,1)`
  is a 5-way score tie → highest-priority `berserker` wins; any
  non-zero counter beats the zero-total short-circuit; same input →
  same profile **instance** within a resolver; fresh resolver
  instances agree on Id; the catalogue includes `DefaultProfile`.
- `WeaponModifierTests` — `Identity` is stat-neutral
  `(0, 100, 100, 100)`; constructor rejects negative percents; tier
  table is strictly monotonic in damage (rising) and cooldown
  (falling); `Combine(a, b)` adds flats and multiplies percents
  (`a*b/100`); `Identity` is a two-sided identity for `Combine`;
  integer truncation `105 * 105 / 100 = 110` is locked in.
  *(No `Mechanics` assertions, no `ForEvolution(...)` — both removed
  with the enum.)*
- `WeaponRuntimeEquipTests` — null bus / null args / empty user id
  throw; first `Equip` puts the loadout on `Resolver.DefaultProfile`
  (same instance) and publishes only `WeaponEquipped`; re-equipping
  publishes `WeaponUnequipped` (old) **then** `WeaponEquipped` (new),
  and the new loadout also starts on `DefaultProfile`; `Unequip` on
  an empty registry is a silent false; `Unequip` on an equipped user
  removes the loadout and publishes the event; `GetLoadout` returns
  `null` for an unequipped user.
- `WeaponRuntimeAttackTests` — `Attack` returns `null` when not
  equipped or still on cooldown (no event in either case); Mundane +
  `default` produces base values verbatim (`ProfileId == "default"`,
  `Mechanics == None`); Legendary + `default` applies
  `(+2 flat, ×150% dmg, ×120% rng, ×85% cd)` to a `(10/100/60)`
  weapon, yielding exactly `(18/120/51)` and **no** mechanics
  (default profile carries none); driving telemetry into `cyclone`
  carries `GrantsIframes | DashChain` to both the returned context
  and the published `WeaponAttackPerformed`, with `ProfileId ==
  "cyclone"`; driving telemetry into `berserker` on a Mundane weapon
  stacks the profile's own modifier (`+2/130/100/100`) directly on
  the base, yielding `(15/100/60)` with `Mechanics ==
  PiercesArmor`; cooldown becomes `LastAttackTicks +
  effectiveCooldown` and gates the next swing; zero base values stay
  zero through the math; identical inputs produce identical contexts.
- `WeaponRuntimeEvolutionTests` — evaluating on an unequipped user
  returns `Resolver.DefaultProfile` (same instance) and publishes
  nothing; the first transition publishes
  `WeaponEvolved(previousProfileId = "default",
  currentProfileId = …)` and writes the new profile onto the
  loadout (same reference); re-evaluating with telemetry that
  resolves to the same profile Id is a silent no-op; telemetry going
  back to all-zero re-publishes a transition into `default`; the
  `TelemetryState → WeaponTelemetry` adapter preserves field meaning
  end-to-end (`magicDealt = 77` → `"arcane"`).

The test asmdef ships a minimal `RecordingBus` (`TestSupport.cs`) for
the same reason every other gameplay test asmdef does:
`Infrastructure.Event` is a Bootstrap-only leaf and is therefore
unavailable to tests by policy.

---

## 13. Boss Runtime

`Gameplay/Boss/` — deterministic, telemetry-driven, event-driven boss
state machine. No AI learning, no ML, no save coupling, no UI.
Previous-run memory (the same five counters the Weapon module reads)
is **normalized** into a `BossAdaptation` profile and used to select
an *echo* boss out of a fixed in-resolver catalogue. The resolver
**never** derives health / damage / cooldown from telemetry — every
behavior's numeric fields are authored constants.

Architecturally the module is a sibling of Combat, Weapon, and World
and reaches none of them — Boss references only `ChaosWorld.Core` and
`ChaosWorld.Data`. Hand-offs cross the sibling boundary as **strings**:
`BossReward.WeaponProfileId` is a string that Bootstrap maps onto a
`WeaponEvolutionProfile` in `Gameplay.Weapon` (the type itself is
unreachable from here). Damage and HP live in Combat; Boss tracks
**phase state only** and is advanced explicitly by the caller.

### 13.1 Public API (façade)

```
BossRuntime
├── ctor(IEventBus bus, BossResolver resolver = null)
├── Active   : IReadOnlyDictionary<string, BossEncounter>
├── Resolver : BossResolver
│
├── GetEncounter(IBossTarget) → BossEncounter | null
│
├── StartEncounter(IBoss, IBossTarget, in BossMemory, long ts)
│       → BossEncounter
│   - replaces any existing encounter for the same target (hard reset,
│     no completion event)
│   - publishes BossEncounterStarted
│
├── AdvancePhase(IBossTarget, long ts) → bool
│   - false if no encounter / completed / already on the final phase
│   - publishes BossPhaseAdvanced on success only
│
├── Complete(IBossTarget, long ts) → BossReward?
│   - removes the encounter and returns a deterministic reward from
│     the BossMemory snapshot taken at StartEncounter
│   - publishes BossEncounterCompleted (module-local) AND BossDefeated
│     (Core-level cross-cutting), in that order
│
└── GenerateEchoBoss(string id, in BossMemory) → BossEcho
    - pure forwarder to BossResolver.GenerateEchoBoss
    - returns { Behavior, Adaptation, WeaponProfileId } — no scaling,
      no BossDefinition assembly (behavior is a static catalogue pick)
```

### 13.2 Class diagram

```
Static data
───────────
  sealed class BossPhase
    { Id, HealthThresholdPercent, DamageMultiplierPercent,
      CooldownMultiplierPercent, BehaviorId }
    Equals/GetHashCode by Id

  sealed class BossBehavior              ← static patterns + base stats
    { Id, IReadOnlyList<string> Patterns,
      BaseDamage, BaseRange, BaseCooldownTicks }
    Equals/GetHashCode by Id

  sealed class BossDefinition            ← immutable authored boss
    { Id, DisplayName, BaseMaxHealth,
      IReadOnlyList<BossPhase> Phases,           ← strictly descending
      IReadOnlyDictionary<string, BossBehavior> Behaviors }
    GetBehavior(id) → BossBehavior      ← throws on miss

  readonly struct BossMemory             ← 5 longs, prior-run snapshot
    { DamageDealt, DamageTaken, MagicDealt, Parries, DashCount }
    static FromState(TelemetryState) → BossMemory   ← Data adapter
    IsEmpty / Total
    Normalize() → BossAdaptation        ← Largest-Remainder Method

  readonly struct BossAdaptation         ← normalized behavior profile
    { Aggression, Defense, Magic, Counter, Mobility }   ← 5 ints
    static Neutral                      ← all zeros
    Total = sum (0 or exactly 100)
    IsNeutral / IsNormalized
    ctor enforces sum ∈ {0, 100} and non-negative fields

  readonly struct BossReward             ← Complete() return value
    { BossId, WeaponProfileId (string), Score, TimestampTicks }

  readonly struct BossEcho               ← GenerateEchoBoss() output
    { Behavior        : BossBehavior            ← from static catalogue
      Adaptation      : BossAdaptation          ← normalized memory
      WeaponProfileId : string }                ← weighted resolution

  readonly struct BossSnapshot           ← read-only encounter view
    { BossId, TargetId, CurrentPhaseIndex, TotalPhases,
      CurrentPhaseId, CurrentBehaviorId,
      EffectiveDamage, EffectiveCooldownTicks,
      StartedAtTicks, TimestampTicks, IsCompleted }

Per-target runtime state
────────────────────────
  sealed class BossEncounter
    { Boss, Target, Memory,
      CurrentPhaseIndex, CurrentBehavior,
      StartedAtTicks, LastUpdatedAtTicks, IsCompleted }
    CurrentPhase                ← derived from definition + index
    IsFinalPhase                ← derived
    EffectiveDamage             ← BaseDamage × phase.DmgMult% / 100
    EffectiveCooldownTicks      ← BaseCD     × phase.CdMult%  / 100
    Snapshot(ts) → BossSnapshot
    Advance(ts), MarkComplete(ts)        ← internal mutators

Pure functions
──────────────
  sealed class BossResolver
    GenerateEchoBoss(id, in BossMemory) → BossEcho
      ├── memory.Normalize() → BossAdaptation
      ├── SelectEchoBehavior(adaptation) → BossBehavior
      │      (one of five static catalogue entries; Neutral → echo.neutral)
      └── ResolveWeaponProfileId(memory) → string

    ResolveWeaponProfileId(in BossMemory) → string
      weighted dot-product over 5 counters × 5 profile affinities
      ties broken by catalogue order

    ResolveReward(bossId, in BossMemory, ts) → BossReward
      score = clamp(1000 + 10·bonus − penalty, 0, int.MaxValue)
      profileId = ResolveWeaponProfileId(memory)   ← weighted, not argmax

  Profile-Id constants (string contract across the sibling boundary):
    "default" "berserker" "bulwark" "arcane" "counter" "cyclone"

  Echo behavior catalogue (private static, fixed constants — telemetry
  does NOT scale these; selection only):
    echo.aggression  dmg=60 range=120 cd=50    ← Aggression axis dominant
    echo.defense     dmg=40 range= 80 cd=80    ← Defense
    echo.magic       dmg=50 range=200 cd=70    ← Magic
    echo.counter     dmg=45 range= 90 cd=60    ← Counter
    echo.mobility    dmg=35 range=100 cd=40    ← Mobility
    echo.neutral     dmg=50 range=100 cd=60    ← BossAdaptation.Neutral

Orchestrator
────────────
  sealed class BossRuntime
    owns Dictionary<targetId, BossEncounter>
    StartEncounter / AdvancePhase / Complete / GenerateEchoBoss
    publishes IEvents via injected IEventBus

Interfaces
──────────
  interface IBoss       { BossDefinition Definition }
  interface IBossTarget { string TargetId }

Events  (Gameplay.Boss.Events for module-local;
         Core.Events.Domain.BossDefeated for cross-cutting)
──────
  BossEncounterStarted   (bossId, targetId, totalPhases,
                          openingPhaseId, openingBehaviorId, ts)
  BossPhaseAdvanced      (bossId, targetId,
                          previousPhaseIndex/Id,
                          currentPhaseIndex/Id, currentBehaviorId, ts)
  BossEncounterCompleted (bossId, targetId, weaponProfileId,
                          score, durationTicks, ts)
  Core.Events.Domain.BossDefeated  (bossId, duration,
                                    damageTaken, deathCount)
```

### 13.3 Boss generation flow

```
Caller                       BossRuntime                  BossResolver
  │ StartEncounter(boss, target,                        │
  │                in memory, t0)  │                    │
  │ ──────────────────────────────▶│ replace any prior  │
  │                                │ active encounter   │
  │                                │ build BossEncounter│
  │                                │   phase[0] active  │
  │                                │ publish Started    │
  │ ◀──── BossEncounter            │                    │
  │                                │                    │
  │ (Bootstrap watches Combat damage events on the boss     │
  │  and, when boss HP crosses phase[i+1].HealthThresholdPct,│
  │  invokes AdvancePhase. Boss never reads HP itself.)     │
  │                                │                    │
  │ AdvancePhase(target, t)        │                    │
  │ ──────────────────────────────▶│ if no encounter,   │
  │                                │   completed, or    │
  │                                │   already final →  │
  │                                │   return false     │
  │                                │ phaseIndex++       │
  │                                │ rebind behavior    │
  │                                │ publish Advanced   │
  │ ◀──── true / false             │                    │
  │                                │                    │
  │ Complete(target, t)            │                    │
  │ ──────────────────────────────▶│ MarkComplete       │
  │                                │ ResolveReward ────▶│ score(memory)
  │                                │                    │ weighted profileId
  │                                │ ◀──── BossReward   │
  │                                │ publish Completed  │
  │                                │ publish Defeated   │
  │ ◀──── BossReward               │ remove encounter   │
  │                                │                    │
  │ GenerateEchoBoss(id, memory)   │                    │
  │ ──────────────────────────────▶│ delegate ─────────▶│ memory.Normalize()
  │                                │                    │ pick static behavior
  │                                │                    │ weighted profileId
  │                                │                    │ → BossEcho
  │ ◀──── BossEcho                 │                    │
```

`BossMemory.Normalize()` — Largest-Remainder Method (LRM), integer
only, deterministic across instances and platforms:

```
if Total == 0          → return BossAdaptation.Neutral

floor[i]  = counter[i] * 100 / Total        for each of the 5 axes
remain[i] = counter[i] * 100 − floor[i] * Total
handed    = Σ floor[i]                      ← 96..100
residual  = 100 − handed

while residual > 0:
    award 1 point to argmax(remain)         ← ties: field order
                                              (Aggression > Defense
                                               > Magic > Counter
                                               > Mobility)
    disqualify the winner from future picks
    residual -= 1

→ BossAdaptation(shares[0..4]) with Σ == 100 exactly
```

`BossResolver.GenerateEchoBoss(id, memory)` — selection only, no
scaling:

```
adaptation = memory.Normalize()             ← Neutral on empty memory

behavior =
  if adaptation.IsNeutral       → echo.neutral       (catalogue constant)
  else argmax of the 5 axes     → echo.aggression / echo.defense /
                                  echo.magic / echo.counter /
                                  echo.mobility
                                  (ties broken by field order)

profileId = ResolveWeaponProfileId(memory)  ← weighted, see below

return BossEcho(behavior, adaptation, profileId)
```

Critical invariant: the chosen `BossBehavior`'s `BaseDamage`,
`BaseRange`, and `BaseCooldownTicks` are constants in the catalogue.
The magnitude of the player's memory does **not** alter them — it can
only change *which* behavior is returned.

`BossResolver.ResolveWeaponProfileId(memory)` — weighted resolution
(replaces the previous single-counter argmax):

```
if memory.IsEmpty             → "default"

affinity table (rows = profiles, columns = the 5 counters):
                  DD   DT   MD   PA   DC
  berserker       10    1    2    1    1
  bulwark          1   10    1    2    1
  arcane           2    1   10    1    1
  counter          1    2    1   10    1
  cyclone          1    1    2    1   10

score[p] = Σ memory.counter[i] × affinity[p][i]

profileId = argmax_p score[p]               ← ties: catalogue order
                                              (berserker > bulwark >
                                               arcane > counter >
                                               cyclone)
```

Every counter contributes to every profile's score — that's what
"weighted" buys vs. the old single-counter argmax. A counter that's
*not* the largest can still influence the outcome via its weight
against profiles that prize it.

`BossResolver.ResolveReward(bossId, memory, ts)` — score formula is
unchanged; only the embedded `WeaponProfileId` now flows through the
weighted resolver:

```
bonus   = DamageDealt + 2·Parries + DashCount
penalty = DamageTaken · 5
score   = clamp(1000 + 10·bonus - penalty, 0, int.MaxValue)
profileId = ResolveWeaponProfileId(memory)        ← weighted
```

### 13.4 Rules followed (per the task contract)

| Rule                  | How                                                                                                  |
| --------------------- | ---------------------------------------------------------------------------------------------------- |
| No AI learning        | Resolver is a pure deterministic function; no model, no state, no adaptation.                        |
| No ML                 | Integer math only. No `System.Random`. No neural net / training surface anywhere in the module.      |
| No save               | No reference to `Infrastructure.Save`; `BossMemory` is an input, never persisted by Boss.            |
| No UI                 | No reference to `Presentation`.                                                                      |
| Static patterns       | `BossBehavior.Patterns` is a fixed `IReadOnlyList<string>` set at construction; no runtime mutation. |
| **Static stats**      | Echo behaviors carry authored constants for damage / range / cooldown. The resolver picks but does not scale them. |
| **No telemetry scaling** | `GenerateEchoBoss` derives **neither** `BaseMaxHealth` nor any `Base*` field from memory — those numbers are catalogue constants. |
| Echo uses memory      | `GenerateEchoBoss(id, memory)` reads memory only to *select* an echo behavior + adaptation + weapon profile Id. |
| Telemetry-driven      | `BossMemory.FromState(TelemetryState)` is the only memory ingress, reading the same 5 counters.      |
| **Weighted profile**  | `ResolveWeaponProfileId` uses a 5×5 affinity dot-product, not an argmax over a single counter — every metric contributes. |
| Event-driven          | Start / Advance / Complete publish typed `IEvent` structs; Complete also re-publishes Core BossDefeated. |
| Deterministic         | Integer math throughout; phase order validated; resolver outputs are pure functions of inputs; LRM tie-breaks are field-order, never random. |
| No sibling references | Boss references only `Core` + `Data`; weapon profile crosses as a string.                            |

### 13.5 Tests

`Tests/ChaosWorld.Gameplay.Boss.Tests.asmdef` references the module
under test plus `Core`, `Data`, and the Unity test runners — same
allow-list policy the validator enforces for every `*.Tests` asmdef.
The asmdef intentionally does **not** reference Combat / Weapon /
World; if a future test needs cross-module behavior it belongs in
Bootstrap's integration suite, not here.

- `BossDefinitionTests` — `BossPhase` rejects empty Ids and
  out-of-range / negative parameters; `BossBehavior` requires at least
  one pattern, defensively copies the pattern list, and rejects
  negative base stats; `BossDefinition` stores phases in strictly
  descending threshold order (and *rejects* ascending input);
  `BossDefinition` rejects orphan `BehaviorId` references and duplicate
  behavior Ids; `GetBehavior` throws on unknown Ids;
  `BossMemory.Empty.IsEmpty`; `BossMemory.FromState(TelemetryState)`
  preserves every field and reports the total; the struct rejects
  negative inputs. **`BossAdaptation`**: `Neutral` is all-zeros and
  reports `IsNeutral`; a (40, 30, 20, 10, 0) instance has `Total=100`
  and `IsNormalized`; negative fields throw; any sum other than 0 or
  100 throws; field-wise equality and hashing. **`Normalize()`**:
  empty memory → `Neutral`; a single counter → 100% to its 1:1 axis;
  even split `(1,1,1,1,1)` → `(20,20,20,20,20)`; two-counter case
  `(3,1)` → `(75,25,0,0,0)`; truncation cases always sum to exactly
  `100`; the LRM redistribution gives `(34,33,33,0,0)` for
  `(1,1,1,0,0)` and `(43,15,14,14,14)` for `(3,1,1,1,1)`; same memory
  through fresh instances yields identical adaptations (determinism).
- `BossResolverTests` — empty memory → `"default"` profile; each of
  the five dominant-counter cases maps to its expected profile Id under
  *weighted* resolution; multi-counter inputs demonstrate every counter
  contributes to the score; ties resolve by catalogue order
  (berserker > bulwark > … > cyclone); reward score follows the
  `1000 + 10·bonus - penalty` formula exactly; score clamps to zero
  for runaway penalties; reward's `WeaponProfileId` goes through the
  weighted resolver, not argmax. **`GenerateEchoBoss`**: empty memory →
  `echo.neutral` behavior + `BossAdaptation.Neutral` + `"default"`
  profile; each of the five dominant-axis memories picks the matching
  echo behavior + paired weapon profile; the returned behavior's
  damage / range / cooldown are **identical** for `DamageDealt=10` vs
  `DamageDealt=10_000_000` (the no-scaling guarantee); the aggression
  catalogue entry has the documented constants 60 / 120 / 50; neutral
  catalogue has 50 / 100 / 60; adaptation ties pick the earlier-axis
  behavior; fresh resolver instances agree on identical input
  (determinism); the resolver rejects null / empty Ids.
- `BossRuntimeTests` — null bus throws; `GetEncounter` returns `null`
  before `StartEncounter`; `StartEncounter` registers the encounter,
  publishes `BossEncounterStarted`, replaces any existing encounter for
  the same target without faking a `BossEncounterCompleted`;
  `AdvancePhase` returns `false` (silently, no event) for unknown
  targets / completed / already-final phases, and otherwise publishes
  `BossPhaseAdvanced` with previous + current phase indices and the
  new behavior Id; effective damage / cooldown scale per phase
  (P2 with `dmg%=120, cd%=90` on `BaseDamage=20, BaseCD=50` yields
  exactly `24` / `45`); `BossSnapshot` mirrors live encounter state;
  `Complete` returns the reward, publishes both `BossEncounterCompleted`
  and `Core.Events.Domain.BossDefeated`, and a second `Complete` call
  is a silent no-op; `GenerateEchoBoss` on the runtime returns the
  same `BossEcho` value as the resolver's direct call; a full
  Start → Advance → Advance → Complete lifecycle emits the expected
  events in order.

A minimal `RecordingBus` (`TestSupport.cs`) is included for the same
reason the Weapon / Combat test asmdefs ship one: `Infrastructure.Event`
is a Bootstrap-only leaf and is unavailable to tests by policy. The
same file also ships a `Defs.ThreePhaseBoss(...)` factory so runtime
tests share a deterministic 3-phase boss without re-declaring it.

---

## 14. Ecology Runtime

`Gameplay/Ecology/` — deterministic, "world remembers" pressure system.
The four counters the spec calls out (`kill_count`, `resource_mined`,
`npc_killed`, `blocks_placed`) feed an authored ruleset that returns
an <em>EcologyModifier</em>: percentage knobs other systems read when
spawning monsters, generating ore, populating NPCs, or placing
authored structures. There is **no AI, no learning, no recovery**;
counters are monotonic and the resolver is integer math.

Architecturally a sibling of `Combat / Weapon / World / Boss` —
references only `Core` + `Data`. Cross-module producers cross the
boundary via the `IEcologySource` interface (string `CategoryId` only),
so Combat / World types never enter Ecology's compilation unit.

### 14.1 Public API (façade)

```
EcologyRuntime
├── ctor(EcologyProfile profile = null,         ← null → EcologyProfile.Default()
│        EcologyResolver resolver = null,
│        IEventBus       bus      = null)       ← null → silent (no events)
│
├── Profile   : EcologyProfile
├── Resolver  : EcologyResolver
├── Telemetry : EcologyTelemetry                ← O(1), live aggregate
│
├── Record(EcologyKind, string categoryId, long amount, long ts)
│   - amount ≥ 0 (negative throws; zero is silent no-op)
│   - publishes EcologyRecorded (if bus is wired)
│
├── Record(EcologyKind, IEcologySource src, long amount, long ts)
│   - convenience overload; reads src.CategoryId
│
├── Evaluate(EcologyKind, string categoryId)      → EcologyModifier
│   - per-id resolution ("same monster / same ore")
│
├── EvaluateGlobal(EcologyKind)                   → EcologyModifier
│   - aggregate resolution ("many npc / many blocks")
│
└── Snapshot(long ts)                             → EcologySnapshot
    - deep-copies the per-id maps; runtime is free to mutate after
```

### 14.2 Class diagram

```
Authored / immutable data
─────────────────────────
  enum EcologyKind
    MonsterKilled, ResourceMined, NpcKilled, BlocksPlaced

  readonly struct EcologyTelemetry              ← aggregate snapshot, 4 longs
    { KillCount, ResourceMined, NpcKilled, BlocksPlaced }
    Empty, IsEmpty, Total, Get(kind), Add(kind, amount)
    static FromState(WorldEcologyState)         ← Data adapter (int → long)

  readonly struct EcologyModifier               ← five integer percentages
    { SpawnRatePercent, StrengthPercent, DensityPercent,
      NpcAppearancePercent, StructureChancePercent }
    Neutral  = (100,100,100,100,100)            ← baseline (no modulation)
    Identity = (0,0,0,0,0)                      ← additive zero (for deltas)
    Combine(in EcologyModifier)                 ← field-wise int add
    ClampedToDefaultBounds()
      Spawn ∈ [10,200]  Strength ∈ [50,300]
      Density ∈ [10,200]  Npc ∈ [0,200]  Structure ∈ [0,300]

  readonly struct EcologyRule                   ← one declarative tier
    { Kind, Threshold (long), Effect (EcologyModifier delta) }

  sealed class EcologyProfile                   ← rule catalogue
    { Id, IReadOnlyList<EcologyRule> Rules,
      IReadOnlyDictionary<EcologyKind, IReadOnlyList<EcologyRule>> RulesByKind }
    Default()  ← canonical four-effect ruleset
    rules are stored ascending by Threshold within each kind

Read-only views
───────────────
  readonly struct EcologySnapshot
    { Aggregate : EcologyTelemetry,
      MonsterKills, ResourceMined, NpcKills, BlocksPlaced
        : IReadOnlyDictionary<string, long>,    ← deep-copied at Snapshot()
      TimestampTicks }
    ByKind(kind), Get(kind, id)                 ← convenience reads

Pure functions
──────────────
  sealed class EcologyResolver
    Resolve(profile, kind, count) → EcologyModifier
      • walk profile.RulesByKind[kind] ascending,
        stop once count < threshold (sorted invariant),
        fold each fired rule's Effect into the running modifier,
        finally clamp to default bounds.

Interfaces
──────────
  interface IEcologySource { string CategoryId }   ← producer contract
                                                     (no sibling-type leak)

Orchestrator
────────────
  sealed class EcologyRuntime
    owns per-kind Dictionary<string, long> + hot aggregate longs
    Record / Evaluate / EvaluateGlobal / Snapshot
    publishes EcologyRecorded via injected IEventBus (optional)

Events  (Gameplay.Ecology.Events; concrete IEvent in Core.Events)
──────
  EcologyRecorded
    (Kind, CategoryId, Amount, RunningTotal, TimestampTicks)
```

### 14.3 Ecology flow

```
Producer                EcologyRuntime               EcologyResolver
  │ Record(kind,
  │        category,
  │        amount,                 │                        │
  │        ts)                     │                        │
  ├────────────────────────────────▶                        │
  │                                │ validate args          │
  │                                │   - non-empty id       │
  │                                │   - amount ≥ 0         │
  │                                │   - amount == 0 → noop │
  │                                │ mapFor(kind)[id] += a  │
  │                                │ aggregate[kind]  += a  │
  │                                │ publish EcologyRecorded│
  │                                │   (if bus wired)       │
  │ ◀───────────                   │                        │
  │                                │                        │
  │ Evaluate(kind, id)             │                        │
  ├────────────────────────────────▶ count = perId[id]      │
  │                                ├───────────────────────▶│ walk
  │                                │                        │ RulesByKind[kind]
  │                                │                        │ ascending,
  │                                │                        │ stop at first
  │                                │                        │ unmet threshold
  │                                │                        │ fold all met rule
  │                                │                        │ Effects into a
  │                                │                        │ running modifier,
  │                                │                        │ clamp to bounds
  │ ◀─── EcologyModifier ──────────┤◀───────────────────────┤
  │                                │                        │
  │ EvaluateGlobal(kind)           │                        │
  ├────────────────────────────────▶ count = aggregate[kind]│
  │                                ├───────────────────────▶│ (same resolver path)
  │ ◀─── EcologyModifier ──────────┤◀───────────────────────┤
  │                                │                        │
  │ Snapshot(ts)                   │                        │
  ├────────────────────────────────▶ deep-copy 4 dictionaries│
  │ ◀── EcologySnapshot ───────────┤                        │
```

**Per-id vs aggregate.** The spec's four effects split:

| Spec effect                                            | API call                                          |
| ------------------------------------------------------ | ------------------------------------------------- |
| kill many *same* monster → fewer spawns / stronger     | `Evaluate(MonsterKilled, monsterId)`              |
| mine many *same* ore → lower density                   | `Evaluate(ResourceMined, oreId)`                  |
| kill many npc → lower npc appearance                   | `EvaluateGlobal(NpcKilled)`                       |
| place many blocks → more structures                    | `EvaluateGlobal(BlocksPlaced)`                    |

Per-id queries read the dictionary entry for `categoryId`. Aggregate
queries read the runtime's hot per-kind total. Both feed the same
resolver — only the *count* differs.

**Default profile** (illustrative integer thresholds, additive across
tiers, clamped at the end):

```
MonsterKilled (per-id):    10 → -10 spawn  +5 str
                           50 → -20 spawn +10 str
                          200 → -30 spawn +20 str
ResourceMined (per-id):    50 → -10 density
                          200 → -20 density
                          500 → -30 density
NpcKilled     (aggregate):  5 → -20 npc
                           20 → -40 npc
                           50 → -60 npc       (clamped to 0 floor)
BlocksPlaced  (aggregate):100 → +10 structure
                          500 → +25 structure
                         2000 → +50 structure
```

### 14.4 Rules followed (per the task contract)

| Rule                | How                                                                                                                |
| ------------------- | ------------------------------------------------------------------------------------------------------------------ |
| Deterministic       | Integer math only. No `System.Random`. Resolver result is a pure function of `(profile, kind, count)`.             |
| **No recovery**     | `Record(... amount < 0 ...)` throws. `EcologyTelemetry.Add(...)` rejects negative deltas. Counters are monotonic.  |
| No AI               | Resolver is a static, authored ruleset; no learning, no online tuning, no model.                                   |
| No save             | No reference to `Infrastructure.Save`. `WorldEcologyState` is read *only* through the `FromState(...)` adapter and the runtime never writes anything. |
| No UI               | No reference to `Presentation`.                                                                                    |
| **No player stats** | No reference to `PlayerState` / `WeaponState` / boss types. Inputs are world events keyed by category id only.     |
| World remembers     | Per-id pressure accumulates across the runtime's lifetime; `Snapshot()` is a defensive copy, never a clear.        |
| No sibling refs     | Ecology references only `Core` + `Data`. Combat / Weapon / World / Boss types are unreachable; producers cross via `IEcologySource.CategoryId` (string). |
| Event-driven (opt.) | `EcologyRecorded` published on every successful Record when an `IEventBus` is wired in; otherwise the runtime is silent. |

### 14.5 Tests

`Tests/ChaosWorld.Gameplay.Ecology.Tests.asmdef` references the module
under test plus `Core`, `Data`, and the Unity test runners — same
allow-list policy the validator enforces for every `*.Tests` asmdef.
The asmdef intentionally does **not** reference any sibling Gameplay
module.

- `EcologyTelemetryTests` — `Empty` is all-zero; ctor rejects negative
  fields; `Get(kind)` routes to the correct field for each of the four
  kinds and `Total` sums all of them; `Add(kind, amount)` grows the
  right field and is *immutable* (original telemetry unchanged); zero
  amount is a no-op; negative amount throws (the "no recovery" rule);
  `FromState(WorldEcologyState)` preserves all four fields and widens
  `int` → `long`; null state throws; field-wise equality and hashing.
- `EcologyModifierTests` — `Neutral` is all-100; `Identity` is all-zero
  and `Combine(Identity)` is a no-op; combine is field-wise integer
  addition, associative and commutative; `ClampedToDefaultBounds`
  applies the documented floors/ceilings (`Spawn∈[10,200]`,
  `Strength∈[50,300]`, `Density∈[10,200]`, `Npc∈[0,200]`,
  `Structure∈[0,300]`) and leaves in-range values alone.
- `EcologyRuleTests` — ctor stores all three fields; negative
  threshold throws; field-wise equality and hashing.
- `EcologyProfileTests` — ctor requires non-empty Id and non-null
  rules list; rules are defensively copied (mutating the caller's
  list doesn't change the profile); `RulesByKind[k]` is sorted
  ascending by threshold even when the input list is shuffled; every
  kind has an entry (empty list, not null) even when no rules apply;
  the canonical `EcologyProfile.Default()` authors rules for all four
  kinds.
- `EcologyResolverTests` — null profile / negative count throw;
  count below the first authored threshold returns `Neutral`; crossing
  one tier applies that tier's delta; crossing multiple tiers stacks
  additively; runaway counts cap at the last authored tier (no
  beyond-authoring extrapolation); ore / NPC / block rules each
  influence only their relevant modifier fields; the spawn-rate floor
  (`10`) holds even when a profile authors -200 deltas; cross-kind
  isolation (asking about a kind with no rules returns Neutral); same
  inputs are deterministic across resolver instances.
- `EcologyRuntimeTests` — default ctor wires the canonical profile and
  resolver and starts with `EcologyTelemetry.Empty`; `Record` rejects
  null/empty category id and negative amount (no recovery); zero
  amount is a silent no-op and emits nothing; records accumulate
  per-id *and* per-kind aggregate; `Record(IEcologySource, ...)`
  routes via `CategoryId`; without a bus the runtime stays silent;
  with a bus, `EcologyRecorded` carries the kind, category, amount,
  running per-id total, and timestamp; per-id `Evaluate` matches the
  spec's "same-monster / same-ore" effects (60 wolf kills → 70%
  spawn, 115% strength); aggregate `EvaluateGlobal` matches the
  "many-npc / many-blocks" effects (6 NPC kills sum → 80% appearance);
  `Snapshot` is a defensive deep copy (post-snapshot records don't
  leak into the captured map), `TimestampTicks` is preserved, and
  `Aggregate` matches live `Telemetry`; a long sequence of records
  shows strictly monotonic growth ("world remembers"); replaying the
  same sequence produces identical telemetry and modifier outputs
  (determinism).

A minimal `RecordingBus` (`TestSupport.cs`) is included for the same
reason the Boss / Weapon / Combat test asmdefs ship one:
`Infrastructure.Event` is a Bootstrap-only leaf and is unavailable to
tests by policy. The same file ships a `TestSource` adapter for the
`IEcologySource` overload tests.

---

## 15. NPC Runtime

`Gameplay/NPC/` is the seventh and final gameplay sibling. It owns
authored NPC archetypes, per-NPC mutable inventory + offer counters,
and the *(visitor, NPC) → affinity* memory that drives trade prices,
offer counts, and spawn chances. NPCs do not own combat, AI, HP,
quests, dialogue, or save — those concerns live elsewhere, and the
NPC asmdef references **only `ChaosWorld.Core` + `ChaosWorld.Gameplay`**
(stricter than Boss / Ecology, which also pulled in `ChaosWorld.Data`).

### Public API

| Type / Member                                                  | Kind         | Purpose                                                                                                  |
|----------------------------------------------------------------|--------------|----------------------------------------------------------------------------------------------------------|
| `NpcAffinity` (struct)                                         | data         | `[-100, 100]` value with `Neutral`, `Clamped(int)`, and the three spec deltas.                            |
| `NpcAffinity.AddTradeGain` / `AddAttackPenalty` / `AddKillPenalty` | method   | `+1` / `−10` / `−50`, all clamped to the legal range.                                                     |
| `NpcAffinity.PriceMultiplierPercent`                           | property     | Spec formula `200 − affinity`, returned as an integer percentage.                                         |
| `OfferKind` (enum)                                             | enum         | `Sell` (NPC sells, visitor buys) / `Buy` (NPC buys from visitor).                                         |
| `NpcOffer` (struct)                                            | data         | Immutable offer entry: id, kind, item id, base price, max count.                                          |
| `NpcInventory` (class)                                         | data         | Per-NPC mutable stock keyed by item id; non-negative counts; zero entries pruned.                         |
| `NpcDefinition` (class)                                        | data         | Authored NPC archetype: id, name, offers, initial stock. Immutable.                                        |
| `INpc`                                                         | interface    | Read-only view of a spawned NPC. `NpcId`, `Definition`, `IsActive`, `SpawnedAtTicks`, `RemainingOf(...)`.|
| `INpcVisitor`                                                  | interface    | Minimal identity (`VisitorId`) — no wallet, no inventory, no stats.                                      |
| `NpcInstance` (class)                                          | runtime      | Implements `INpc`; runtime owns the per-spawn mutators.                                                   |
| `NpcSpawnRule` (struct)                                        | data         | `BaseSpawnChancePercent` + ecology penalty band (`KillsBeforePenalty`, `PenaltyPerKillPercent`).         |
| `NpcProfile` (class)                                           | catalogue    | Definitions + spawn rules, indexed; ships a `Default()` factory.                                          |
| `NpcResolver` (class)                                          | pure logic   | `PriceForVisitorBuys`, `PriceForVisitorSells`, `OfferCountFor`, `SpawnChancePercent`. No state, no I/O.   |
| `NpcTrade` (struct)                                            | data         | Success / failure outcome of a single trade attempt — also the payload of `NpcTraded`.                    |
| `TradeFailure` (enum)                                          | enum         | Categorical reason for trade failure (no exceptions for the normal failure paths).                       |
| `NpcSnapshot` (struct)                                         | data         | Defensive deep-copied view: known + active NPCs, per-NPC stock + offer counters, per-visitor affinities. |
| `NpcRuntime` (class)                                           | façade       | `Spawn` / `Despawn` / `Trade` / `RecordInteraction` / `EvaluateAffinity` / `Snapshot`.                    |
| `Events.NpcSpawned`                                            | event        | Fired on every Spawn (fresh + respawn).                                                                   |
| `Events.NpcDespawned`                                          | event        | Fired on every Despawn — including the implicit one inside the kill path.                                |
| `Events.NpcTraded`                                             | event        | Fired on every successful `Trade`; carries the full `NpcTrade` record.                                   |
| `Events.NpcAffinityChanged`                                    | event        | Fired when an interaction or trade produces an observable affinity delta. Suppressed if clamp = no-op.   |
| `Events.NpcKilled`                                             | event        | Fired by `RecordInteraction(Kill)`. **Bootstrap subscribes and forwards to Ecology** (no direct edge).   |

### Class diagram

```
                            +---------------+
                            |  INpcVisitor  |
                            |   VisitorId   |
                            +-------+-------+
                                    | (passed in by Bootstrap)
                                    v
+-------------+      uses     +-----+-----+  Spawn/Despawn   +--------------+
| NpcResolver |<--------------+  NpcRuntime  +--------------->|  NpcInstance |
+-------------+               +------+-------+                +------+-------+
        ^                            |                                |
        |                            | publishes                       | implements
        | called by Runtime          v                                 v
        |                  +-------------------+              +---------------+
        |                  |   IEventBus       |              |     INpc      |
        |                  | (optional, Core)  |              +---------------+
        |                  +-------------------+
        |
        | inputs:                                              owns
        +-- NpcAffinity ----------------+                       |
        +-- NpcSpawnRule                |                       v
        +-- NpcOffer                    |              +-----------------+
                                        |              |  NpcInventory   |
+-----------------+    catalogues       |              +-----------------+
|   NpcProfile    +---------------------+
+--------+--------+                                    +-----------------+
         |                                             | NpcDefinition   |
         +------------------------------------------>  | + Offers        |
                                                       | + InitialStock  |
                                                       +-----------------+

Events published (optional, only when bus wired):
  NpcSpawned, NpcDespawned, NpcTraded,
  NpcAffinityChanged, NpcKilled
```

### Trade flow

1. **Bootstrap calls** `NpcRuntime.Trade(npcId, visitor, offerId, qty, ts)`.
2. **Runtime validates** (returns `NpcTrade.Failure(...)` on first hit; no state mutation, no events):
   - `npcId` known? (else `NpcNotFound`)
   - instance active? (else `NpcDespawned`)
   - offer exists? (else `OfferNotFound`)
   - `qty > 0`? (else `InvalidQuantity`)
   - remaining offer counter ≥ qty? (else `InsufficientOffer`)
   - for `Sell` offers, NPC has the item in stock? (else `InsufficientStock`)
3. **Price computation** (pure, no events yet) — `NpcResolver`:
   - `OfferKind.Sell` → `price = basePrice × (200 − affinity) / 100` (spec formula).
   - `OfferKind.Buy`  → `price = basePrice × 100 / (200 − affinity)` (natural inverse).
4. **Mutate** the instance: consume the offer counter; for `Sell` remove from inventory, for `Buy` add to inventory.
5. **Affinity** `+= 1` on the (visitor, NPC) pair (clamped at the ceiling).
6. **Publish** `NpcTraded(trade)`, then `NpcAffinityChanged(...)` if the clamp produced an observable delta.
7. **Bootstrap** (subscribing to `NpcTraded`) handles the visitor-side
   settlement: deduct/grant currency, add/remove the traded item from
   the player's inventory. The NPC module never touches player state.

### Kill flow

`RecordInteraction(npcId, visitor, Kill, ts)` is the atomic "this NPC
just died" path:

1. Affinity `−= 50` (clamped); publish `NpcAffinityChanged` if observable.
2. Publish `NpcKilled`.
3. If the instance is still active, `inst.Despawn()` and publish
   `NpcDespawned`.

Order is fixed: `NpcAffinityChanged → NpcKilled → NpcDespawned`.
Bootstrap subscribes to `NpcKilled` and forwards to
`EcologyRuntime.Record(EcologyKind.NpcKilled, ...)` — this is how the
spec's *"NPC killed → lower appearance"* world rule is honoured
without the NPC module knowing about Ecology types.

### Spawn lifecycle

`Spawn(definition, ts)` is idempotent and handles refresh:

- **First call for an id** — creates a fresh `NpcInstance`, seeds the
  inventory from `definition.InitialStock`, and sets every offer's
  remaining counter to its authored `MaxCount`.
- **Subsequent call while active** — no-op, no events.
- **Subsequent call while despawned** — reactivates: `Inventory` is
  reseeded (fresh stock), all offer counters are refreshed back to
  `MaxCount`. **Affinity is preserved** across the cycle (the world
  remembers).
- **Subsequent call with a different `NpcDefinition` instance for the
  same id** — throws `InvalidOperationException`.

This is the spec's *"offer refresh"* trade rule: refresh is implicit
on each respawn, not a separate API call.

### Rules followed

- **No quest, no dialogue, no save, no UI, no AI, no combat ownership.**
  Search the module for `quest`, `dialogue`, `Save`, `UI`,
  `Random`, `Update(`, `MonoBehaviour`, `IDamageable`, etc. — none
  appear in the production code or tests.
- **Deterministic integer math throughout.** No `System.Random`, no
  `float`, no time-based logic. Repeated calls with the same inputs
  produce identical outputs (covered by the determinism test).
- **No direct ecology dependency.** Ecology pressure is an `long`
  parameter on `NpcResolver.SpawnChancePercent`; Bootstrap reads it
  off `EcologyRuntime` and passes it in. `NpcKilled` events are
  bus-routed the other way.
- **Affinity asymmetry.** `+1` (trade) < `−10` (attack) < `−50`
  (kill) — directly encoded as constants in `NpcAffinity` and
  asserted by `NpcAffinityTests.Asymmetry_TradeGainLessThanAttackPenalty`.
- **Spec price formula.** `priceMultiplier = (200 − affinity) / 100`
  is encoded in `NpcAffinity.PriceMultiplierPercent` and exercised
  with all three spec examples (`-100 → ×3.0`, `0 → ×2.0`, `100 → ×1.0`).
- **No player stats.** `INpcVisitor` exposes only `VisitorId`. The
  module cannot read currency, HP, or inventory off the visitor.

### Tests

`Gameplay/NPC/Tests/ChaosWorld.Gameplay.NPC.Tests.asmdef`. Test files:

- `NpcAffinityTests` — construction, clamping, the three spec deltas,
  asymmetry rule, price multiplier examples + linearity, equality.
- `NpcInventoryTests` — defensive copy, prune-on-zero, add /
  accumulate, remove / underflow, snapshot independence.
- `NpcOfferTests` — argument validation, equality.
- `NpcResolverTests` — spec price examples (both buy + sell directions),
  monotonicity, offer-count linearity + clamping, spawn-chance
  affinity factor + ecology penalty band + clamps, determinism.
- `NpcDefinitionTests` — duplicate offer rejection, defensive offer copy,
  `TryGetOffer`, initial-stock pruning + defensive copy, fresh-inventory
  independence.
- `NpcSpawnRuleTests` + `NpcProfileTests` — argument validation, duplicate
  rejection, `TryGetDefinition` / `TryGetSpawnRule`, `Default()`.
- `NpcRuntimeTests` — Spawn / Despawn idempotency, conflicting-definition
  guard, respawn refresh + affinity preservation, Trade (sell + buy
  paths, all failure categories, mutation isolation on failure),
  affinity scaling (price tracks affinity swing), `RecordInteraction`
  for each kind, kill-path event order, per-visitor + per-NPC scoping,
  clamp-no-op event suppression, Snapshot determinism + defensive copy,
  end-to-end determinism across two parallel runtimes.

A minimal `RecordingBus` (`TestSupport.cs`) is included for the same
reason the Boss / Weapon / Combat / Ecology test asmdefs ship one:
`Infrastructure.Event` is a Bootstrap-only leaf and is unavailable to
tests by policy. The same file ships a `TestVisitor` adapter and a
`Fixtures.Merchant()` helper.

---

## 16. Ending Runtime

`Gameplay/Ending/` is the run-completion sibling: the final boss falls,
a portal opens, the player walks in, and the run is summarised and
archived. The module is unusual because it has to read state from
**every** other gameplay sibling — but the sibling-isolation rule
still applies. Resolution: the asmdef references **`Core` + `Data`
+ the `Gameplay` umbrella only**, and Bootstrap (which has visibility
into every sibling) is responsible for projecting cross-sibling state
down to local shadow shapes (`RunBossMemory`, `RunBossEcho`,
`WorldDelta`) before handing them to Ending through `IRunSource`.

### Public API

| Type / Member                                                  | Kind         | Purpose                                                                                                  |
|----------------------------------------------------------------|--------------|----------------------------------------------------------------------------------------------------------|
| `EndingCondition` (struct)                                     | data         | `FinalBossId` + `BossesDefeated` + `TriggeredAtTicks`. Carries the "what triggered the ending" record.    |
| `EndingPortal` (struct)                                        | data         | Immutable view of the portal. `PortalId`, `Condition`, `SpawnedAtTicks`, `Entered`, target id + tick.    |
| `EndingReward` (struct)                                        | data         | The resolver's "outcome card": `Title` + `Score` + `WeaponProfileId` + `RunBossEcho`.                    |
| `RunBossAdaptation` (struct)                                   | shadow data  | Shadow of `Boss.BossAdaptation` (5 percentages summing to 0 or 100).                                     |
| `RunBossMemory` (struct)                                       | shadow data  | Shadow of `Boss.BossMemory` (5 `long` counters).                                                          |
| `RunBossEcho` (struct)                                         | shadow data  | Shadow of `Boss.BossEcho`: `BehaviorId : string`, `Adaptation`, `WeaponProfileId : string`.               |
| `WorldDelta` (struct)                                          | shadow data  | Input shadow: `Seed`, `TicksElapsed`, `ModifiedChunkCount`.                                              |
| `WorldSnapshot` (struct)                                       | data         | Output shadow embedded in `RunSummary` — same shape as `WorldDelta` today, kept separate for future drift.|
| `RunMetrics` (struct)                                          | data         | The 11 canonical metrics. `From(TelemetryState, WorldEcologyState, ...)` adapter included.               |
| `RunSummary` (struct)                                          | data         | Immutable record: `Reward` + `Metrics` + `WorldSnapshot` + `GeneratedAtTicks`.                            |
| `RunSnapshot` (struct)                                         | data         | Runtime view: current portal, lock flag, archived count.                                                  |
| `RunArchive` (class)                                           | data         | Append-only collection of `RunSummary`. No remove / overwrite / re-order.                                |
| `IRunSource`                                                   | interface    | Read-only input contract Bootstrap implements (Telemetry, Ecology, BossMemory, BossEcho, World, ...).    |
| `IRunTarget`                                                   | interface    | Identity-only interface for the actor entering the portal (`RunTargetId`).                                |
| `EndingResolver` (class)                                       | pure logic   | `ResolveTitle`, `ResolveScore`, `ResolveReward`, `ResolveSummary`. No state, no I/O.                      |
| `EndingRuntime` (class)                                        | façade       | `SpawnPortal` / `Interact` / `GenerateSummary` / `Archive` / `Snapshot`.                                  |
| `Events.PortalSpawned`                                         | event        | Fired the one time `SpawnPortal` actually creates a portal.                                              |
| `Events.PortalEntered`                                         | event        | Fired the one time `Interact` succeeds (subsequent calls suppress).                                      |
| `Events.RunCompleted`                                          | event        | Fired by `GenerateSummary`; carries the full `RunSummary`.                                                |
| `Events.ArchiveCreated`                                        | event        | Fired by `Archive`; carries the assigned index + the summary.                                            |

### Class diagram

```
                       +-----------------+
                       |   IRunTarget    |
                       |   RunTargetId   |
                       +--------+--------+
                                |
                                v   ── Bootstrap calls Interact(target)
+-------------+   uses    +-----+--------+   SpawnPortal/Interact   +----------------+
| EndingResolver|<--------+ EndingRuntime  +------------------------>|  EndingPortal  |
+-------------+           +----+-----+-----+                          | (state value)  |
        ^                      |     |                                +----------------+
        |                      |     | publishes
        | uses                 |     v
        |                      | +-----------------+
        |                      | |  IEventBus      |
        |                      | | (optional)      |
        |                      | +-----------------+
        |                      v
        |              +-------+----------+    append-only
        |              |  RunArchive       |
        |              +-------------------+
        |
        | reads
        v
+-------------+    project   +-----------------+
|  IRunSource +<-------------+    Bootstrap    +-------------- Boss / Weapon / NPC / World
+------+------+              +-----------------+               (sibling adapters)
       |
       v   (composes)
+-------------+   +-------------+   +----------------+
|  RunMetrics |   | EndingReward|   |  WorldSnapshot |
+------+------+   +------+------+   +--------+-------+
       |                 |                   |
       +------ embed ----+-------------------+
                            |
                            v
                     +-------------+
                     |  RunSummary  |   ── immutable, archive payload
                     +-------------+

Events:
  PortalSpawned → PortalEntered → RunCompleted → ArchiveCreated
```

### Ending flow

The spec's five-step flow maps onto four Bootstrap-driven runtime calls.
Each runtime call publishes exactly one event; Bootstrap drives the
chain by subscribing to those events.

1. **Final boss defeated.** Bootstrap subscribes to `Boss.Events.Domain.BossDefeated`
   (or the module-local Boss event) and, when the `FinalBossId` falls,
   builds an `EndingCondition` and calls:
   ```
   runtime.SpawnPortal(condition, ts);
   → publishes PortalSpawned   (spec: "spawn once, persist until used")
   ```
   Subsequent calls while the portal exists are no-ops — no second event.

2. **Player interacts.** Bootstrap reads the player's collision against
   the portal entity and forwards:
   ```
   runtime.Interact(target, ts);
   → publishes PortalEntered   (spec: "ignore repeated interaction")
   → flips the run-locked flag → SpawnPortal / Interact become no-ops
   ```

3. **Generate summary.** Bootstrap gathers the cross-sibling projection
   (Boss → `RunBossMemory` / `RunBossEcho`, Weapon → `WeaponProfileId`,
   NPC → nested affinities, World → `WorldDelta`), wraps it in an
   `IRunSource`, and calls:
   ```
   var summary = runtime.GenerateSummary(source, ts);
   → publishes RunCompleted(summary)
   ```
   The resolver assembles `RunMetrics`, picks `Title`, computes `Score`,
   passes `WeaponProfileId` + `BossEcho` through verbatim, and builds
   the `WorldSnapshot` from `WorldDelta`.

4. **Archive.**
   ```
   runtime.Archive(summary, ts);
   → publishes ArchiveCreated(index, summary, ts)
   ```
   The archive is append-only — once an index is assigned it never
   shifts; entries are never overwritten.

5. **End session.** Bootstrap responsibility — the Ending module
   simply leaves the run locked and waits.

### Title resolution

Argmax over the four world-axis counts in `RunMetrics`, with ties broken
by catalogue priority `Slayer ≻ Prospector ≻ Tyrant ≻ Architect`. If
every axis is zero the title is `The Wanderer`.

| Dominant axis        | Title          |
|----------------------|----------------|
| `MonsterKilled`      | The Slayer     |
| `ResourceMined`      | The Prospector |
| `NpcKilled`          | The Tyrant     |
| `BlocksPlaced`       | The Architect  |
| (all four = 0)       | The Wanderer   |

### Score formula

Pure weighted-sum, integer math, clamped at zero:

```
score = damage_dealt   * 1
      + magic_dealt    * 2
      + parries        * 10
      + dash_count     * 1
      + monster_killed * 20
      + resource_mined * 5
      + blocks_placed  * 1
      + bosses_defeated * 500
      - damage_taken   * 1
      - npc_killed     * 10
score = max(0, score)
```

Weights live as public `const long` on `EndingResolver` so tests and
this document pin the same numbers.

### Rules followed

- **No New Game+, no restart.** Once the run is locked it stays
  locked — `SpawnPortal` / `Interact` are permanent no-ops after that
  point. No path resets the runtime.
- **No save coupling.** `RunArchive` is in-memory only; the Ending
  module references neither `ChaosWorld.Infrastructure.Save` nor any
  Save DTO type. Persistence is left to a future Bootstrap + Save
  integration.
- **No UI, no combat.** Asmdef references are `Core` + `Data` + the
  Gameplay umbrella only — no `Presentation`, no `Combat`. The module
  doesn't compute hit, damage, or HP.
- **Deterministic + immutable outputs.** All public output types are
  `readonly struct` (`EndingReward`, `RunSummary`, `RunMetrics`,
  `WorldSnapshot`, …). Integer math throughout, no `System.Random`,
  no floats, no time access.
- **Event-driven.** Each of the four runtime methods publishes
  exactly one event; the orchestration is owned by Bootstrap through
  subscriptions, not by Ending.
- **Sibling isolation.** The Ending asmdef cannot — and does not —
  reference World / Combat / Weapon / Boss / Ecology / NPC. The
  shadow types (`RunBossMemory`, `RunBossEcho`, `RunBossAdaptation`,
  `WorldDelta`) are intentional duplication at the boundary, the same
  pattern Boss uses for `BossMemory.FromState(TelemetryState)` and
  Ecology uses for `EcologyTelemetry.FromState(WorldEcologyState)`.

### Tests

`Gameplay/Ending/Tests/ChaosWorld.Gameplay.Ending.Tests.asmdef`:

- `EndingResolverTests` — title for every dominant axis (4 + wanderer),
  catalogue-order tiebreak (`Slayer`-priority and a mid-table tie),
  score weight check (single canonical mix asserted exactly to 1319),
  negative-subtotal clamp, boss-weight dominance, reward
  passthrough, summary composition, determinism, null-source.
- `EndingRuntimeTests` — ctor validation, `SpawnPortal` idempotency +
  post-lock no-op, `Interact` first-call-wins semantics + repeat
  suppression + target validation, `GenerateSummary` works without a
  portal (pure helper), `Archive` index contiguity + uninitialized
  rejection + event count, `Snapshot` tracks portal / lock / count,
  full-flow event ordering (`PortalSpawned → PortalEntered → RunCompleted
  → ArchiveCreated`), and end-to-end determinism across two parallel
  runtimes.
- `RunArchiveTests` — empty archive, out-of-range indexer, append-only
  stable indices, uninitialized-summary rejection (must not grow the
  archive).
- `RunSummaryTests` — argument validation on every shadow / value type
  (`RunBossAdaptation`, `RunBossMemory`, `RunBossEcho`, `WorldDelta`,
  `EndingReward`, `EndingCondition`, `RunMetrics.From`), equality
  contracts, `WorldSnapshot.FromDelta` field copy.

A minimal `RecordingBus` + `TestTarget` + `TestSource` (`TestSupport.cs`)
match the pattern from every other module test suite.

---

## 17. What this foundation still does *not* decide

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
