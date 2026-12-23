using UnityEngine;

namespace Runner.Game
{
    /// <summary>Keeps the runner on the left and the same view of the track ahead on any screen shape.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private float minHeight = 8f;
        [SerializeField] private float minWidth = 15f;
        [SerializeField] private float groundMargin = 1.7f;
        [SerializeField, Range(0f, 0.5f)] private float playerScreenX = 0.25f;
        [SerializeField] private SpriteRenderer sky;
        [SerializeField] private ParallaxLayer[] layers;

        private Camera view;
        private float shake;

        private void Awake() => view = GetComponent<Camera>();

        public void Shake(float amount) => shake = amount;

        public void Follow(float playerX, float deltaTime)
        {
            float size = Mathf.Max(minHeight, minWidth / view.aspect) * 0.5f;
            float halfWidth = size * view.aspect;
            view.orthographicSize = size;

            shake = Mathf.MoveTowards(shake, 0f, deltaTime * 0.9f);
            Vector2 jitter = shake > 0f ? Random.insideUnitCircle * shake : Vector2.zero;

            float x = playerX + halfWidth * (1f - 2f * playerScreenX);
            transform.position = new Vector3(x + jitter.x, size - groundMargin + jitter.y, -10f);

            Vector2 skySize = sky.sprite.bounds.size;
            sky.transform.localScale = new Vector3((halfWidth * 2f + 1f) / skySize.x, (size * 2f + 1f) / skySize.y, 1f);
            foreach (ParallaxLayer layer in layers) layer.Follow(x);
        }
    }
}
