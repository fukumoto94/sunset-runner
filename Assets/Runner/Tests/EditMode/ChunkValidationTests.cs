using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Runner.Core;
using Runner.Core.Validation;
using Runner.Game;
using UnityEditor;

namespace Runner.Tests
{
    /// <summary>Plays the real chunks with the real motor to prove the game never builds an impossible track.</summary>
    public sealed class ChunkValidationTests
    {
        private const float Dt = 1f / 60f;

        // The solver may only act every 100 ms, so each jump needs a window a person can hit.
        private const int TicksPerDecision = 6;

        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Runner/Data/GameConfig.asset");

        [Test]
        public void EveryPairOfChunks_CanBeBeaten_AtEverySpeedItAppears()
        {
            GameConfig config = Config;
            var solver = new CourseSolver(new RunnerMotor(config.Jump), Dt, TicksPerDecision);
            var failures = new List<string>();

            foreach (ChunkLayout first in config.Chunks)
            foreach (ChunkLayout second in config.Chunks.Where(c => c != first))
            {
                float slowest = Math.Max(config.Speed.Start, Math.Max(first.MinSpeed, second.MinSpeed));
                foreach (float speed in new[] { slowest, (slowest + config.Speed.Max) / 2f, config.Speed.Max })
                {
                    var course = new Course();
                    course.Append(first);
                    course.Append(second);
                    float end = course.EndX;
                    course.Append(new ChunkLayout { Length = 20f });
                    for (int delay = 0; delay < TicksPerDecision; delay++)
                        if (!solver.CanFinish(course, speed, end, delay))
                            failures.Add($"{first.Name} + {second.Name} at {speed:0.0} u/s, offset {delay}");
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void Validator_RejectsAnImpossibleChunk()
        {
            var solver = new CourseSolver(new RunnerMotor(Config.Jump), Dt, TicksPerDecision);
            var course = new Course();
            course.Append(new ChunkLayout { Length = 40f, Gaps = new[] { new GapSpec { X = 8f, Width = 15f } } });
            Assert.IsFalse(solver.CanFinish(course, 8f, 35f));
        }
    }
}
