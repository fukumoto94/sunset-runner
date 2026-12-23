using System.Collections.Generic;
using Runner.Core;
using UnityEngine;

namespace Runner.EditorTools
{
    /// <summary>Starting set of chunks. After setup they live in the GameConfig asset and are edited there.</summary>
    public static class DefaultChunks
    {
        public static ChunkLayout Intro() => new ChunkLayout { Name = "Intro", Length = 24f };

        public static List<ChunkLayout> All() => new List<ChunkLayout>
        {
            new ChunkLayout { Name = "First spike", Length = 20f, Spikes = Spikes((9f, 1)), Crystals = Arc(9.35f, 5f, 2.6f) },
            new ChunkLayout { Name = "Small gap", Length = 20f, Gaps = Gaps((9f, 2.4f)), Crystals = Arc(10.2f, 5f, 2.8f) },
            new ChunkLayout { Name = "Ledge", Length = 24f, Blocks = Blocks((8f, 7f, 1.1f)), Crystals = Row(9.5f, 1.9f, 5) },
            new ChunkLayout { Name = "Two spikes", Length = 32f, Spikes = Spikes((8f, 1), (21f, 1)), Crystals = Row(12.5f, 0.7f, 5) },
            new ChunkLayout { Name = "Gap then spikes", Length = 34f, MinSpeed = 8f, Gaps = Gaps((8f, 3f)), Spikes = Spikes((22f, 2)), Crystals = Arc(22.7f, 5f, 2.9f) },
            new ChunkLayout { Name = "Stairs", Length = 34f, MinSpeed = 8f, Blocks = Blocks((8f, 7f, 1.1f), (15f, 7f, 2.1f)), Crystals = Row(16.5f, 2.9f, 5) },
            new ChunkLayout { Name = "Ledge over spikes", Length = 34f, MinSpeed = 9f, Blocks = Blocks((8f, 6f, 1.2f)), Spikes = Spikes((14f, 3)), Crystals = Arc(16f, 5f, 3.4f) },
            new ChunkLayout { Name = "Broken bridge", Length = 40f, MinSpeed = 9.5f, Gaps = Gaps((8f, 3f), (22f, 3f)), Crystals = Row(13f, 0.7f, 6) },
            new ChunkLayout { Name = "Spike rhythm", Length = 46f, MinSpeed = 10f, Spikes = Spikes((8f, 2), (20f, 2), (32f, 2)), Crystals = Arc(32.7f, 5f, 2.9f) },
            new ChunkLayout { Name = "Long jump", Length = 40f, MinSpeed = 10.5f, Gaps = Gaps((9f, 4.6f)), Spikes = Spikes((25f, 3)), Crystals = Arc(11.3f, 6f, 3f) },
        };

        private static GapSpec[] Gaps(params (float x, float width)[] items) =>
            System.Array.ConvertAll(items, i => new GapSpec { X = i.x, Width = i.width });

        private static BlockSpec[] Blocks(params (float x, float width, float height)[] items) =>
            System.Array.ConvertAll(items, i => new BlockSpec { X = i.x, Width = i.width, Height = i.height });

        private static SpikeSpec[] Spikes(params (float x, int count)[] items) =>
            System.Array.ConvertAll(items, i => new SpikeSpec { X = i.x, Count = i.count });

        private static CrystalSpec[] Row(float x, float y, int count)
        {
            var items = new CrystalSpec[count];
            for (int i = 0; i < count; i++) items[i] = new CrystalSpec { X = x + i, Y = y };
            return items;
        }

        /// <summary>Five crystals along the path of a jump, which hints at when to press.</summary>
        private static CrystalSpec[] Arc(float centreX, float width, float top)
        {
            var items = new CrystalSpec[5];
            for (int i = 0; i < items.Length; i++)
            {
                float t = i / 2f - 1f;
                items[i] = new CrystalSpec { X = centreX + t * width * 0.5f, Y = Mathf.Lerp(top, top - 1.4f, t * t) };
            }
            return items;
        }
    }
}
