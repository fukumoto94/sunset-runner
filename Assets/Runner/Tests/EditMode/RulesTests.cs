using System.Collections.Generic;
using NUnit.Framework;
using Runner.Core;

namespace Runner.Tests
{
    public sealed class RulesTests
    {
        private sealed class MemoryStore : IBestScoreStore
        {
            public int Value;
            public int Saves;
            public int Load() => Value;
            public void Save(int score) { Value = score; Saves++; }
        }

        [Test]
        public void Score_AddsDistanceAndCrystals_AndSavesOnlyANewBest()
        {
            var store = new MemoryStore { Value = 100 };
            var session = new RunSession(store);

            session.Start();
            session.Advance(50.9f);
            session.AddCrystals(2);
            session.Finish();
            Assert.AreEqual(70, session.Score);
            Assert.AreEqual(0, store.Saves);

            session.Start();
            Assert.AreEqual(0, session.Score);
            session.Advance(120f);
            session.Finish();
            Assert.IsTrue(session.IsNewBest);
            Assert.AreEqual(120, store.Value);
        }

        [Test]
        public void PausedRun_DoesNotScore()
        {
            var session = new RunSession(new MemoryStore());
            session.Start();
            session.Pause();
            session.Advance(30f);
            session.AddCrystals(1);
            Assert.AreEqual(0, session.Score);
            session.Resume();
            Assert.AreEqual(RunPhase.Running, session.Phase);
        }

        [Test]
        public void Picker_RespectsSpeedAndNeverRepeats()
        {
            var chunks = new List<ChunkLayout> { new ChunkLayout(), new ChunkLayout(), new ChunkLayout { MinSpeed = 10f } };
            var picker = new ChunkPicker(chunks, 1);
            ChunkLayout last = null;
            for (int i = 0; i < 200; i++)
            {
                ChunkLayout next = picker.Next(8f);
                Assert.AreNotSame(last, next);
                Assert.LessOrEqual(next.MinSpeed, 8f);
                last = next;
            }
        }

        [Test]
        public void Picker_WithTheSameSeed_BuildsTheSameTrack()
        {
            var chunks = new List<ChunkLayout> { new ChunkLayout(), new ChunkLayout(), new ChunkLayout(), new ChunkLayout() };
            var a = new ChunkPicker(chunks, 42);
            var b = new ChunkPicker(chunks, 42);
            for (int i = 0; i < 50; i++) Assert.AreSame(a.Next(9f), b.Next(9f));
        }

        [Test]
        public void Speed_RisesFromStartToMaxAndStops()
        {
            var speed = new SpeedSettings();
            Assert.AreEqual(speed.Start, speed.Evaluate(0f), 1e-4f);
            Assert.Less(speed.Evaluate(100f), speed.Evaluate(200f));
            Assert.AreEqual(speed.Max, speed.Evaluate(speed.DistanceToMax * 5f), 1e-4f);
        }

        [Test]
        public void Crystal_IsCollectedOnce()
        {
            var course = new Course();
            int first = course.Append(new ChunkLayout { Crystals = new[] { new CrystalSpec { X = 5f, Y = 0.7f } } });
            var hits = new List<int>();
            Box body = RunnerMotor.BodyOf(RunnerState.OnGround(5f));
            course.Collect(body, hits);
            CollectionAssert.AreEqual(new[] { first }, hits);
            course.Collect(body, hits);
            Assert.IsEmpty(hits);
        }
    }
}
