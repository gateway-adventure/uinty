using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders a lightweight snowfall effect inside a UI RectTransform using pooled Image flakes.
/// Flakes fall downward, sway horizontally and wrap back to the top when they leave the area.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UISnowfall : MonoBehaviour
{
    private const int FlakeTextureSize = 64;
    private const float FullCircleRadians = Mathf.PI * 2f;
    private const float WrapMargin = 20f;

    [Header("Amount")]
    [SerializeField, Range(1, 500)] private int flakeCount = 120;

    [Header("Size (canvas units)")]
    [SerializeField] private float minFlakeSize = 4f;
    [SerializeField] private float maxFlakeSize = 14f;

    [Header("Motion")]
    [SerializeField] private float minFallSpeed = 30f;
    [SerializeField] private float maxFallSpeed = 90f;
    [SerializeField] private float swayAmplitude = 25f;
    [SerializeField] private float swayFrequency = 0.6f;
    [SerializeField] private float windStrength = 8f;

    [Header("Look")]
    [SerializeField] private Color flakeColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float minOpacity = 0.35f;
    [SerializeField, Range(0f, 1f)] private float maxOpacity = 0.95f;

    private class Flake
    {
        public RectTransform rectTransform;
        public float baseX;
        public float y;
        public float fallSpeed;
        public float swayPhase;
        public float swayScale;
    }

    private readonly List<Flake> flakes = new List<Flake>();
    private RectTransform area;
    private Sprite flakeSprite;
    private Texture2D flakeTexture;

    private void Awake()
    {
        area = (RectTransform)transform;
        flakeSprite = CreateSoftCircleSprite();
        SpawnFlakes();
    }

    private void Update()
    {
        Rect rect = area.rect;
        float deltaTime = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;

        foreach (Flake flake in flakes)
        {
            flake.y -= flake.fallSpeed * deltaTime;
            flake.baseX += windStrength * flake.swayScale * deltaTime;

            if (flake.y < rect.yMin - WrapMargin)
            {
                flake.y = rect.yMax + WrapMargin;
                flake.baseX = Random.Range(rect.xMin, rect.xMax);
            }

            if (flake.baseX > rect.xMax + WrapMargin) flake.baseX = rect.xMin - WrapMargin;
            else if (flake.baseX < rect.xMin - WrapMargin) flake.baseX = rect.xMax + WrapMargin;

            float sway = Mathf.Sin(time * swayFrequency * FullCircleRadians + flake.swayPhase) * swayAmplitude * flake.swayScale;
            flake.rectTransform.anchoredPosition = new Vector2(flake.baseX + sway, flake.y);
        }
    }

    private void OnDestroy()
    {
        if (flakeSprite != null) Destroy(flakeSprite);
        if (flakeTexture != null) Destroy(flakeTexture);
    }

    /// <summary>Creates all flake Images at random positions within the area.</summary>
    private void SpawnFlakes()
    {
        Rect rect = area.rect;

        for (int i = 0; i < flakeCount; i++)
        {
            var flakeObject = new GameObject("Flake", typeof(RectTransform), typeof(Image));
            flakeObject.layer = gameObject.layer;

            var flakeRect = (RectTransform)flakeObject.transform;
            flakeRect.SetParent(area, false);
            flakeRect.anchorMin = flakeRect.anchorMax = new Vector2(0.5f, 0.5f);

            // Depth factor: small flakes are slower and dimmer, giving a parallax feel.
            float depth = Random.value;
            float size = Mathf.Lerp(minFlakeSize, maxFlakeSize, depth);
            flakeRect.sizeDelta = new Vector2(size, size);

            var image = flakeObject.GetComponent<Image>();
            image.sprite = flakeSprite;
            image.raycastTarget = false;
            Color color = flakeColor;
            color.a = Mathf.Lerp(minOpacity, maxOpacity, depth);
            image.color = color;

            flakes.Add(new Flake
            {
                rectTransform = flakeRect,
                baseX = Random.Range(rect.xMin, rect.xMax),
                y = Random.Range(rect.yMin, rect.yMax),
                fallSpeed = Mathf.Lerp(minFallSpeed, maxFallSpeed, depth),
                swayPhase = Random.Range(0f, FullCircleRadians),
                swayScale = Mathf.Lerp(0.5f, 1f, depth)
            });
        }
    }

    /// <summary>Generates a soft radial-gradient circle sprite used for every flake.</summary>
    private Sprite CreateSoftCircleSprite()
    {
        flakeTexture = new Texture2D(FlakeTextureSize, FlakeTextureSize, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float center = (FlakeTextureSize - 1) * 0.5f;
        var pixels = new Color32[FlakeTextureSize * FlakeTextureSize];

        for (int y = 0; y < FlakeTextureSize; y++)
        {
            for (int x = 0; x < FlakeTextureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha = alpha * alpha * (3f - 2f * alpha);
                pixels[y * FlakeTextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        flakeTexture.SetPixels32(pixels);
        flakeTexture.Apply();

        return Sprite.Create(flakeTexture, new Rect(0, 0, FlakeTextureSize, FlakeTextureSize), new Vector2(0.5f, 0.5f));
    }
}
