using System;
using UnityEngine;

public sealed class HomeDriveBackground : MonoBehaviour
{
    [Serializable]
    private sealed class RoadStream
    {
        [Tooltip("Direct children are the moving items, ordered from far to near.")]
        [SerializeField] private RectTransform group;
        [Tooltip("X and Y are normalized positions on the boulevard artwork.")]
        [SerializeField] private Vector2 horizon;
        [SerializeField] private Vector2 foreground;
        [Tooltip("Width and height relative to the boulevard artwork.")]
        [SerializeField] private Vector2 farSize;
        [SerializeField] private Vector2 nearSize;
        [Range(0f, 0.98f)] [SerializeField] private float perspective;
        [Min(0.1f)] [SerializeField] private float travelSeconds;
        [Range(0f, 1f)] [SerializeField] private float phaseOffset;
        [SerializeField] private bool quadraticHeight;

        private RectTransform[] items;
        private float phase;

        public void Initialize()
        {
            items = new RectTransform[group.childCount];
            for (int i = 0; i < items.Length; i++)
                items[i] = group.GetChild(i) as RectTransform;
        }

        public void Advance(float delta)
        {
            phase = Mathf.Repeat(phase + delta / Mathf.Max(0.1f, travelSeconds), 1f);
            for (int i = 0; i < items.Length; i++)
            {
                RectTransform item = items[i];
                if (!item) continue;

                float u = Mathf.Repeat(phase + phaseOffset + (float)i / items.Length, 1f);
                float depth = u * (1f - perspective) / (1f - perspective * u);
                Vector2 position = Vector2.Lerp(horizon, foreground, depth);
                Vector2 size = Vector2.Lerp(farSize, nearSize, depth);
                if (quadraticHeight)
                    size.y = Mathf.Lerp(farSize.y, nearSize.y, depth * depth);

                // Keep authored offsets, pivot and scale available for art adjustments.
                item.anchorMin = position - Vector2.Scale(size, item.pivot);
                item.anchorMax = item.anchorMin + size;
            }
        }
    }

    [SerializeField] private RoadStream[] streams;
    [SerializeField] private RectTransform bus;
    [Tooltip("Horizontal sway and vertical bounce in Canvas units at the reference resolution.")]
    [SerializeField] private Vector2 busAmplitude = new Vector2(5.3f, 2.4f);
    [Min(0.1f)] [SerializeField] private float swaySeconds = 4f;
    [Min(0.1f)] [SerializeField] private float bounceSeconds = 1f;
    [Min(0f)] [SerializeField] private float speed = 1f;

    private Vector2 busOrigin;
    private float swayPhase;
    private float bouncePhase;

    private void Awake()
    {
        busOrigin = bus.anchoredPosition;
        foreach (RoadStream stream in streams)
            stream.Initialize();
    }

    private void Update()
    {
        float delta = Time.unscaledDeltaTime * speed;
        foreach (RoadStream stream in streams)
            stream.Advance(delta);

        swayPhase = Mathf.Repeat(swayPhase + delta / Mathf.Max(0.1f, swaySeconds), 1f);
        bouncePhase = Mathf.Repeat(bouncePhase + delta / Mathf.Max(0.1f, bounceSeconds), 1f);
        bus.anchoredPosition = busOrigin + new Vector2(
            Mathf.Sin(swayPhase * Mathf.PI * 2f) * busAmplitude.x,
            -Mathf.Sin(bouncePhase * Mathf.PI * 2f) * busAmplitude.y);
    }
}
