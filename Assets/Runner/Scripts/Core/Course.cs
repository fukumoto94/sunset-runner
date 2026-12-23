using System.Collections.Generic;

namespace Runner.Core
{
    public readonly struct Crystal
    {
        public readonly int Id;
        public readonly float X;
        public readonly float Y;

        public Crystal(int id, float x, float y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    /// <summary>The stretch of world that exists right now: what is solid, what hurts, what can be collected.</summary>
    public sealed class Course
    {
        private const float CrystalHalfSize = 0.4f;

        private readonly List<Box> solids = new List<Box>(64);
        private readonly List<Box> hazards = new List<Box>(32);
        private readonly List<Crystal> crystals = new List<Crystal>(64);
        private int nextCrystalId;

        public IReadOnlyList<Box> Solids => solids;
        public IReadOnlyList<Box> Hazards => hazards;
        public IReadOnlyList<Crystal> Crystals => crystals;
        public float EndX { get; private set; }

        public void Clear()
        {
            solids.Clear();
            hazards.Clear();
            crystals.Clear();
            nextCrystalId = 0;
            EndX = 0f;
        }

        /// <summary>Adds the chunk at the end of the course and returns the id of its first crystal.</summary>
        public int Append(ChunkLayout chunk)
        {
            float origin = EndX;
            int firstCrystal = nextCrystalId;

            foreach (Box ground in chunk.GroundPieces()) solids.Add(ground.Offset(origin));
            foreach (BlockSpec block in chunk.Blocks) solids.Add(ChunkLayout.ToBox(block).Offset(origin));
            foreach (SpikeSpec spike in chunk.Spikes) hazards.Add(ChunkLayout.ToHazard(spike).Offset(origin));
            foreach (CrystalSpec crystal in chunk.Crystals)
                crystals.Add(new Crystal(nextCrystalId++, origin + crystal.X, crystal.Y));

            EndX += chunk.Length;
            return firstCrystal;
        }

        public void RemoveBefore(float x)
        {
            for (int i = solids.Count - 1; i >= 0; i--) if (solids[i].MaxX < x) solids.RemoveAt(i);
            for (int i = hazards.Count - 1; i >= 0; i--) if (hazards[i].MaxX < x) hazards.RemoveAt(i);
            for (int i = crystals.Count - 1; i >= 0; i--) if (crystals[i].X < x) crystals.RemoveAt(i);
        }

        /// <summary>Removes the crystals touched by the box and writes their ids to <paramref name="collected"/>.</summary>
        public void Collect(in Box body, List<int> collected)
        {
            collected.Clear();
            for (int i = crystals.Count - 1; i >= 0; i--)
            {
                Crystal c = crystals[i];
                var box = new Box(c.X - CrystalHalfSize, c.Y - CrystalHalfSize, c.X + CrystalHalfSize, c.Y + CrystalHalfSize);
                if (!body.Overlaps(box)) continue;
                collected.Add(c.Id);
                crystals.RemoveAt(i);
            }
        }
    }
}
