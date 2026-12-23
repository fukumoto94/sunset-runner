using UnityEngine;

namespace Runner.Game
{
    /// <summary>Tiled background that repeats without a seam. 0 stays with the camera, 1 moves with the track.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float speed = 0.3f;

        private float tileWidth;

        private void Awake()
        {
            var sprite = GetComponent<SpriteRenderer>();
            tileWidth = sprite.sprite.bounds.size.x;
            sprite.size = new Vector2(tileWidth * 3f, sprite.size.y);
        }

        public void Follow(float cameraX)
        {
            Vector3 position = transform.position;
            position.x = cameraX - Mathf.Repeat(cameraX * speed, tileWidth);
            transform.position = position;
        }
    }
}
