using System;
using System.Collections.Generic;
using Runner.Core;
using UnityEngine;

namespace Runner.Game
{
    /// <summary>Wires the rules to the scene: steps the motor at a fixed rate and passes the result to the views.</summary>
    public sealed class GameController : MonoBehaviour
    {
        private const float StartX = 8f;

        [SerializeField] private GameConfig config;
        [SerializeField] private JumpInput input;
        [SerializeField] private TrackView track;
        [SerializeField] private PlayerView player;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private HudView hud;
        [SerializeField] private SfxPlayer sfx;
        [SerializeField] private ParticleSystem crystalBurst;

        private readonly Course course = new Course();
        private readonly List<int> collected = new List<int>(8);
        private RunnerMotor motor;
        private ChunkPicker picker;
        private RunnerState previous;
        private RunnerState current;

        public RunSession Session { get; private set; }
        public Course Course => course;
        public RunnerMotor Motor => motor;
        public RunnerState State => current;
        public JumpInput Input => input;
        public float Speed => config.Speed.Evaluate(Session.Distance);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            motor = new RunnerMotor(config.Jump);
            Session = new RunSession(new PlayerPrefsBestScoreStore());
        }

        private void Start()
        {
            Session.PhaseChanged += _ => hud.ShowPhase(Session);
            hud.PlayClicked += StartRun;
            hud.PauseClicked += Session.Pause;
            hud.ResumeClicked += Session.Resume;
            hud.TapStarted += input.Press;
            hud.TapEnded += input.Release;
            hud.SoundClicked += ToggleSound;
            input.ConfirmPressed += OnConfirm;
            input.BackPressed += OnBack;

            hud.ShowSound(sfx.Muted);
            ResetCourse(Environment.TickCount);
            hud.ShowPhase(Session);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Session?.Pause();
        }

        private void FixedUpdate()
        {
            if (Session.Phase != RunPhase.Running) return;

            previous = current;
            bool pressed = input.ConsumePress();
            // A tap that began and ended between two steps still counts as held during the step it starts.
            var step = new RunnerInput(pressed, input.Held || pressed);
            RunnerEvents events = motor.Step(ref current, step, Speed, Time.fixedDeltaTime, course);

            Session.Advance(current.X - StartX);
            Collect();
            ExtendTrack();
            player.OnEvents(events);
            sfx.OnEvents(events);

            if ((events & RunnerEvents.Crashed) != 0)
            {
                cameraRig.Shake(0.28f);
                Session.Finish();
            }
        }

        private void Update()
        {
            // The rules run at a fixed rate. Drawing between two steps keeps motion smooth on 90 and 120 Hz screens.
            float t = Session.Phase == RunPhase.Running
                ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime)
                : 1f;
            var position = new Vector2(Mathf.Lerp(previous.X, current.X, t), Mathf.Lerp(previous.Y, current.Y, t));

            player.Render(position, current, Session.Phase, Time.deltaTime);
            cameraRig.Follow(position.x, Time.deltaTime);
            track.Animate(Time.time);
            hud.ShowProgress(Session);
        }

        public void StartRun() => StartRun(Environment.TickCount);

        /// <summary>The same seed always builds the same track.</summary>
        public void StartRun(int seed)
        {
            if (Session.Phase == RunPhase.Over) ResetCourse(seed);
            else if (Session.Phase == RunPhase.Ready) picker = new ChunkPicker(config.Chunks, seed);
            input.Clear();
            Session.Start();
        }

        private void ResetCourse(int seed)
        {
            picker = new ChunkPicker(config.Chunks, seed);
            course.Clear();
            track.Clear();
            previous = current = RunnerState.OnGround(StartX);
            player.ResetPose();
            Append(config.Intro);
        }

        private void ExtendTrack()
        {
            while (course.EndX < current.X + config.SpawnAhead) Append(picker.Next(Speed));
            course.RemoveBefore(current.X - config.KeepBehind);
            track.RemoveBefore(current.X - config.KeepBehind);
        }

        private void Append(ChunkLayout chunk)
        {
            float origin = course.EndX;
            int firstCrystal = course.Append(chunk);
            track.Add(chunk, origin, firstCrystal);
        }

        private void Collect()
        {
            course.Collect(RunnerMotor.BodyOf(current), collected);
            if (collected.Count == 0) return;

            foreach (int id in collected)
            {
                crystalBurst.transform.position = track.HideCrystal(id);
                crystalBurst.Emit(7);
            }
            Session.AddCrystals(collected.Count);
            sfx.PlayCrystal();
        }

        private void OnConfirm()
        {
            if (Session.Phase == RunPhase.Ready || Session.Phase == RunPhase.Over) StartRun();
            else if (Session.Phase == RunPhase.Paused) Session.Resume();
        }

        private void OnBack()
        {
            if (Session.Phase == RunPhase.Running) Session.Pause();
            else if (Session.Phase == RunPhase.Paused) Session.Resume();
            else Application.Quit();
        }

        private void ToggleSound()
        {
            sfx.Muted = !sfx.Muted;
            hud.ShowSound(sfx.Muted);
        }
    }
}
