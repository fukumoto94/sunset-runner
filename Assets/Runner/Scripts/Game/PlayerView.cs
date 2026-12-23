using Runner.Core;
using UnityEngine;

namespace Runner.Game
{
    /// <summary>Animates the runner in code from the motor's state. Purely visual: it never changes the run.</summary>
    public sealed class PlayerView : MonoBehaviour
    {
        [SerializeField] private Transform rig;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform cape;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private float strideLength = 2.6f;
        [SerializeField] private float legLift = 0.14f;

        private Vector3 leftRest;
        private Vector3 rightRest;
        private float squash;
        private float fallAngle;

        private void Awake()
        {
            leftRest = leftLeg.localPosition;
            rightRest = rightLeg.localPosition;
        }

        public void ResetPose()
        {
            squash = 0f;
            fallAngle = 0f;
            dust.Clear();
        }

        public void OnEvents(RunnerEvents events)
        {
            if ((events & RunnerEvents.Jumped) != 0) squash = -0.22f;
            if ((events & RunnerEvents.Landed) != 0) squash = 0.2f;
            if ((events & (RunnerEvents.Jumped | RunnerEvents.Landed)) != 0) dust.Emit(6);
            if ((events & RunnerEvents.Crashed) != 0) dust.Emit(18);
        }

        public void Render(Vector2 position, in RunnerState state, RunPhase phase, float deltaTime)
        {
            transform.position = position;

            squash = Mathf.Lerp(squash, 0f, 1f - Mathf.Exp(-14f * deltaTime));
            rig.localScale = new Vector3(1f + squash, 1f - squash, 1f);

            fallAngle = phase == RunPhase.Over ? Mathf.MoveTowards(fallAngle, 80f, 420f * deltaTime) : 0f;
            rig.localRotation = Quaternion.Euler(0f, 0f, fallAngle);

            bool striding = phase == RunPhase.Running && state.Grounded;
            float cycle = position.x / strideLength * Mathf.PI * 2f;
            float left = striding ? Mathf.Max(0f, Mathf.Sin(cycle)) : 0f;
            float right = striding ? Mathf.Max(0f, -Mathf.Sin(cycle)) : 0f;
            leftLeg.localPosition = leftRest + Vector3.up * (left * legLift);
            rightLeg.localPosition = rightRest + Vector3.up * (right * legLift);

            float flutter = phase == RunPhase.Running ? Mathf.Sin(cycle * 1.5f) * 5f : 0f;
            float lean = Mathf.Clamp(state.VelocityY * -2.4f, -32f, 32f);
            cape.localRotation = Quaternion.Slerp(cape.localRotation, Quaternion.Euler(0f, 0f, -lean + flutter),
                1f - Mathf.Exp(-16f * deltaTime));
        }
    }
}
