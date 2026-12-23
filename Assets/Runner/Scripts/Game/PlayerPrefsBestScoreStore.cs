using Runner.Core;
using UnityEngine;

namespace Runner.Game
{
    public sealed class PlayerPrefsBestScoreStore : IBestScoreStore
    {
        private const string Key = "best-score";

        public int Load() => PlayerPrefs.GetInt(Key, 0);

        public void Save(int score)
        {
            PlayerPrefs.SetInt(Key, score);
            PlayerPrefs.Save();
        }
    }
}
