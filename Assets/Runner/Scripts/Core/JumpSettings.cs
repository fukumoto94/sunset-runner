using System;

namespace Runner.Core
{
    /// <summary>
    /// Jump described by what the designer sees (height and time) instead of by gravity and force.
    /// </summary>
    [Serializable]
    public sealed class JumpSettings
    {
        /// <summary>Height of a fully held jump, in units.</summary>
        public float Height = 2.5f;

        /// <summary>Seconds from the ground to the top of the jump.</summary>
        public float TimeToApex = 0.36f;

        /// <summary>Gravity multiplier on the way down. Above 1 makes the fall snappier.</summary>
        public float FallMultiplier = 1.35f;

        /// <summary>Share of the upward speed kept when the finger lifts early.</summary>
        public float ReleaseCut = 0.45f;

        /// <summary>Seconds after leaving an edge in which a jump still works.</summary>
        public float CoyoteTime = 0.08f;

        /// <summary>Seconds a press made before landing is remembered.</summary>
        public float BufferTime = 0.12f;

        public float Gravity => 2f * Height / (TimeToApex * TimeToApex);
        public float LaunchSpeed => 2f * Height / TimeToApex;
    }
}
