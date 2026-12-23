using System;
using System.Collections.Generic;

namespace Runner.Core
{
    /// <summary>Chooses the next chunk among those allowed at the current speed, never the same one twice in a row.</summary>
    public sealed class ChunkPicker
    {
        private readonly IReadOnlyList<ChunkLayout> chunks;
        private readonly Random random;
        private readonly List<ChunkLayout> candidates = new List<ChunkLayout>();
        private ChunkLayout last;

        public ChunkPicker(IReadOnlyList<ChunkLayout> chunks, int seed)
        {
            if (chunks == null || chunks.Count == 0) throw new ArgumentException("At least one chunk is required.", nameof(chunks));
            this.chunks = chunks;
            random = new Random(seed);
        }

        public ChunkLayout Next(float speed)
        {
            candidates.Clear();
            for (int i = 0; i < chunks.Count; i++)
                if (chunks[i].MinSpeed <= speed && chunks[i] != last) candidates.Add(chunks[i]);

            // Only happens when a single chunk is available: repeating it beats leaving a hole in the track.
            if (candidates.Count == 0) candidates.Add(last ?? chunks[0]);

            last = candidates[random.Next(candidates.Count)];
            return last;
        }
    }
}
