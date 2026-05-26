using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Core.Events.Domain;
using ChaosWorld.Gameplay.Combat.Events;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Public façade for combat. Coordinates the clock, attack lifecycle,
    /// hit resolution, damage application, and event publication.
    ///
    /// Combat owns no entities — attackers and targets are passed in by
    /// the caller (gameplay or test). It only tracks attack instances,
    /// cooldowns, and active parry windows.
    ///
    /// Bootstrap composition responsibilities:
    ///   - Construct a single <c>EventBus</c> from <c>Infrastructure.Event</c>.
    ///   - Pass it as the <see cref="IEventBus"/> to <see cref="CombatRuntime"/>.
    ///   - Drive <see cref="AdvanceTicks"/> from the main loop.
    /// </summary>
    public sealed class CombatRuntime
    {
        private readonly IEventBus     _bus;
        private readonly HitResolver   _resolver;
        private readonly DamageSystem  _damage;

        private readonly List<AttackRuntime>          _active   = new List<AttackRuntime>();
        private readonly HashSet<IDamageable>         _targets  = new HashSet<IDamageable>();
        // Per-actor cooldowns keyed by "<actorId>::<actionKey>".
        private readonly Dictionary<string, Cooldown> _cooldowns = new Dictionary<string, Cooldown>(StringComparer.Ordinal);
        // Active parry windows keyed by defender id.
        private readonly Dictionary<string, long>     _parryUntil = new Dictionary<string, long>(StringComparer.Ordinal);

        public CombatClock  Clock     { get; }
        public DamageSystem Damage    => _damage;
        public HitResolver  Hits      => _resolver;
        public IEventBus    EventBus  => _bus;

        public IReadOnlyCollection<IDamageable> RegisteredTargets => _targets;
        public IReadOnlyList<AttackRuntime>     ActiveAttacks     => _active;

        public CombatRuntime(IEventBus eventBus, CombatClock clock = null)
        {
            _bus      = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            Clock     = clock ?? new CombatClock();
            _resolver = new HitResolver();
            _damage   = new DamageSystem();
        }

        // -----------------------------------------------------------------
        // Target registry
        // -----------------------------------------------------------------

        public void RegisterTarget(IDamageable target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            _targets.Add(target);
        }

        public bool UnregisterTarget(IDamageable target)
            => target != null && _targets.Remove(target);

        // -----------------------------------------------------------------
        // Attacks
        // -----------------------------------------------------------------

        /// <summary>
        /// Begin a new attack. Returns the in-flight <see cref="AttackRuntime"/>
        /// on success, or <c>null</c> if the attacker's cooldown for this
        /// attack is not ready.
        /// </summary>
        public AttackRuntime BeginAttack(IAttacker attacker, in AttackDefinition def)
        {
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));

            var key = CooldownKey(attacker.AttackerId, "attack:" + def.Id);
            if (!IsCooldownReady(key))
                return null;

            var atk = new AttackRuntime(attacker, in def, Clock.TimeTicks);
            _active.Add(atk);
            _cooldowns[key] = Cooldown.TriggerAt(Clock.TimeTicks, def.CooldownTicks);

            _bus.Publish(new AttackStarted(attacker.AttackerId, def.Id, Clock.TimeTicks));

            // Edge case: zero-windup attacks resolve immediately on the same tick.
            ResolveIfActive(atk);
            return atk;
        }

        // -----------------------------------------------------------------
        // Dash + iframes
        // -----------------------------------------------------------------

        /// <summary>
        /// Grant <paramref name="iframeTicks"/> of invincibility to
        /// <paramref name="actor"/>. Publishes <c>DashUsed</c> and
        /// <c>IframesGranted</c>. Returns <c>false</c> if the dash cooldown
        /// is not yet ready.
        /// </summary>
        public bool BeginDash(
            IDamageable actor,
            float       directionX,
            float       directionY,
            float       distance,
            long        iframeTicks,
            long        cooldownTicks)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            if (iframeTicks  < 0L) throw new ArgumentOutOfRangeException(nameof(iframeTicks));
            if (cooldownTicks < 0L) throw new ArgumentOutOfRangeException(nameof(cooldownTicks));

            var key = CooldownKey(actor.TargetId, "dash");
            if (!IsCooldownReady(key)) return false;

            long until = Clock.TimeTicks + iframeTicks;
            actor.GrantIframes(until);
            _cooldowns[key] = Cooldown.TriggerAt(Clock.TimeTicks, cooldownTicks);

            _bus.Publish(new DashUsed(actor.TargetId, directionX, directionY, distance));
            _bus.Publish(new IframesGranted(actor.TargetId, until, sourceTag: "dash"));
            return true;
        }

        /// <summary>
        /// Grant iframes without a dash. Intended for scripted
        /// invulnerability (post-revive grace, cinematics, etc.).
        /// </summary>
        public void GrantIframes(IDamageable actor, long iframeTicks, string sourceTag)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            if (iframeTicks < 0L) throw new ArgumentOutOfRangeException(nameof(iframeTicks));

            long until = Clock.TimeTicks + iframeTicks;
            actor.GrantIframes(until);
            _bus.Publish(new IframesGranted(actor.TargetId, until, sourceTag ?? string.Empty));
        }

        // -----------------------------------------------------------------
        // Parry
        // -----------------------------------------------------------------

        /// <summary>
        /// Open a parry window for <paramref name="defender"/> lasting
        /// <paramref name="windowTicks"/>. While the window is active, any
        /// hit on this defender is converted to a parry: zero damage, no
        /// iframes, fires <c>ParrySucceeded</c>.
        /// </summary>
        public bool BeginParry(IDamageable defender, long windowTicks, long cooldownTicks)
        {
            if (defender == null) throw new ArgumentNullException(nameof(defender));
            if (windowTicks   < 0L) throw new ArgumentOutOfRangeException(nameof(windowTicks));
            if (cooldownTicks < 0L) throw new ArgumentOutOfRangeException(nameof(cooldownTicks));

            var key = CooldownKey(defender.TargetId, "parry");
            if (!IsCooldownReady(key)) return false;

            _parryUntil[defender.TargetId] = Clock.TimeTicks + windowTicks;
            _cooldowns[key] = Cooldown.TriggerAt(Clock.TimeTicks, cooldownTicks);
            return true;
        }

        public bool IsParryActive(IDamageable defender)
        {
            if (defender == null) return false;
            return _parryUntil.TryGetValue(defender.TargetId, out var until)
                   && Clock.TimeTicks < until;
        }

        // -----------------------------------------------------------------
        // Tick driver
        // -----------------------------------------------------------------

        /// <summary>
        /// Advance combat by <paramref name="ticks"/>. Drives:
        ///   - clock
        ///   - active attacks (phase transitions)
        ///   - hit resolution on Windup→Active
        ///   - retirement of completed attacks
        ///   - parry-window expiry
        /// </summary>
        public void AdvanceTicks(long ticks)
        {
            if (ticks < 0L) throw new ArgumentOutOfRangeException(nameof(ticks));
            Clock.AdvanceTicks(ticks);

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var atk = _active[i];
                atk.AdvanceTicks(ticks);

                ResolveIfActive(atk);

                if (atk.IsDone)
                {
                    _bus.Publish(new AttackEnded(
                        attackerId:     atk.Attacker.AttackerId,
                        attackId:       atk.Definition.Id,
                        cancelled:      false,
                        timestampTicks: Clock.TimeTicks));
                    _active.RemoveAt(i);
                }
            }

            // Drop expired parry windows.
            if (_parryUntil.Count > 0)
            {
                var stale = new List<string>();
                foreach (var kvp in _parryUntil)
                    if (Clock.TimeTicks >= kvp.Value) stale.Add(kvp.Key);
                for (int i = 0; i < stale.Count; i++)
                    _parryUntil.Remove(stale[i]);
            }
        }

        // -----------------------------------------------------------------
        // Internal: hit resolution
        // -----------------------------------------------------------------

        private void ResolveIfActive(AttackRuntime atk)
        {
            if (atk.Phase != AttackPhase.Active) return;

            foreach (var ctx in _resolver.Resolve(atk, _targets, Clock.TimeTicks))
            {
                // Per-target dedup: an active hitbox may be re-evaluated on
                // every tick of the Active phase, but each target gets a
                // single resolution per swing.
                if (atk.HasResolvedTarget(ctx.Target.TargetId)) continue;

                DamageResult result;

                // Parry check (CombatRuntime-owned window OR receiver-driven).
                if (IsParryActive(ctx.Target) || TryReceiverParry(ctx))
                {
                    _parryUntil.Remove(ctx.Target.TargetId); // consume the window

                    result = _damage.Parried(in ctx);
                    _bus.Publish(new ParrySucceeded(
                        defenderId: ctx.Target.TargetId,
                        attackerId: ctx.Attacker.AttackerId,
                        window:     0));
                }
                else
                {
                    result = _damage.Apply(in ctx);
                }

                CallReceiverOnHit(ctx.Target, in result);

                // Mark as resolved on any interaction (hit, iframed, parried)
                // so a single swing never touches the same target twice.
                atk.MarkTargetResolved(ctx.Target.TargetId);

                if (result.Connected)
                {
                    _bus.Publish(new HitConfirmed(
                        attackerId:     result.AttackerId,
                        targetId:       result.TargetId,
                        attackId:       result.AttackId,
                        finalDamage:    result.FinalDamage,
                        isCritical:     result.IsCritical,
                        timestampTicks: result.TimestampTicks));

                    _bus.Publish(new DamageDealt(
                        attackerId: result.AttackerId,
                        targetId:   result.TargetId,
                        amount:     result.FinalDamage,
                        critical:   result.IsCritical));

                    // DamageTaken still needs a remaining-health field
                    // (Core.Events.Domain is locked). Read directly from
                    // the target post-mutation rather than mirroring it on
                    // DamageResult.
                    _bus.Publish(new DamageTaken(
                        victimId:        result.TargetId,
                        sourceId:        result.AttackerId,
                        amount:          result.FinalDamage,
                        remainingHealth: ctx.Target.Health));

                    if (result.TargetDowned)
                    {
                        _bus.Publish(new TargetDowned(
                            targetId:       result.TargetId,
                            killerId:       result.AttackerId,
                            attackId:       result.AttackId,
                            timestampTicks: result.TimestampTicks));
                    }
                }
            }
        }

        /// <summary>Force an in-flight attack to end immediately. Publishes <c>AttackEnded</c> with <c>cancelled = true</c>.</summary>
        public bool CancelAttack(AttackRuntime attack)
        {
            if (attack == null) return false;
            if (!_active.Remove(attack)) return false;

            attack.Cancel();
            _bus.Publish(new AttackEnded(
                attackerId:     attack.Attacker.AttackerId,
                attackId:       attack.Definition.Id,
                cancelled:      true,
                timestampTicks: Clock.TimeTicks));
            return true;
        }

        private static bool TryReceiverParry(in DamageContext ctx)
        {
            return ctx.Target is IHitReceiver receiver
                && receiver.TryParry(in ctx);
        }

        private static void CallReceiverOnHit(IDamageable target, in DamageResult result)
        {
            if (target is IHitReceiver receiver)
                receiver.OnHit(in result);
        }

        // -----------------------------------------------------------------
        // Cooldown helpers
        // -----------------------------------------------------------------

        private static string CooldownKey(string actorId, string actionKey)
            => (actorId ?? string.Empty) + "::" + (actionKey ?? string.Empty);

        private bool IsCooldownReady(string key)
            => !_cooldowns.TryGetValue(key, out var cd) || cd.IsReady(Clock.TimeTicks);

        /// <summary>
        /// Inspect a cooldown by (actor, action) without triggering it.
        /// Returns <see cref="Cooldown.Ready"/> if none is registered.
        /// </summary>
        public Cooldown GetCooldown(string actorId, string actionKey)
            => _cooldowns.TryGetValue(CooldownKey(actorId, actionKey), out var cd)
                ? cd
                : Cooldown.Ready;
    }
}
