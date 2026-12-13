using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

/// <summary>
/// Nền động của Menu chính: bầu trời đêm, sao nhấp nháy,
/// trăng máu có quầng sáng, thành phố đổ nát trôi chậm
/// (parallax), zombie và nhân vật đứng thở (Idle), sương đỏ
/// và tàn lửa bay lên.
///
/// Mọi phần tử được dựng sẵn trong prefab (Build), script này
/// chỉ chạy hoạt ảnh nên rất nhẹ.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboMenuBackground : MonoBehaviour
{
    [Serializable]
    private sealed class Actor
    {
        public Image image;
        public Sprite[] frames;

        [Min(0.1f)]
        public float framesPerSecond = 6f;

        public float timeOffset;
    }

    [Serializable]
    private sealed class Twinkle
    {
        public Graphic graphic;
        public float baseAlpha;
        public float speed;
        public float phase;
    }

    [Serializable]
    private sealed class Ember
    {
        public RectTransform rect;
        public float speed;
        public float sway;
        public float phase;
    }

    [Header("1. Thành phố trôi ngang")]

    [SerializeField] private RawImage skylineFar;
    [SerializeField] private RawImage skylineNear;

    [Tooltip("Tốc độ trôi của thành phố xa (vòng ảnh/giây).")]
    [SerializeField]
    private float farScrollSpeed = 0.004f;

    [Tooltip("Tốc độ trôi của thành phố gần (vòng ảnh/giây).")]
    [SerializeField]
    private float nearScrollSpeed = 0.009f;

    [Tooltip("Chiều rộng hiển thị một vòng ảnh thành phố (pixel UI).")]
    [SerializeField]
    [Min(100f)]
    private float skylineTileWidth = 1920f;

    [Header("2. Trăng")]

    [SerializeField] private RectTransform moon;
    [SerializeField] private Image moonGlow;

    [Tooltip("Biên độ trăng trôi lên xuống (pixel UI).")]
    [SerializeField]
    private float moonBob = 6f;

    [Header("3. Sương")]

    [SerializeField] private RectTransform[] fogLayers = new RectTransform[0];

    [Tooltip("Biên độ sương trôi ngang (pixel UI).")]
    [SerializeField]
    private float fogDrift = 120f;

    [Header("4. Nhân vật, sao, tàn lửa")]

    [SerializeField] private List<Actor> actors = new List<Actor>();
    [SerializeField] private List<Twinkle> stars = new List<Twinkle>();
    [SerializeField] private List<Ember> embers = new List<Ember>();

    [Tooltip("Chiều cao vùng tàn lửa bay lên (pixel UI).")]
    [SerializeField]
    private float emberHeight = 760f;

    private RectTransform rectTransform;
    private Vector2 moonBase;
    private Vector2[] fogBase = new Vector2[0];
    private float[] emberX = new float[0];

    private void Awake()
    {
        rectTransform = (RectTransform)transform;

        if (moon)
            moonBase = moon.anchoredPosition;

        fogBase = new Vector2[fogLayers.Length];

        for (int i = 0; i < fogLayers.Length; i++)
        {
            if (fogLayers[i])
                fogBase[i] = fogLayers[i].anchoredPosition;
        }

        emberX = new float[embers.Count];

        for (int i = 0; i < embers.Count; i++)
        {
            if (embers[i].rect)
                emberX[i] = embers[i].rect.anchoredPosition.x;
        }
    }

    private void Update()
    {
        // Menu dùng thời gian thực: không phụ thuộc timeScale.
        float t = Time.unscaledTime;

        ScrollSkyline(skylineFar, farScrollSpeed, t);
        ScrollSkyline(skylineNear, nearScrollSpeed, t);

        if (moon)
            moon.anchoredPosition = moonBase + new Vector2(0f, Mathf.Sin(t * 0.5f) * moonBob);

        if (moonGlow)
        {
            Color c = moonGlow.color;
            c.a = 0.55f + Mathf.Sin(t * 1.3f) * 0.12f;
            moonGlow.color = c;
        }

        for (int i = 0; i < fogLayers.Length; i++)
        {
            if (!fogLayers[i])
                continue;

            float dir = i % 2 == 0 ? 1f : -1f;

            fogLayers[i].anchoredPosition =
                fogBase[i] +
                new Vector2(Mathf.Sin(t * (0.07f + i * 0.03f)) * fogDrift * dir, 0f);
        }

        foreach (Actor actor in actors)
        {
            if (!actor.image || actor.frames == null || actor.frames.Length == 0)
                continue;

            int frame =
                (int)((t + actor.timeOffset) * actor.framesPerSecond) %
                actor.frames.Length;

            actor.image.sprite = actor.frames[frame];
        }

        foreach (Twinkle star in stars)
        {
            if (!star.graphic)
                continue;

            Color c = star.graphic.color;
            c.a = star.baseAlpha * (0.55f + 0.45f * Mathf.Sin(t * star.speed + star.phase));
            star.graphic.color = c;
        }

        UpdateEmbers(t);
    }

    private void ScrollSkyline(RawImage image, float speed, float t)
    {
        if (!image || !image.texture)
            return;

        float width = image.rectTransform.rect.width;

        // Màn hình rộng hơn: lặp ảnh thay vì kéo giãn.
        Rect uv = image.uvRect;
        uv.width = width / skylineTileWidth;
        uv.x = Mathf.Repeat(t * speed, 1f);
        image.uvRect = uv;
    }

    private void UpdateEmbers(float t)
    {
        float width = rectTransform ? rectTransform.rect.width : 1920f;

        for (int i = 0; i < embers.Count; i++)
        {
            Ember ember = embers[i];

            if (!ember.rect)
                continue;

            float progress = Mathf.Repeat(t * ember.speed + ember.phase, 1f);

            float x = Mathf.Repeat(
                emberX[i] + Mathf.Sin(t * 0.8f + ember.phase * 6f) * ember.sway,
                width
            );

            // Bám lưới 4 pixel để giữ cảm giác pixel art.
            ember.rect.anchoredPosition = new Vector2(
                Mathf.Round(x / 4f) * 4f,
                Mathf.Round(progress * emberHeight / 4f) * 4f
            );

            Graphic graphic = ember.rect.GetComponent<Graphic>();

            if (graphic)
            {
                Color c = graphic.color;
                c.a = Mathf.Sin(progress * Mathf.PI) * 0.9f;
                graphic.color = c;
            }
        }
    }

    // ==================================================
    // DỰNG PREFAB
    // ==================================================

    /// <summary>
    /// Dựng toàn bộ nền trong Canvas cha (phần tử đầu tiên,
    /// nằm sau mọi màn hình Menu).
    /// </summary>
    public static ZimboMenuBackground Build(
        ZimboMenuUIBuilder ui,
        RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;
        float px = Mathf.Max(1f, style.buttonPixelScale);

        GameObject root = new GameObject("Background", typeof(RectTransform));
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.SetParent(canvas, false);
        ZimboMenuUIBuilder.Stretch(rootRect);

        ZimboMenuBackground bg = root.AddComponent<ZimboMenuBackground>();
        Random random = new Random(1337);

        // ---- Bầu trời ----
        Image sky = ui.CreateFullScreenImage(rootRect, "Sky", style.menuBackgroundColor);
        sky.raycastTarget = false;

        if (style.skySprite)
        {
            sky.sprite = style.skySprite;
            sky.color = Color.white;
        }

        // ---- Sao (nửa trên màn hình) ----
        RectTransform starLayer = CreateLayer(rootRect, "Stars");

        for (int i = 0; i < 80; i++)
        {
            float x = (float)random.NextDouble();
            float y = 0.42f + (float)random.NextDouble() * 0.58f;
            float size = random.NextDouble() < 0.15 ? px * 2f : px;

            Image star = CreatePixel(starLayer, "Star", style.pixelSprite,
                new Color(0.95f, 0.9f, 0.85f, 1f));

            ZimboMenuUIBuilder.Place(
                star.rectTransform,
                new Vector2(x, y),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(size, size)
            );

            bg.stars.Add(new Twinkle
            {
                graphic = star,
                baseAlpha = 0.3f + (float)random.NextDouble() * 0.6f,
                speed = 0.6f + (float)random.NextDouble() * 2.2f,
                phase = (float)random.NextDouble() * 10f
            });
        }

        // ---- Trăng máu + quầng sáng ----
        Vector2 moonAnchor = new Vector2(0.5f, 1f);
        Vector2 moonPos = new Vector2(420f, -250f);

        if (style.glowSprite)
        {
            Image glow = CreatePixel(rootRect, "MoonGlow", style.glowSprite,
                new Color(1f, 0.32f, 0.26f, 0.55f));

            ZimboMenuUIBuilder.Place(glow.rectTransform, moonAnchor,
                new Vector2(0.5f, 0.5f), moonPos, new Vector2(560f, 560f));

            bg.moonGlow = glow;
        }

        if (style.moonSprite)
        {
            Image moon = CreatePixel(rootRect, "Moon", style.moonSprite, Color.white);

            ZimboMenuUIBuilder.Place(moon.rectTransform, moonAnchor,
                new Vector2(0.5f, 0.5f), moonPos,
                style.moonSprite.rect.size * px);

            bg.moon = moon.rectTransform;
        }

        // ---- Thành phố xa, gần ----
        float skylineHeight = 90f * px;

        bg.skylineFar = CreateSkyline(rootRect, "SkylineFar", style.skylineFar,
            40f, skylineHeight);

        bg.skylineNear = CreateSkyline(rootRect, "SkylineNear", style.skylineNear,
            0f, skylineHeight);

        bg.skylineTileWidth = (style.skylineFar ? style.skylineFar.width : 480f) * px;

        // ---- Zombie và nhân vật ----
        RectTransform actorLayer = CreateLayer(rootRect, "Actors");
        float actorScale = px * 1.5f;
        float ground = 40f;

        AddActor(bg, actorLayer, "ZombieAxe", style.zombieAxeIdleFrames,
            new Vector2(0.13f, 0f), ground, actorScale, new Color(0.55f, 0.4f, 0.42f, 1f), 0f);

        AddActor(bg, actorLayer, "Player", style.playerIdleFrames,
            new Vector2(0.27f, 0f), ground, actorScale, new Color(0.78f, 0.66f, 0.62f, 1f), 0.3f);

        AddActor(bg, actorLayer, "ZombieSmall", style.zombieSmallIdleFrames,
            new Vector2(0.755f, 0f), ground, actorScale, new Color(0.55f, 0.4f, 0.42f, 1f), 0.5f);

        AddActor(bg, actorLayer, "ZombieBig", style.zombieBigIdleFrames,
            new Vector2(0.855f, 0f), ground, actorScale, new Color(0.5f, 0.37f, 0.4f, 1f), 0.2f);

        AddActor(bg, actorLayer, "ZombieSmall2", style.zombieSmallIdleFrames,
            new Vector2(0.945f, 0f), ground, px * 1.25f, new Color(0.45f, 0.32f, 0.35f, 1f), 0.8f);

        // ---- Sương đỏ sát mặt đất ----
        List<RectTransform> fog = new List<RectTransform>();

        if (style.glowSprite)
        {
            for (int i = 0; i < 3; i++)
            {
                Image layer = CreatePixel(rootRect, "Fog" + i, style.glowSprite,
                    new Color(0.35f, 0.06f, 0.07f, 0.45f - i * 0.08f));

                ZimboMenuUIBuilder.Place(
                    layer.rectTransform,
                    new Vector2(0.2f + i * 0.3f, 0f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 30f + i * 30f),
                    new Vector2(1500f, 300f)
                );

                fog.Add(layer.rectTransform);
            }
        }

        bg.fogLayers = fog.ToArray();

        // ---- Tàn lửa ----
        RectTransform emberLayer = CreateLayer(rootRect, "Embers");

        for (int i = 0; i < 26; i++)
        {
            bool bright = random.NextDouble() < 0.4;

            Image ember = CreatePixel(emberLayer, "Ember", style.pixelSprite,
                bright ? new Color(1f, 0.6f, 0.3f, 0f) : new Color(0.85f, 0.25f, 0.2f, 0f));

            ZimboMenuUIBuilder.Place(
                ember.rectTransform,
                Vector2.zero,
                new Vector2(0.5f, 0.5f),
                new Vector2((float)random.NextDouble() * 1920f, 0f),
                new Vector2(px, px)
            );

            bg.embers.Add(new Ember
            {
                rect = ember.rectTransform,
                speed = 0.04f + (float)random.NextDouble() * 0.06f,
                sway = 10f + (float)random.NextDouble() * 30f,
                phase = (float)random.NextDouble()
            });
        }

        return bg;
    }

    private static RectTransform CreateLayer(RectTransform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        ZimboMenuUIBuilder.Stretch(rect);
        return rect;
    }

    private static Image CreatePixel(
        RectTransform parent,
        string name,
        Sprite sprite,
        Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;

        return image;
    }

    private static RawImage CreateSkyline(
        RectTransform parent,
        string name,
        Texture2D texture,
        float bottom,
        float height)
    {
        if (!texture)
            return null;

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, bottom);
        rect.sizeDelta = new Vector2(0f, height);

        RawImage image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;

        return image;
    }

    private static void AddActor(
        ZimboMenuBackground bg,
        RectTransform parent,
        string name,
        Sprite[] frames,
        Vector2 anchor,
        float ground,
        float scale,
        Color tint,
        float timeOffset)
    {
        if (frames == null || frames.Length == 0 || !frames[0])
            return;

        Image image = CreatePixel(parent, name, frames[0], tint);

        ZimboMenuUIBuilder.Place(
            image.rectTransform,
            anchor,
            new Vector2(0.5f, 0f),
            new Vector2(0f, ground),
            frames[0].rect.size * scale
        );

        bg.actors.Add(new Actor
        {
            image = image,
            frames = frames,
            framesPerSecond = 6f,
            timeOffset = timeOffset
        });
    }
}
