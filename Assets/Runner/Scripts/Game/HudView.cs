using System;
using Runner.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Runner.Game
{
    /// <summary>Menu, score and result screens in UI Toolkit. Reports what the player asked for and decides nothing.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        private VisualElement root;
        private VisualElement safeArea;
        private VisualElement tapArea;
        private VisualElement hud;
        private VisualElement panel;
        private Label score;
        private Label crystals;
        private Label title;
        private Label result;
        private Label detail;
        private Button action;
        private Button sound;
        private RunPhase phase;
        private int shownScore = -1;
        private int shownCrystals = -1;
        private Rect appliedSafeArea;

        public event Action PlayClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action SoundClicked;
        public event Action TapStarted;
        public event Action TapEnded;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            safeArea = root.Q("safe-area");
            tapArea = root.Q("tap-area");
            hud = root.Q("hud");
            panel = root.Q("panel");
            score = root.Q<Label>("score");
            crystals = root.Q<Label>("crystals");
            title = root.Q<Label>("title");
            result = root.Q<Label>("result");
            detail = root.Q<Label>("detail");
            action = root.Q<Button>("action");
            sound = root.Q<Button>("sound");

            action.clicked += OnAction;
            sound.clicked += () => SoundClicked?.Invoke();
            root.Q<Button>("pause").clicked += () => PauseClicked?.Invoke();

            tapArea.RegisterCallback<PointerDownEvent>(e =>
            {
                tapArea.CapturePointer(e.pointerId);
                TapStarted?.Invoke();
            });
            tapArea.RegisterCallback<PointerUpEvent>(e =>
            {
                tapArea.ReleasePointer(e.pointerId);
                TapEnded?.Invoke();
            });
            tapArea.RegisterCallback<PointerCancelEvent>(_ => TapEnded?.Invoke());
        }

        private void Update()
        {
            if (Screen.safeArea != appliedSafeArea) ApplySafeArea();
        }

        public void ShowSound(bool muted) => sound.text = muted ? GameText.SoundOff : GameText.SoundOn;

        public void ShowProgress(RunSession session)
        {
            // Text is only rebuilt when the number changes, to avoid allocating every frame.
            if (session.Score != shownScore)
            {
                shownScore = session.Score;
                score.text = shownScore.ToString();
            }
            if (session.Crystals != shownCrystals)
            {
                shownCrystals = session.Crystals;
                crystals.text = shownCrystals.ToString();
            }
        }

        public void ShowPhase(RunSession session)
        {
            phase = session.Phase;
            bool running = phase == RunPhase.Running;
            hud.style.display = phase == RunPhase.Ready ? DisplayStyle.None : DisplayStyle.Flex;
            panel.style.display = running ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q("pause").style.visibility = running ? Visibility.Visible : Visibility.Hidden;

            switch (phase)
            {
                case RunPhase.Ready:
                    Fill(Application.productName, GameText.Hint, session.Best > 0 ? GameText.Best(session.Best) : "", GameText.Play);
                    break;
                case RunPhase.Paused:
                    Fill(GameText.Paused, "", "", GameText.Resume);
                    break;
                case RunPhase.Over:
                    Fill(session.IsNewBest ? GameText.NewBest : GameText.Over, session.Score.ToString(),
                        GameText.Summary((int)session.Distance, session.Crystals) + "\n" + GameText.Best(session.Best), GameText.PlayAgain);
                    break;
            }
            result.EnableInClassList("big-number", phase == RunPhase.Over);
        }

        private void Fill(string heading, string main, string extra, string button)
        {
            title.text = heading;
            result.text = main;
            detail.text = extra;
            action.text = button;
            result.style.display = main.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            detail.style.display = extra.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnAction()
        {
            if (phase == RunPhase.Paused) ResumeClicked?.Invoke();
            else PlayClicked?.Invoke();
        }

        private void ApplySafeArea()
        {
            if (root.panel == null || Screen.width == 0) return;
            appliedSafeArea = Screen.safeArea;
            safeArea.style.left = Length.Percent(100f * appliedSafeArea.xMin / Screen.width);
            safeArea.style.right = Length.Percent(100f * (1f - appliedSafeArea.xMax / Screen.width));
            safeArea.style.top = Length.Percent(100f * (1f - appliedSafeArea.yMax / Screen.height));
            safeArea.style.bottom = Length.Percent(100f * appliedSafeArea.yMin / Screen.height);
        }
    }
}
