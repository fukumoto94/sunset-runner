using System.Collections;
using NUnit.Framework;
using Runner.Core;
using Runner.Core.Validation;
using Runner.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Runner.Tests
{
    public sealed class GameTests
    {
        private const string BestKey = "best-score";
        private int savedBest;
        private GameController game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savedBest = PlayerPrefs.GetInt(BestKey, 0);
            PlayerPrefs.DeleteKey(BestKey);
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            game = Object.FindFirstObjectByType<GameController>();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            PlayerPrefs.SetInt(BestKey, savedBest);
        }

        [UnityTest]
        public IEnumerator WithoutInput_TheRunEnds_AndCanRestart()
        {
            Assert.AreEqual(RunPhase.Ready, game.Session.Phase);
            Time.timeScale = 4f;
            Click("action");
            Assert.AreEqual(RunPhase.Running, game.Session.Phase);
            yield return WaitUntilOver(20f);
            Assert.AreEqual(RunPhase.Over, game.Session.Phase);
            Assert.Greater(game.Session.Best, 0);

            Click("action");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(RunPhase.Running, game.Session.Phase);
            Assert.Less(game.Session.Distance, 2f);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheRunner()
        {
            Click("action");
            yield return new WaitForSeconds(0.3f);
            Click("pause");
            float x = game.State.X;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RunPhase.Paused, game.Session.Phase);
            Assert.AreEqual(x, game.State.X);
            Click("action");
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(game.State.X, x);
        }

        /// <summary>A bot plays the real scene through several speeds, and the pools must stop growing.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator Bot_SurvivesALongRun_WithoutNewObjects()
        {
            var bot = new Bot(game);
            Transform track = Object.FindFirstObjectByType<TrackView>().transform;
            int prewarmed = track.childCount;
            Time.timeScale = 8f;
            game.StartRun(12345);
            while (game.Session.Phase == RunPhase.Running && game.Session.Distance < 1500f)
            {
                yield return new WaitForFixedUpdate();
                bot.Play();
            }
            Assert.AreEqual(RunPhase.Running, game.Session.Phase, $"The bot crashed at {game.Session.Distance:0} m.");
            Assert.Greater(game.Session.Crystals, 0);
            Assert.AreEqual(prewarmed, track.childCount, "The pools grew during the run.");
        }

        private IEnumerator WaitUntilOver(float seconds)
        {
            float limit = Time.time + seconds;
            while (game.Session.Phase != RunPhase.Over && Time.time < limit) yield return null;
        }

        private static void Click(string name)
        {
            var button = Object.FindFirstObjectByType<UIDocument>().rootVisualElement.Q<Button>(name);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }
    }

    /// <summary>Plans with the same solver that validates the chunks and presses the same input a player uses.</summary>
    public sealed class Bot
    {
        private const int ShortHoldTicks = 4;

        private readonly GameController game;
        private readonly CourseSolver solver;
        private int releaseIn;

        public Bot(GameController game)
        {
            this.game = game;
            solver = new CourseSolver(game.Motor, Time.fixedDeltaTime, 3);
        }

        public void Play()
        {
            if (releaseIn > 0 && --releaseIn == 0) game.Input.Release();
            if (!game.State.Grounded || game.Session.Phase != RunPhase.Running) return;

            game.Input.Release();
            float horizon = Mathf.Min(game.Course.EndX - 2f, game.State.X + 24f);
            solver.TryPlan(game.Course, game.State, game.Speed, horizon, out RunnerAction action);
            if (action == RunnerAction.Run) return;
            game.Input.Press();
            releaseIn = action == RunnerAction.ShortJump ? ShortHoldTicks : 0;
        }
    }
}
