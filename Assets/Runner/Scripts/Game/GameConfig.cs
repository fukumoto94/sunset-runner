using System.Collections.Generic;
using Runner.Core;
using UnityEngine;

namespace Runner.Game
{
    /// <summary>Everything a designer tunes, in one asset.</summary>
    [CreateAssetMenu(menuName = "Runner/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private JumpSettings jump = new JumpSettings();
        [SerializeField] private SpeedSettings speed = new SpeedSettings();
        [SerializeField, Min(5f)] private float spawnAhead = 28f;
        [SerializeField, Min(5f)] private float keepBehind = 12f;
        [SerializeField, Tooltip("Flat start, so the player has time to get going.")] private ChunkLayout intro = new ChunkLayout();
        [SerializeField] private List<ChunkLayout> chunks = new List<ChunkLayout>();

        public JumpSettings Jump => jump;
        public SpeedSettings Speed => speed;
        public float SpawnAhead => spawnAhead;
        public float KeepBehind => keepBehind;
        public ChunkLayout Intro => intro;
        public IReadOnlyList<ChunkLayout> Chunks => chunks;
    }
}
