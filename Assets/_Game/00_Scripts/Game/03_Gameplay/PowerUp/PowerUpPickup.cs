using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// One pickup on the field. Pops out of the defeated enemy, drifts down with
/// the scroll, is pulled toward the active character when close and is
/// collected on touch (distance check, so no physics layer setup). Blinks
/// and disappears after its lifetime or once it leaves the bottom of the
/// screen. Built at runtime (procedural sprite + TMP badge), no prefab.
/// </summary>
public class PowerUpPickup : MonoBehaviour
{
    /// <summary>Raised when the player collects any pickup.</summary>
    public static event Action<PowerUpType> OnCollected;

    private static readonly List<PowerUpPickup> active = new List<PowerUpPickup>();
    public static int ActiveCount => active.Count;

    private static Sprite circleSprite;
    private static PlayAreaCameraFit playArea;

    private PowerUpType type;
    private PowerUpBuffs buffs;
    private CharacterSwitcher switcher;

    private float radius;
    private float lifetime;
    private float fallSpeed;
    private float magnetRadius;
    private float age;
    private Vector2 velocity;
    private bool collected;

    private Transform visual;
    private SpriteRenderer body;
    private SpriteRenderer glow;
    private TextMeshPro badge;
    private VfxRing ring;

    public PowerUpType Type => type;

    public static PowerUpPickup Spawn(PowerUpType type, Vector3 position, PowerUpBuffs buffs, CharacterSwitcher switcher,
        float radius, float lifetime, float fallSpeed, float magnetRadius)
    {
        var go = new GameObject($"PowerUp_{type}");
        go.transform.position = new Vector3(position.x, position.y, 0f);

        var pickup = go.AddComponent<PowerUpPickup>();
        pickup.type = type;
        pickup.buffs = buffs;
        pickup.switcher = switcher;
        pickup.radius = radius;
        pickup.lifetime = lifetime;
        pickup.fallSpeed = fallSpeed;
        pickup.magnetRadius = magnetRadius;

        // Pop up and sideways out of the wreck, then gravity takes over.
        pickup.velocity = new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(2.2f, 3.2f));
        pickup.Build();
        return pickup;
    }

    private void OnEnable() => active.Add(this);

    private void OnDisable() => active.Remove(this);

    // ---- visuals ----------------------------------------------------------

    private void Build()
    {
        Color color = PowerUpStyle.ColorOf(type);
        int layer = SkillVFX.SortingLayerId;

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        glow = NewCircle("Glow", visual, color.WithAlpha(0.35f), radius * 2.9f, layer, SkillVFX.SortingOrder - 3);
        body = NewCircle("Body", visual, new Color(0.06f, 0.08f, 0.12f, 0.95f), radius * 2f, layer, SkillVFX.SortingOrder - 2);
        NewCircle("Core", visual, color, radius * 1.62f, layer, SkillVFX.SortingOrder - 1);

        var textGo = new GameObject("Badge", typeof(RectTransform), typeof(TextMeshPro));
        textGo.transform.SetParent(visual, false);
        badge = textGo.GetComponent<TextMeshPro>();
        badge.font = SkillVFX.Font;
        badge.text = PowerUpStyle.BadgeOf(type);
        badge.fontSize = type == PowerUpType.Heal ? radius * 9f : radius * 4.6f;
        badge.alignment = TextAlignmentOptions.Center;
        badge.color = new Color(0.05f, 0.06f, 0.1f);
        badge.textWrappingMode = TextWrappingModes.NoWrap;
        badge.rectTransform.sizeDelta = new Vector2(radius * 2f, radius * 2f);
        badge.sortingLayerID = layer;
        badge.sortingOrder = SkillVFX.SortingOrder;

        ring = SkillVFX.Aura(transform, color, radius * 1.25f, 0.035f, -1f, 0.12f, 6, 1, 90f);
    }

    private static SpriteRenderer NewCircle(string name, Transform parent, Color color, float diameter, int layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CircleSprite;
        sr.color = color;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;

        if (SkillVFX.Material != null)
            sr.sharedMaterial = SkillVFX.Material;

        // CircleSprite is 1 world unit across.
        go.transform.localScale = Vector3.one * diameter;
        return sr;
    }

    /// <summary>A soft-edged white disc, 1 world unit across.</summary>
    private static Sprite CircleSprite
    {
        get
        {
            if (circleSprite != null)
                return circleSprite;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "PowerUpCircle (Runtime)",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / center;
                    byte a = (byte)(Mathf.Clamp01((1f - d) * 12f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            circleSprite.name = "PowerUpCircle (Runtime)";
            return circleSprite;
        }
    }

    // ---- movement / collection --------------------------------------------

    private void Update()
    {
        if (collected)
            return;

        float dt = Time.deltaTime;
        age += dt;

        if (age >= lifetime)
        {
            Despawn();
            return;
        }

        GameObject target = switcher != null ? switcher.ActiveCharacter : null;
        Vector2 pos = transform.position;

        if (target != null && age > 0.35f)
        {
            Vector2 to = (Vector2)target.transform.position - pos;
            float reach = radius + SkillVFX.GetVisualRadius(target.transform) * 0.5f;

            if (to.sqrMagnitude <= reach * reach)
            {
                Collect(target);
                return;
            }

            // Magnet: the closer, the stronger the pull.
            float distance = to.magnitude;
            if (distance < magnetRadius)
            {
                float pull = Mathf.Lerp(18f, 4f, distance / magnetRadius);
                velocity = Vector2.MoveTowards(velocity, to.normalized * 9f, pull * dt);
                transform.position = pos + velocity * dt;
                Animate();
                return;
            }
        }

        // Pop, then settle into a slow downward drift.
        velocity.x = Mathf.MoveTowards(velocity.x, 0f, 2.5f * dt);
        velocity.y = Mathf.MoveTowards(velocity.y, -fallSpeed, 6f * dt);
        transform.position = pos + velocity * dt;

        KeepInsideColumn();
        Animate();

        if (IsBelowScreen())
            Despawn();
    }

    private void Animate()
    {
        if (visual == null)
            return;

        float pulse = 1f + Mathf.Sin(age * 6f) * 0.06f;
        visual.localScale = Vector3.one * pulse;

        // Blink for the last 2.5 seconds.
        float remaining = lifetime - age;
        bool visible = remaining > 2.5f || Mathf.Repeat(age * (remaining < 1f ? 12f : 6f), 1f) < 0.6f;
        visual.gameObject.SetActive(visible);
    }

    private void KeepInsideColumn()
    {
        PlayAreaCameraFit fit = PlayArea;
        if (fit == null || fit.PlayArea.width <= 0f)
            return;

        Rect area = fit.PlayArea;
        Vector3 p = transform.position;
        float clamped = Mathf.Clamp(p.x, area.xMin + radius, area.xMax - radius);

        if (!Mathf.Approximately(clamped, p.x))
        {
            p.x = clamped;
            velocity.x = -velocity.x * 0.5f;
            transform.position = p;
        }
    }

    private static PlayAreaCameraFit PlayArea
    {
        get
        {
            if (playArea == null)
                playArea = FindFirstObjectByType<PlayAreaCameraFit>();
            return playArea;
        }
    }

    private bool IsBelowScreen()
    {
        PlayAreaCameraFit fit = PlayArea;
        if (fit != null && fit.PlayArea.height > 0f)
            return transform.position.y < fit.PlayArea.yMin - radius * 2f;

        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
            return false;

        return transform.position.y < cam.transform.position.y - cam.orthographicSize - radius * 2f;
    }

    private void Collect(GameObject target)
    {
        collected = true;

        Character character = target.GetComponent<Character>();
        Color color = PowerUpStyle.ColorOf(type);
        Vector3 at = target.transform.position;

        if (buffs != null)
            buffs.Apply(type, character);

        SkillVFX.Ring(at, color, 0.2f, 1.6f, 0.3f, 0.07f);
        SkillVFX.Sparks(transform.position, color, 10, 3f, 0.3f, 0.08f);
        SkillVFX.Text(at + Vector3.up * 1.2f, PowerUpStyle.CalloutOf(type), color, 4f, 0.9f, 0.9f);

        OnCollected?.Invoke(type);
        Despawn();
    }

    private void Despawn()
    {
        collected = true;

        if (ring != null)
            ring.Stop(0.1f);

        Destroy(gameObject);
    }

    /// <summary>Removes every pickup on the field (battle over).</summary>
    public static void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i] != null)
                active[i].Despawn();
    }
}
