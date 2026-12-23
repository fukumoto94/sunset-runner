using System;

namespace Runner.Core
{
    /// <summary>Running speed as a function of distance: rises fast at first, then levels off.</summary>
    [Serializable]
    public sealed class SpeedSettings
    {
        public float Start = 7f;
        public float Max = 13f;
        public float DistanceToMax = 900f;

        public float Evaluate(float distance)
        {
            float t = DistanceToMax <= 0f ? 1f : Math.Max(0f, Math.Min(1f, distance / DistanceToMax));
            return Start + (Max - Start) * (1f - (1f - t) * (1f - t));
        }
    }
}
