using System.Collections.Generic;

namespace Runner.Core.Validation
{
    public enum RunnerAction
    {
        Run,
        ShortJump,
        FullJump
    }

    /// <summary>
    /// Searches for a way through a course using the game's own motor. Used to prove that every chunk can be
    /// beaten and to drive the bot in the tests.
    /// </summary>
    public sealed class CourseSolver
    {
        private const int ShortHoldTicks = 4;
        private static readonly RunnerAction[] Options = { RunnerAction.Run, RunnerAction.FullJump, RunnerAction.ShortJump };

        private readonly RunnerMotor motor;
        private readonly float dt;
        private readonly int ticksPerDecision;

        /// <param name="ticksPerDecision">The solver may only act once every this many steps. A larger value
        /// means a clumsier player, so a course that passes leaves more room for human error.</param>
        public CourseSolver(RunnerMotor motor, float dt, int ticksPerDecision)
        {
            this.motor = motor;
            this.dt = dt;
            this.ticksPerDecision = ticksPerDecision;
        }

        /// <summary>Runs <paramref name="delayTicks"/> steps first, to shift the moments when it may act.</summary>
        public bool CanFinish(Course course, float speed, float endX, int delayTicks = 0)
        {
            RunnerState state = RunnerState.OnGround(0.5f);
            for (int i = 0; i < delayTicks; i++) motor.Step(ref state, default, speed, dt, course);
            return TryPlan(course, state, speed, endX, out _);
        }

        /// <summary>Finds the first action of a route that reaches <paramref name="endX"/> alive.</summary>
        public bool TryPlan(Course course, in RunnerState from, float speed, float endX, out RunnerAction first)
        {
            var dead = new HashSet<(int, int)>();
            foreach (RunnerAction action in Options)
            {
                first = action;
                if (Search(course, from, 0, action, speed, endX, dead)) return true;
            }
            first = RunnerAction.Run;
            return false;
        }

        private bool Search(Course course, RunnerState s, int tick, RunnerAction action, float speed, float endX, HashSet<(int, int)> dead)
        {
            int elapsed = 0;
            do
            {
                bool jump = action != RunnerAction.Run;
                bool held = action == RunnerAction.FullJump || (jump && elapsed < ShortHoldTicks);
                var input = new RunnerInput(jump && elapsed == 0, held);
                if ((motor.Step(ref s, input, speed, dt, course) & RunnerEvents.Crashed) != 0) return false;
                elapsed++;
                tick++;
            }
            while (!s.Grounded || tick % ticksPerDecision != 0);

            if (s.X >= endX) return true;

            // At constant speed the tick already fixes X, so tick and height identify the situation.
            var key = (tick, (int)(s.Y * 100f));
            if (dead.Contains(key)) return false;

            foreach (RunnerAction next in Options)
                if (Search(course, s, tick, next, speed, endX, dead)) return true;

            dead.Add(key);
            return false;
        }
    }
}
