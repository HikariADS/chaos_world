using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct ParrySucceeded : IEvent
    {
        public readonly string DefenderId;
        public readonly string AttackerId;
        public readonly int    Window;

        public ParrySucceeded(string defenderId, string attackerId, int window)
        {
            DefenderId = defenderId ?? string.Empty;
            AttackerId = attackerId ?? string.Empty;
            Window     = window;
        }

        public override string ToString()
            => "ParrySucceeded(defender=" + DefenderId + ", attacker=" + AttackerId + ", window=" + Window + ")";
    }
}
