namespace Runner.Core
{
    /// <summary>Axis-aligned box in world units. Touching edges do not count as an overlap.</summary>
    public readonly struct Box
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;

        public Box(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        public float Width => MaxX - MinX;
        public float Height => MaxY - MinY;

        public bool Overlaps(in Box other) =>
            MinX < other.MaxX && MaxX > other.MinX && MinY < other.MaxY && MaxY > other.MinY;

        public bool OverlapsX(in Box other) => MinX < other.MaxX && MaxX > other.MinX;

        public Box Offset(float x) => new Box(MinX + x, MinY, MaxX + x, MaxY);
    }
}
