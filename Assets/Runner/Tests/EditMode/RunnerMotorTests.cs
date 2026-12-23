using NUnit.Framework;
using Runner.Core;

namespace Runner.Tests
{
    public sealed class RunnerMotorTests
    {
        private const float Dt = 1f / 60f;
        private const float Speed = 7f;

        private JumpSettings jump;
        private RunnerMotor motor;

        [SetUp]
        public void SetUp()
        {
            jump = new JumpSettings();
            motor = new RunnerMotor(jump);
        }

        private static Course With(ChunkLayout chunk)
        {
            var course = new Course();
            course.Append(chunk);
            return course;
        }

        private static Course Flat() => With(new ChunkLayout { Length = 200f });

        private float PeakOfJump(int holdTicks)
        {
            Course course = Flat();
            RunnerState s = RunnerState.OnGround(1f);
            float peak = 0f;
            for (int i = 0; i < 120; i++)
            {
                motor.Step(ref s, new RunnerInput(i == 0, i < holdTicks), Speed, Dt, course);
                peak = System.Math.Max(peak, s.Y);
            }
            Assert.IsTrue(s.Grounded, "The runner should be back on the ground.");
            return peak;
        }

        [Test]
        public void HeldJump_ReachesTheConfiguredHeight() =>
            Assert.AreEqual(jump.Height, PeakOfJump(120), 0.03f);

        [Test]
        public void ReleasingEarly_GivesALowerJump() =>
            Assert.Less(PeakOfJump(3), jump.Height * 0.6f);

        [Test]
        public void JumpWorksJustAfterLeavingAnEdge_ButNotLater()
        {
            Assert.IsTrue(JumpsAfterEdge(2), "Inside coyote time");
            Assert.IsFalse(JumpsAfterEdge(12), "After coyote time");
        }

        private bool JumpsAfterEdge(int ticksLate)
        {
            Course course = With(new ChunkLayout { Length = 60f, Gaps = new[] { new GapSpec { X = 5f, Width = 40f } } });
            RunnerState s = RunnerState.OnGround(1f);
            while (s.Grounded) motor.Step(ref s, default, Speed, Dt, course);
            for (int i = 1; i < ticksLate; i++) motor.Step(ref s, default, Speed, Dt, course);
            return (motor.Step(ref s, new RunnerInput(true, true), Speed, Dt, course) & RunnerEvents.Jumped) != 0;
        }

        [Test]
        public void PressJustBeforeLanding_IsRemembered()
        {
            Course course = Flat();
            RunnerState s = RunnerState.OnGround(1f);
            motor.Step(ref s, new RunnerInput(true, true), Speed, Dt, course);
            while (s.VelocityY > 0f || s.Y > 0.5f) motor.Step(ref s, new RunnerInput(false, true), Speed, Dt, course);

            RunnerEvents events = motor.Step(ref s, new RunnerInput(true, true), Speed, Dt, course);
            for (int i = 0; i < 8; i++) events |= motor.Step(ref s, new RunnerInput(false, true), Speed, Dt, course);

            Assert.IsTrue((events & RunnerEvents.Landed) != 0);
            Assert.IsTrue((events & RunnerEvents.Jumped) != 0);
        }

        [Test]
        public void SeamsBetweenGroundPieces_DoNotStopTheRunner()
        {
            var course = new Course();
            for (int i = 0; i < 20; i++) course.Append(new ChunkLayout { Length = 3f });
            RunnerState s = RunnerState.OnGround(1f);
            while (s.X < 55f)
            {
                Assert.AreEqual(RunnerEvents.None, motor.Step(ref s, default, Speed, Dt, course));
                Assert.IsTrue(s.Grounded);
            }
        }

        [Test]
        public void WallSpikesAndGaps_EndTheRun()
        {
            Assert.IsTrue(Crashes(new ChunkLayout { Length = 60f, Blocks = new[] { new BlockSpec { X = 8f, Width = 3f, Height = 1f } } }));
            Assert.IsTrue(Crashes(new ChunkLayout { Length = 60f, Spikes = new[] { new SpikeSpec { X = 8f, Count = 1 } } }));
            Assert.IsTrue(Crashes(new ChunkLayout { Length = 60f, Gaps = new[] { new GapSpec { X = 8f, Width = 3f } } }));
            Assert.IsFalse(Crashes(new ChunkLayout { Length = 60f }));
        }

        private bool Crashes(ChunkLayout chunk)
        {
            Course course = With(chunk);
            RunnerState s = RunnerState.OnGround(1f);
            while (s.X < 40f)
                if ((motor.Step(ref s, default, Speed, Dt, course) & RunnerEvents.Crashed) != 0) return true;
            return false;
        }
    }
}
