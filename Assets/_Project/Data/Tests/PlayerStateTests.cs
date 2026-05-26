using NUnit.Framework;
using ChaosWorld.Data.Runtime;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Data.Tests
{
    public sealed class PlayerStateTests
    {
        [Test]
        public void Empty_HasSafeDefaults()
        {
            var p = PlayerState.Empty;

            Assert.AreEqual(Position2D.Zero, p.Position);
            Assert.AreEqual(default(HealthState), p.Health);
            Assert.IsFalse(p.Checkpoint.HasCheckpoint);
            Assert.AreSame(InventoryState.Empty, p.Inventory);
            Assert.AreSame(SkillState.Empty,     p.Skills);
        }

        [Test]
        public void Constructor_ComposesAllSubStates()
        {
            var pos      = new Position2D(3.5f, -2f);
            var hp       = HealthState.Full(100);
            var cp       = new CheckpointState("spawn_a", new Position2D(0, 0));
            var inv      = new InventoryState(capacity: 8, currency: 50);
            var skills   = new SkillState(skillPoints: 2);

            var p = new PlayerState(pos, hp, cp, inv, skills);

            Assert.AreEqual(pos,   p.Position);
            Assert.AreEqual(hp,    p.Health);
            Assert.AreEqual(cp,    p.Checkpoint);
            Assert.AreSame(inv,    p.Inventory);
            Assert.AreSame(skills, p.Skills);
        }

        [Test]
        public void With_OnlyPosition_LeavesOtherFieldsIntact()
        {
            var hp     = HealthState.Full(50);
            var skills = new SkillState(skillPoints: 5);
            var p1     = new PlayerState(position: new Position2D(0, 0), health: hp, skills: skills);

            var p2 = p1.With(position: new Position2D(10, 5));

            Assert.AreEqual(new Position2D(10, 5), p2.Position);
            Assert.AreEqual(hp,                   p2.Health);
            Assert.AreSame(skills,                 p2.Skills);
            Assert.AreEqual(new Position2D(0, 0), p1.Position, "original untouched");
        }

        [Test]
        public void With_HealthDamage_DoesNotAffectPreviousValue()
        {
            var p1 = new PlayerState(health: HealthState.Full(100));
            var p2 = p1.With(health: p1.Health.WithCurrent(40));

            Assert.AreEqual(40,  p2.Health.Current);
            Assert.AreEqual(100, p2.Health.Maximum);
            Assert.AreEqual(100, p1.Health.Current, "original untouched");
        }

        [Test]
        public void HealthState_OverMax_GetsClamped()
        {
            var hp = new HealthState(current: 200, maximum: 50);
            Assert.AreEqual(50, hp.Current);
            Assert.AreEqual(50, hp.Maximum);
        }

        [Test]
        public void HealthState_NegativeCurrent_ClampedToZero_NotAlive()
        {
            var hp = new HealthState(current: -10, maximum: 50);
            Assert.AreEqual(0, hp.Current);
            Assert.IsFalse(hp.IsAlive);
        }

        [Test]
        public void Checkpoint_HasCheckpoint_WhenIdNonEmpty()
        {
            var none = CheckpointState.None;
            var set  = new CheckpointState("village", new Position2D(12, 7));

            Assert.IsFalse(none.HasCheckpoint);
            Assert.IsTrue(set.HasCheckpoint);
            Assert.AreEqual(new Position2D(12, 7), set.Position);
        }
    }
}
