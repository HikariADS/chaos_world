using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Pure functions over <see cref="BossMemory"/>:
    ///
    ///   • <see cref="ResolveWeaponProfileId"/> — a weighted vote that
    ///     turns the five memory counters into a string Weapon-profile Id
    ///     (the cross-sibling contract).
    ///   • <see cref="ResolveReward"/> — bundles the chosen profile Id
    ///     with a deterministic score into a <see cref="BossReward"/>.
    ///   • <see cref="GenerateEchoBoss"/> — picks one of five static
    ///     "echo" <see cref="BossBehavior"/>s, packages it with the
    ///     normalized <see cref="BossAdaptation"/> and the weapon
    ///     profile Id, and returns it as a <see cref="BossEcho"/>.
    ///
    /// All methods are deterministic and stateless — no random, no AI
    /// learning, no ML. Same memory in → same outputs out, on every
    /// platform. There is **no scaling** of health, damage or cooldown
    /// from telemetry: <see cref="GenerateEchoBoss"/>'s selected
    /// behavior carries fixed, authored constants.
    ///
    /// The catalogue of weapon-profile Id strings is intentionally
    /// duplicated from the Weapon module: Boss cannot reference Weapon
    /// types directly (sibling rule), so the Ids cross as bare strings.
    /// Bootstrap is responsible for verifying that the chosen Id exists
    /// in <c>WeaponResolver.Profiles</c> before applying it.
    /// </summary>
    public sealed class BossResolver
    {
        // ----- weapon-profile Id constants (string-only contract) ---------

        public const string ProfileDefault   = "default";
        public const string ProfileBerserker = "berserker";
        public const string ProfileBulwark   = "bulwark";
        public const string ProfileArcane    = "arcane";
        public const string ProfileCounter   = "counter";
        public const string ProfileCyclone   = "cyclone";

        // -----------------------------------------------------------------
        // Profile catalogue: weighted-resolution inputs
        // -----------------------------------------------------------------
        //
        // Each row is one profile's affinity vector against the five
        // memory counters in field order:
        //
        //                   DmgDealt  DmgTaken  MagicDealt  Parries  DashCount
        //   berserker        10        1         2           1        1
        //   bulwark           1       10         1           2        1
        //   arcane            2        1        10           1        1
        //   counter           1        2         1          10        1
        //   cyclone           1        1         2           1       10
        //
        // - Each profile has exactly one "primary" axis it weights x10.
        // - Secondary affinities at 2 capture the natural cross-influence
        //   (defensive players block harder *with* a parry, mages bleed
        //   damage in side-effects, etc.). All other axes are background
        //   noise at 1.
        // - Profile order also encodes the tie-break priority: when two
        //   profiles score the same, the earlier one in this table wins.

        private static readonly long[][] ProfileAffinity =
        {
            new long[] { 10,  1,  2,  1,  1 },   // berserker
            new long[] {  1, 10,  1,  2,  1 },   // bulwark
            new long[] {  2,  1, 10,  1,  1 },   // arcane
            new long[] {  1,  2,  1, 10,  1 },   // counter
            new long[] {  1,  1,  2,  1, 10 },   // cyclone
        };

        private static readonly string[] ProfileIds =
        {
            ProfileBerserker,
            ProfileBulwark,
            ProfileArcane,
            ProfileCounter,
            ProfileCyclone,
        };

        // -----------------------------------------------------------------
        // Weapon-profile Id — weighted resolution
        // -----------------------------------------------------------------

        /// <summary>
        /// Pick the weapon-profile Id this memory points at via a
        /// weighted dot-product over the five counters against the
        /// in-resolver affinity table. This is the "weighted resolution"
        /// the spec calls for — every counter contributes to every
        /// profile's score, not just the dominant counter.
        ///
        /// Algorithm:
        ///   • Return <see cref="ProfileDefault"/> when the memory is
        ///     entirely empty — no signal to weight.
        ///   • For each profile, score =
        ///     Σ counter[i] · affinity[profile][i]. The profile with the
        ///     largest score wins.
        ///   • Ties are broken by catalogue order (earlier profile wins),
        ///     mirroring how <c>WeaponResolver</c> uses its
        ///     <c>Priority</c> field.
        ///
        /// Deterministic, integer-only — same input always produces the
        /// same string Id on every platform.
        /// </summary>
        public string ResolveWeaponProfileId(in BossMemory memory)
        {
            if (memory.IsEmpty) return ProfileDefault;

            long bestScore = long.MinValue;
            int  bestIdx   = 0;

            for (int p = 0; p < ProfileAffinity.Length; p++)
            {
                long[] aff = ProfileAffinity[p];
                long score =
                      memory.DamageDealt * aff[0]
                    + memory.DamageTaken * aff[1]
                    + memory.MagicDealt  * aff[2]
                    + memory.Parries     * aff[3]
                    + memory.DashCount   * aff[4];

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx   = p;
                }
            }

            return ProfileIds[bestIdx];
        }

        // -----------------------------------------------------------------
        // Reward
        // -----------------------------------------------------------------

        /// <summary>
        /// Compute the <see cref="BossReward"/> for completing
        /// <paramref name="bossId"/> with the supplied <paramref name="memory"/>.
        ///
        /// Score is derived deterministically from the memory:
        ///   <c>score = 1000 + (DamageDealt + 2·Parries + DashCount)·10
        ///                  - DamageTaken·5</c>
        /// clamped to non-negative. Saturating arithmetic uses
        /// <see cref="long"/> to avoid overflow before clamping into the
        /// <see cref="int"/> Score field.
        ///
        /// The profile Id portion of the reward goes through
        /// <see cref="ResolveWeaponProfileId"/>, which uses *weighted
        /// resolution* — not an argmax over a single counter.
        /// </summary>
        public BossReward ResolveReward(string bossId, in BossMemory memory, long timestampTicks)
        {
            if (string.IsNullOrEmpty(bossId)) throw new ArgumentException("bossId required", nameof(bossId));

            long bonus =
                  memory.DamageDealt
                + memory.Parries     * 2L
                + memory.DashCount;
            long penalty = memory.DamageTaken * 5L;

            long raw = 1000L + bonus * 10L - penalty;
            if (raw < 0L) raw = 0L;
            if (raw > int.MaxValue) raw = int.MaxValue;

            return new BossReward(
                bossId:          bossId,
                weaponProfileId: ResolveWeaponProfileId(in memory),
                score:           (int)raw,
                timestampTicks:  timestampTicks);
        }

        // -----------------------------------------------------------------
        // Echo boss generation
        // -----------------------------------------------------------------
        //
        // The "echo" catalogue mirrors the five adaptation axes: each
        // axis has one canonical static behavior the boss takes on when
        // that axis dominates. The behaviors' damage/range/cooldown are
        // *fixed constants* — telemetry never scales them. All memory
        // does is pick which row of the catalogue is returned.

        private static readonly BossBehavior EchoAggression = new BossBehavior(
            id:                "echo.aggression",
            patterns:          new[] { "slash.A", "thrust.A", "spin.A" },
            baseDamage:        60,
            baseRange:         120,
            baseCooldownTicks: 50L);

        private static readonly BossBehavior EchoDefense = new BossBehavior(
            id:                "echo.defense",
            patterns:          new[] { "guard.A", "shove.A", "counter.B" },
            baseDamage:        40,
            baseRange:          80,
            baseCooldownTicks: 80L);

        private static readonly BossBehavior EchoMagic = new BossBehavior(
            id:                "echo.magic",
            patterns:          new[] { "bolt.A", "blast.A", "summon.A" },
            baseDamage:        50,
            baseRange:         200,
            baseCooldownTicks: 70L);

        private static readonly BossBehavior EchoCounter = new BossBehavior(
            id:                "echo.counter",
            patterns:          new[] { "parry.A", "riposte.A", "feint.B" },
            baseDamage:        45,
            baseRange:          90,
            baseCooldownTicks: 60L);

        private static readonly BossBehavior EchoMobility = new BossBehavior(
            id:                "echo.mobility",
            patterns:          new[] { "dash.A", "slash.A", "leap.B" },
            baseDamage:        35,
            baseRange:         100,
            baseCooldownTicks: 40L);

        private static readonly BossBehavior EchoNeutral = new BossBehavior(
            id:                "echo.neutral",
            patterns:          new[] { "slash.A", "thrust.A" },
            baseDamage:        50,
            baseRange:         100,
            baseCooldownTicks: 60L);

        private static readonly BossBehavior[] AxisBehaviors =
        {
            EchoAggression,   // 0 ↔ Aggression
            EchoDefense,      // 1 ↔ Defense
            EchoMagic,        // 2 ↔ Magic
            EchoCounter,      // 3 ↔ Counter
            EchoMobility,     // 4 ↔ Mobility
        };

        /// <summary>
        /// Build an <see cref="BossEcho"/> blueprint from previous-run
        /// memory. The output has three peer fields per the spec:
        /// <c>BossBehavior</c>, <c>BossAdaptation</c>, <c>WeaponProfileId</c>.
        ///
        /// Generation flow (all deterministic, all integer-only):
        ///   1. Normalize <paramref name="memory"/> into a
        ///      <see cref="BossAdaptation"/>. Empty memory → Neutral.
        ///   2. Pick the static <see cref="BossBehavior"/>:
        ///        • Neutral adaptation → <c>echo.neutral</c>.
        ///        • Otherwise the highest of {Aggression, Defense, Magic,
        ///          Counter, Mobility} maps 1:1 to a fixed catalogue
        ///          entry. Ties go to the earlier axis (Aggression first).
        ///        Critically: the returned behavior's damage / range /
        ///        cooldown are constants. Memory does **not** scale them.
        ///   3. Pick the weapon-profile Id via the weighted resolver
        ///      (<see cref="ResolveWeaponProfileId"/>).
        ///
        /// <paramref name="id"/> is reserved for the encounter Id the
        /// caller wants to associate this blueprint with. It is not
        /// embedded in the returned <see cref="BossEcho"/> today (Echo
        /// is a pure shape descriptor), but the parameter is kept so
        /// Bootstrap has a single forwarding seam if it later attaches
        /// the Id to an authored <see cref="BossDefinition"/>.
        /// </summary>
        public BossEcho GenerateEchoBoss(string id, in BossMemory memory)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id required", nameof(id));

            BossAdaptation adaptation = memory.Normalize();
            BossBehavior   behavior   = SelectEchoBehavior(in adaptation);
            string         profileId  = ResolveWeaponProfileId(in memory);

            return new BossEcho(behavior, adaptation, profileId);
        }

        // -----------------------------------------------------------------

        private static BossBehavior SelectEchoBehavior(in BossAdaptation a)
        {
            if (a.IsNeutral) return EchoNeutral;

            // Field-order tie-break: Aggression > Defense > Magic > Counter > Mobility.
            int[] axes =
            {
                a.Aggression,
                a.Defense,
                a.Magic,
                a.Counter,
                a.Mobility,
            };

            int bestIdx = 0;
            int bestVal = axes[0];
            for (int i = 1; i < axes.Length; i++)
            {
                if (axes[i] > bestVal)
                {
                    bestIdx = i;
                    bestVal = axes[i];
                }
            }
            return AxisBehaviors[bestIdx];
        }
    }
}
