using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Authored catalogue grouping a set of NPC archetypes with their
    /// spawn rules. Mirrors <c>EcologyProfile</c> / <c>WeaponEvolutionProfile</c>:
    /// immutable after construction, indexed for O(1) lookup, and ships
    /// a <see cref="Default"/> factory that hosts the canonical archetypes
    /// for the bootstrap scene.
    /// </summary>
    public sealed class NpcProfile
    {
        public string                                       Id           { get; }
        public IReadOnlyDictionary<string, NpcDefinition>   Definitions  { get; }
        public IReadOnlyDictionary<string, NpcSpawnRule>    SpawnRules   { get; }

        public NpcProfile(
            string                       id,
            IEnumerable<NpcDefinition>   definitions,
            IEnumerable<NpcSpawnRule>    spawnRules)
        {
            if (string.IsNullOrEmpty(id))    throw new ArgumentException("id required", nameof(id));
            if (definitions == null)         throw new ArgumentNullException(nameof(definitions));
            if (spawnRules  == null)         throw new ArgumentNullException(nameof(spawnRules));

            Id = id;

            var defs = new Dictionary<string, NpcDefinition>(StringComparer.Ordinal);
            foreach (var def in definitions)
            {
                if (def == null) throw new ArgumentException("definitions must not contain null", nameof(definitions));
                if (defs.ContainsKey(def.Id))
                    throw new ArgumentException("duplicate npc id: " + def.Id, nameof(definitions));
                defs[def.Id] = def;
            }
            Definitions = defs;

            var rules = new Dictionary<string, NpcSpawnRule>(StringComparer.Ordinal);
            foreach (var rule in spawnRules)
            {
                if (string.IsNullOrEmpty(rule.NpcId))
                    throw new ArgumentException("spawn rule missing NpcId", nameof(spawnRules));
                if (!defs.ContainsKey(rule.NpcId))
                    throw new ArgumentException("spawn rule references unknown NpcId: " + rule.NpcId, nameof(spawnRules));
                if (rules.ContainsKey(rule.NpcId))
                    throw new ArgumentException("duplicate spawn rule for: " + rule.NpcId, nameof(spawnRules));
                rules[rule.NpcId] = rule;
            }
            SpawnRules = rules;
        }

        public bool TryGetDefinition(string id, out NpcDefinition def)
        {
            if (id == null) { def = null; return false; }
            return Definitions.TryGetValue(id, out def);
        }

        public bool TryGetSpawnRule(string id, out NpcSpawnRule rule)
        {
            if (id == null) { rule = default; return false; }
            return SpawnRules.TryGetValue(id, out rule);
        }

        // -----------------------------------------------------------------
        // Default profile — minimal authored catalogue (Bootstrap can
        // swap in a Content-authored one). Two archetypes:
        //   • "merchant"  : sells potions & buys ore.
        //   • "blacksmith": sells weapons (no buy-side).
        // -----------------------------------------------------------------
        public static NpcProfile Default()
        {
            var merchantOffers = new List<NpcOffer>
            {
                new NpcOffer("merchant.sell.potion", OfferKind.Sell, "potion.health", basePrice: 25, maxCount:  5),
                new NpcOffer("merchant.buy.ore",    OfferKind.Buy,  "ore.iron",      basePrice:  8, maxCount: 20),
            };
            var merchantStock = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "potion.health", 5 },
            };
            var merchant = new NpcDefinition("merchant", "Wandering Merchant", merchantOffers, merchantStock);

            var blacksmithOffers = new List<NpcOffer>
            {
                new NpcOffer("smith.sell.sword", OfferKind.Sell, "weapon.sword.iron", basePrice: 200, maxCount: 1),
                new NpcOffer("smith.sell.axe",   OfferKind.Sell, "weapon.axe.iron",   basePrice: 240, maxCount: 1),
            };
            var blacksmithStock = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "weapon.sword.iron", 1 },
                { "weapon.axe.iron",   1 },
            };
            var blacksmith = new NpcDefinition("blacksmith", "Village Blacksmith", blacksmithOffers, blacksmithStock);

            var rules = new List<NpcSpawnRule>
            {
                new NpcSpawnRule("merchant",   baseSpawnChancePercent: 60, killsBeforePenalty: 1, penaltyPerKillPercent: 10),
                new NpcSpawnRule("blacksmith", baseSpawnChancePercent: 40, killsBeforePenalty: 1, penaltyPerKillPercent: 15),
            };

            return new NpcProfile("default", new[] { merchant, blacksmith }, rules);
        }
    }
}
