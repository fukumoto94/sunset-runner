using Runner.Core;
using UnityEngine;

namespace Runner.Game
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxPlayer : MonoBehaviour
    {
        private const string MuteKey = "muted";

        [SerializeField] private AudioClip jump;
        [SerializeField] private AudioClip land;
        [SerializeField] private AudioClip crystal;
        [SerializeField] private AudioClip crash;

        private AudioSource source;

        public bool Muted
        {
            get => source.mute;
            set
            {
                source.mute = value;
                PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
            }
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.mute = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        }

        public void OnEvents(RunnerEvents events)
        {
            if ((events & RunnerEvents.Crashed) != 0) source.PlayOneShot(crash);
            else if ((events & RunnerEvents.Jumped) != 0) source.PlayOneShot(jump);
            else if ((events & RunnerEvents.Landed) != 0) source.PlayOneShot(land, 0.6f);
        }

        public void PlayCrystal() => source.PlayOneShot(crystal);
    }
}
