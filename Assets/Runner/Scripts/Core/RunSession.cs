using System;

namespace Runner.Core
{
    public enum RunPhase
    {
        Ready,
        Running,
        Paused,
        Over
    }

    public interface IBestScoreStore
    {
        int Load();
        void Save(int score);
    }

    /// <summary>Rules of a run: phases, score and best score. Knows nothing about scenes or UI.</summary>
    public sealed class RunSession
    {
        public const int PointsPerCrystal = 10;

        private readonly IBestScoreStore store;

        public RunSession(IBestScoreStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            Best = store.Load();
        }

        public event Action<RunPhase> PhaseChanged;

        public RunPhase Phase { get; private set; } = RunPhase.Ready;
        public float Distance { get; private set; }
        public int Crystals { get; private set; }
        public int Best { get; private set; }
        public bool IsNewBest { get; private set; }
        public int Score => (int)Distance + Crystals * PointsPerCrystal;

        public void Start()
        {
            if (Phase == RunPhase.Running || Phase == RunPhase.Paused) return;
            Distance = 0f;
            Crystals = 0;
            IsNewBest = false;
            Change(RunPhase.Running);
        }

        public void Pause()
        {
            if (Phase == RunPhase.Running) Change(RunPhase.Paused);
        }

        public void Resume()
        {
            if (Phase == RunPhase.Paused) Change(RunPhase.Running);
        }

        public void Advance(float distance)
        {
            if (Phase == RunPhase.Running) Distance = Math.Max(Distance, distance);
        }

        public void AddCrystals(int count)
        {
            if (Phase == RunPhase.Running) Crystals += count;
        }

        public void Finish()
        {
            if (Phase != RunPhase.Running) return;
            if (Score > Best)
            {
                Best = Score;
                IsNewBest = true;
                store.Save(Best);
            }
            Change(RunPhase.Over);
        }

        private void Change(RunPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
