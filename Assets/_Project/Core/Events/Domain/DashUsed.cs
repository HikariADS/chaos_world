using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct DashUsed : IEvent
    {
        public readonly string ActorId;
        public readonly float  DirectionX;
        public readonly float  DirectionY;
        public readonly float  Distance;

        public DashUsed(string actorId, float directionX, float directionY, float distance)
        {
            ActorId    = actorId ?? string.Empty;
            DirectionX = directionX;
            DirectionY = directionY;
            Distance   = distance;
        }

        public override string ToString()
            => "DashUsed(actor=" + ActorId + ", dir=(" + DirectionX + "," + DirectionY + "), distance=" + Distance + ")";
    }
}
