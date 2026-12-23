using System;
using System.Collections.Generic;

namespace Runner.Core
{
    [Serializable]
    public struct GapSpec
    {
        public float X;
        public float Width;
    }

    [Serializable]
    public struct BlockSpec
    {
        public float X;
        public float Width;
        public float Height;
    }

    [Serializable]
    public struct SpikeSpec
    {
        public float X;
        public int Count;
    }

    [Serializable]
    public struct CrystalSpec
    {
        public float X;
        public float Y;
    }

    /// <summary>One hand-made stretch of track. Pure data, so it can be edited, spawned and validated.</summary>
    [Serializable]
    public sealed class ChunkLayout
    {
        public const float GroundDepth = 6f;
        public const float SpikeWidth = 0.7f;
        public const float SpikeHeight = 0.75f;

        // Spikes hurt in a smaller area than they are drawn, so near misses favour the player.
        private const float SpikeForgiveness = 0.14f;

        public string Name = "Chunk";
        public float Length = 20f;

        /// <summary>The chunk only appears once the run is at least this fast.</summary>
        public float MinSpeed;

        public GapSpec[] Gaps = Array.Empty<GapSpec>();
        public BlockSpec[] Blocks = Array.Empty<BlockSpec>();
        public SpikeSpec[] Spikes = Array.Empty<SpikeSpec>();
        public CrystalSpec[] Crystals = Array.Empty<CrystalSpec>();

        /// <summary>Ground pieces left once the gaps are removed. Gaps must be sorted by X.</summary>
        public IEnumerable<Box> GroundPieces()
        {
            float x = 0f;
            foreach (GapSpec gap in Gaps)
            {
                if (gap.X > x) yield return new Box(x, -GroundDepth, gap.X, 0f);
                x = gap.X + gap.Width;
            }
            if (x < Length) yield return new Box(x, -GroundDepth, Length, 0f);
        }

        public static Box ToBox(in BlockSpec block) =>
            new Box(block.X, 0f, block.X + block.Width, block.Height);

        public static Box ToHazard(in SpikeSpec spike) =>
            new Box(spike.X + SpikeForgiveness, 0f,
                spike.X + spike.Count * SpikeWidth - SpikeForgiveness, SpikeHeight - SpikeForgiveness);
    }
}
