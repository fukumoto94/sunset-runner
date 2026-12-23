using System.Collections.Generic;
using Runner.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace Runner.Game
{
    /// <summary>Draws the course with pooled sprites. After the first seconds of a run nothing is instantiated.</summary>
    public sealed class TrackView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer groundPrefab;
        [SerializeField] private SpriteRenderer blockPrefab;
        [SerializeField] private SpriteRenderer spikePrefab;
        [SerializeField] private SpriteRenderer crystalPrefab;
        [SerializeField] private float crystalSway = 0.12f;

        private readonly Queue<ChunkView> active = new Queue<ChunkView>();
        private readonly Stack<ChunkView> spare = new Stack<ChunkView>();
        private readonly Dictionary<int, SpriteRenderer> crystals = new Dictionary<int, SpriteRenderer>();
        private ObjectPool<SpriteRenderer> grounds;
        private ObjectPool<SpriteRenderer> blocks;
        private ObjectPool<SpriteRenderer> spikes;
        private ObjectPool<SpriteRenderer> gems;

        private void Awake()
        {
            grounds = CreatePool(groundPrefab, 16);
            blocks = CreatePool(blockPrefab, 12);
            spikes = CreatePool(spikePrefab, 16);
            gems = CreatePool(crystalPrefab, 48);
        }

        public void Add(ChunkLayout chunk, float originX, int firstCrystalId)
        {
            ChunkView view = spare.Count > 0 ? spare.Pop() : new ChunkView();
            view.EndX = originX + chunk.Length;
            view.FirstCrystalId = firstCrystalId;
            view.CrystalCount = chunk.Crystals.Length;

            foreach (Box ground in chunk.GroundPieces()) Place(view, grounds, ground.Offset(originX));
            foreach (BlockSpec block in chunk.Blocks) Place(view, blocks, ChunkLayout.ToBox(block).Offset(originX));
            foreach (SpikeSpec spike in chunk.Spikes)
            {
                float x = originX + spike.X;
                Place(view, spikes, new Box(x, 0f, x + spike.Count * ChunkLayout.SpikeWidth, ChunkLayout.SpikeHeight));
            }
            for (int i = 0; i < chunk.Crystals.Length; i++)
            {
                SpriteRenderer gem = view.Take(gems);
                gem.transform.localPosition = new Vector3(originX + chunk.Crystals[i].X, chunk.Crystals[i].Y);
                crystals.Add(firstCrystalId + i, gem);
            }
            active.Enqueue(view);
        }

        public void RemoveBefore(float x)
        {
            while (active.Count > 0 && active.Peek().EndX < x) Recycle(active.Dequeue());
        }

        public void Clear()
        {
            while (active.Count > 0) Recycle(active.Dequeue());
        }

        /// <summary>Hides a collected crystal and returns where it was. It goes back to the pool with its chunk.</summary>
        public Vector3 HideCrystal(int id)
        {
            SpriteRenderer gem = crystals[id];
            crystals.Remove(id);
            gem.gameObject.SetActive(false);
            return gem.transform.position;
        }

        public void Animate(float time)
        {
            foreach (KeyValuePair<int, SpriteRenderer> pair in crystals)
            {
                float wave = Mathf.Sin(time * 4f + pair.Key * 0.7f);
                pair.Value.transform.localScale = new Vector3(1f - crystalSway * (1f + wave), 1f, 1f);
            }
        }

        private static void Place(ChunkView view, ObjectPool<SpriteRenderer> pool, in Box box)
        {
            SpriteRenderer piece = view.Take(pool);
            piece.size = new Vector2(box.Width, box.Height);
            piece.transform.localPosition = new Vector3((box.MinX + box.MaxX) * 0.5f, (box.MinY + box.MaxY) * 0.5f);
        }

        private void Recycle(ChunkView view)
        {
            for (int i = 0; i < view.CrystalCount; i++) crystals.Remove(view.FirstCrystalId + i);
            view.ReleaseAll();
            spare.Push(view);
        }

        private ObjectPool<SpriteRenderer> CreatePool(SpriteRenderer prefab, int prewarm)
        {
            var pool = new ObjectPool<SpriteRenderer>(
                () => Instantiate(prefab, transform),
                piece => piece.gameObject.SetActive(true),
                piece => piece.gameObject.SetActive(false),
                piece => { if (piece != null) Destroy(piece.gameObject); },
                collectionCheck: false, defaultCapacity: prewarm);

            var warm = new SpriteRenderer[prewarm];
            for (int i = 0; i < prewarm; i++) warm[i] = pool.Get();
            foreach (SpriteRenderer piece in warm) pool.Release(piece);
            return pool;
        }

        private sealed class ChunkView
        {
            private readonly List<(ObjectPool<SpriteRenderer> pool, SpriteRenderer piece)> pieces =
                new List<(ObjectPool<SpriteRenderer>, SpriteRenderer)>(24);

            public float EndX;
            public int FirstCrystalId;
            public int CrystalCount;

            public SpriteRenderer Take(ObjectPool<SpriteRenderer> pool)
            {
                SpriteRenderer piece = pool.Get();
                pieces.Add((pool, piece));
                return piece;
            }

            public void ReleaseAll()
            {
                foreach ((ObjectPool<SpriteRenderer> pool, SpriteRenderer piece) in pieces) pool.Release(piece);
                pieces.Clear();
            }
        }
    }
}
