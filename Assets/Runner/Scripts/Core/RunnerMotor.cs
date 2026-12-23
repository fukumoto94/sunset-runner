using System;

namespace Runner.Core
{
    [Flags]
    public enum RunnerEvents
    {
        None = 0,
        Jumped = 1,
        Landed = 2,
        Crashed = 4
    }

    public readonly struct RunnerInput
    {
        public readonly bool Pressed;
        public readonly bool Held;

        public RunnerInput(bool pressed, bool held)
        {
            Pressed = pressed;
            Held = held;
        }
    }

    /// <summary>Everything the motor needs between steps. A struct, so simulating "what if" is just a copy.</summary>
    public struct RunnerState
    {
        public float X;
        public float Y;
        public float VelocityY;
        public bool Grounded;
        public bool CanCutJump;
        public float CoyoteLeft;
        public float BufferLeft;

        public static RunnerState OnGround(float x) => new RunnerState { X = x, Grounded = true };
    }

    /// <summary>
    /// Runner movement with its own collision against the course. It does not use Physics2D, so the same
    /// input always gives the same run, in the game, in the tests and in the chunk validator.
    /// </summary>
    public sealed class RunnerMotor
    {
        public const float HalfWidth = 0.32f;
        public const float BodyHeight = 1.15f;

        private const float KillY = -2.5f;
        private const float StepTolerance = 0.18f;
        private const float Epsilon = 0.001f;

        private readonly JumpSettings jump;

        public RunnerMotor(JumpSettings jump) => this.jump = jump ?? throw new ArgumentNullException(nameof(jump));

        public static Box BodyOf(in RunnerState s) =>
            new Box(s.X - HalfWidth, s.Y, s.X + HalfWidth, s.Y + BodyHeight);

        public RunnerEvents Step(ref RunnerState s, in RunnerInput input, float speed, float dt, Course course)
        {
            RunnerEvents events = RunnerEvents.None;

            s.BufferLeft = input.Pressed ? jump.BufferTime : Math.Max(0f, s.BufferLeft - dt);
            s.CoyoteLeft = s.Grounded ? jump.CoyoteTime : Math.Max(0f, s.CoyoteLeft - dt);

            if (s.BufferLeft > 0f && s.CoyoteLeft > 0f && s.VelocityY <= 0f)
            {
                s.VelocityY = jump.LaunchSpeed;
                s.Grounded = false;
                s.CanCutJump = true;
                s.BufferLeft = 0f;
                s.CoyoteLeft = 0f;
                events |= RunnerEvents.Jumped;
            }

            if (s.CanCutJump && !input.Held && s.VelocityY > 0f)
            {
                s.VelocityY *= jump.ReleaseCut;
                s.CanCutJump = false;
            }

            s.X += speed * dt;
            if (HitsWall(ref s, course)) return events | RunnerEvents.Crashed;

            if (s.Grounded && !HasSupport(s, course)) s.Grounded = false;
            if (!s.Grounded && Fall(ref s, dt, course)) events |= RunnerEvents.Landed;

            if (s.Y < KillY || TouchesHazard(s, course)) events |= RunnerEvents.Crashed;
            return events;
        }

        private static bool HitsWall(ref RunnerState s, Course course)
        {
            Box body = BodyOf(s);
            for (int i = 0; i < course.Solids.Count; i++)
            {
                Box solid = course.Solids[i];
                if (!body.Overlaps(solid)) continue;

                // Clipping the very top of an edge while falling climbs it instead of ending the run.
                if (s.VelocityY <= 0f && solid.MaxY - s.Y <= StepTolerance)
                {
                    s.Y = solid.MaxY;
                    body = BodyOf(s);
                    continue;
                }
                return true;
            }
            return false;
        }

        private static bool HasSupport(in RunnerState s, Course course)
        {
            Box body = BodyOf(s);
            for (int i = 0; i < course.Solids.Count; i++)
            {
                Box solid = course.Solids[i];
                if (body.OverlapsX(solid) && Math.Abs(solid.MaxY - s.Y) < Epsilon) return true;
            }
            return false;
        }

        /// <summary>Moves vertically and returns true when the runner lands.</summary>
        private bool Fall(ref RunnerState s, float dt, Course course)
        {
            float gravity = s.VelocityY > 0f ? jump.Gravity : jump.Gravity * jump.FallMultiplier;
            float fromY = s.Y;
            s.Y += s.VelocityY * dt - 0.5f * gravity * dt * dt;
            s.VelocityY -= gravity * dt;
            if (s.Y > fromY) return false;

            Box body = BodyOf(s);
            float floor = float.NegativeInfinity;
            for (int i = 0; i < course.Solids.Count; i++)
            {
                Box solid = course.Solids[i];
                if (body.OverlapsX(solid) && solid.MaxY <= fromY + Epsilon && solid.MaxY >= s.Y)
                    floor = Math.Max(floor, solid.MaxY);
            }
            if (float.IsNegativeInfinity(floor)) return false;

            s.Y = floor;
            s.VelocityY = 0f;
            s.Grounded = true;
            s.CanCutJump = false;
            return true;
        }

        private static bool TouchesHazard(in RunnerState s, Course course)
        {
            Box body = BodyOf(s);
            for (int i = 0; i < course.Hazards.Count; i++)
                if (body.Overlaps(course.Hazards[i])) return true;
            return false;
        }
    }
}
