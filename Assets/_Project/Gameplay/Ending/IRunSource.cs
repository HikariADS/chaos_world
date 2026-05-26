using System.Collections.Generic;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Read-only input contract the Ending module consumes when
    /// generating a <see cref="RunSummary"/>. Bootstrap implements
    /// this — it is the only place in the codebase with visibility
    /// into every gameplay sibling, so it is the right layer to
    /// project Boss / Weapon / NPC / World state down to the
    /// <see cref="RunBossMemory"/> / <see cref="RunBossEcho"/> /
    /// <see cref="WorldDelta"/> shadow types.
    ///
    /// Telemetry and ecology are passed through as Data DTOs
    /// (<see cref="TelemetryState"/> / <see cref="WorldEcologyState"/>)
    /// — they're allowed dependencies for any Gameplay sibling.
    /// </summary>
    public interface IRunSource
    {
        /// <summary>Combat counters (5 fields).</summary>
        TelemetryState Telemetry { get; }

        /// <summary>World ecology counters (4 fields).</summary>
        WorldEcologyState Ecology { get; }

        /// <summary>Cumulative Boss-memory counters, widened to long. Projected from <c>Boss.BossMemory</c>.</summary>
        RunBossMemory BossMemory { get; }

        /// <summary>The weapon profile id the player ended the run with.</summary>
        string WeaponProfileId { get; }

        /// <summary>NPC affinity book: visitor id → npc id → affinity in [-100, 100].</summary>
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> NpcAffinities { get; }

        /// <summary>World delta — seed, ticks elapsed, modified chunk count.</summary>
        WorldDelta World { get; }

        /// <summary>Pre-computed boss echo (Bootstrap calls <c>Boss.GenerateEchoBoss</c> and projects).</summary>
        RunBossEcho BossEcho { get; }

        /// <summary>How many bosses the player defeated this run.</summary>
        int BossesDefeated { get; }

        /// <summary>Total run length in ticks (== World.TicksElapsed in normal flows; carried separately so a test can vary it).</summary>
        long TimeTicks { get; }
    }
}
