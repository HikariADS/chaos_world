using System;

namespace ChaosWorld.Data.Runtime.Common
{
    /// <summary>
    /// 2D position in world units. Pure value type — no UnityEngine.Vector2
    /// dependency, so the runtime data model stays decoupled from the engine.
    /// </summary>
    [Serializable]
    public readonly struct Position2D : IEquatable<Position2D>
    {
        public readonly float X;
        public readonly float Y;

        public Position2D(float x, float y) { X = x; Y = y; }

        public static readonly Position2D Zero = default;

        public bool Equals(Position2D other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Position2D p && Equals(p);
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397) ^ Y.GetHashCode());
        public static bool operator ==(Position2D a, Position2D b) => a.Equals(b);
        public static bool operator !=(Position2D a, Position2D b) => !a.Equals(b);

        public override string ToString() => "(" + X + "," + Y + ")";
    }
}
