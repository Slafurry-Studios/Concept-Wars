using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies collected pickups to the party:
///   ATK Up  – whole party +ATK (fraction of each member's base ATK) for a while.
///   DEF Up  – whole party +DEF (armor) for a while.
///   Heal    – restores HP: a bigger share for the character on the field,
///             a smaller one for living benched teammates.
/// Picking up the same buff again refreshes its timer (no stacking).
/// Shows an aura on the active character and a small timer chip per buff.
/// Added by <see cref="PowerUpDropper"/>; every number is tunable here.
/// </summary>
public class PowerUpBuffs : MonoBehaviour
{
    [Header("ATK Up")]
    [SerializeField, Min(0f), Tooltip("+ATK as a fraction of base ATK (0.3 = +30%).")]
    private float attackBonus = 0.3f;

    [SerializeField, Min(0.5f)] private float attackDuration = 8f;

    [Header("DEF Up")]
    [SerializeField, Min(0f), Tooltip("+DEF as a fraction of base DEF (0.5 = +50%).")]
    private float defenseBonus = 0.5f;

    [SerializeField, Min(0f), Tooltip("Minimum +DEF, so low-DEF characters still feel it (armor: DEF / (DEF + 100)).")]
    private float defenseMinimum = 25f;

    [SerializeField, Min(0.5f)] private float defenseDuration = 8f;

    [Header("Heal")]
    [SerializeField, Range(0f, 1f), Tooltip("Share of max HP restored to the character on the field.")]
    private float healActive = 0.25f;

    [SerializeField, Range(0f, 1f), Tooltip("Share of max HP restored to living benched teammates.")]
    private float healBenched = 0.1f;

    private readonly object attackSource = new object();
    private readonly object defenseSource = new object();

    private float attackRemaining;
    private float defenseRemaining;

    private CharacterSwitcher switcher;
    private Transform auraTarget;
    private VfxRing attackAura;
    private VfxRing defenseAura;

    private GameObject hud;
    private TMP_Text attackChip;
    private TMP_Text defenseChip;

    public bool AttackActive => attackRemaining > 0f;
    public bool DefenseActive => defenseRemaining > 0f;

    private void Awake()
    {
        switcher = FindFirstObjectByType<CharacterSwitcher>();
    }

    public void Apply(PowerUpType type, Character collector)
    {
        switch (type)
        {
            case PowerUpType.AttackUp:
                attackRemaining = attackDuration;
                SyncModifiers();
                break;

            case PowerUpType.DefenseUp:
                defenseRemaining = defenseDuration;
                SyncModifiers();
                break;

            case PowerUpType.Heal:
                HealParty(collector);
                break;
        }

        RefreshVisuals();
    }

    private void HealParty(Character collector)
    {
        foreach (Character member in SkillTargets.Party)
        {
            if (member == null)
                continue;

            Health health = member.GetComponent<Health>();
            if (health == null || health.IsDead)
                continue;

            float share = member == collector ? healActive : healBenched;
            health.Heal(health.MaxHealth * share);
        }
    }

    private void Update()
    {
        bool hadAttack = AttackActive;
        bool hadDefense = DefenseActive;

        if (attackRemaining > 0f) attackRemaining = Mathf.Max(0f, attackRemaining - Time.deltaTime);
        if (defenseRemaining > 0f) defenseRemaining = Mathf.Max(0f, defenseRemaining - Time.deltaTime);

        // Expired, or a teammate joined mid-buff (story swaps): keep every member in step.
        if (hadAttack || hadDefense)
            SyncModifiers();

        RefreshVisuals();
    }

    private void SyncModifiers()
    {
        foreach (Character member in SkillTargets.Party)
        {
            if (member == null)
                continue;

            if (AttackActive)
                member.SetAttackModifier(attackSource, member.AttackPower * attackBonus);
            else if (member.HasModifiers(attackSource))
                member.RemoveModifiers(attackSource);

            if (DefenseActive)
                member.SetDefenseModifier(defenseSource, Mathf.Max(defenseMinimum, member.DefensePower * defenseBonus));
            else if (member.HasModifiers(defenseSource))
                member.RemoveModifiers(defenseSource);
        }
    }

    /// <summary>Ends both buffs now (battle over).</summary>
    public void ClearAll()
    {
        attackRemaining = 0f;
        defenseRemaining = 0f;
        SyncModifiers();
        RefreshVisuals();
    }

    private void OnDestroy()
    {
        attackRemaining = 0f;
        defenseRemaining = 0f;

        foreach (Character member in SkillTargets.Party)
        {
            if (member == null) continue;
            member.RemoveModifiers(attackSource);
            member.RemoveModifiers(defenseSource);
        }

        if (hud != null)
            Destroy(hud);
    }

    // ---- visuals ----------------------------------------------------------

    private void RefreshVisuals()
    {
        Transform target = switcher != null && switcher.ActiveCharacter != null ? switcher.ActiveCharacter.transform : null;

        if (target != auraTarget)
        {
            StopAura(ref attackAura);
            StopAura(ref defenseAura);
            auraTarget = target;
        }

        UpdateAura(ref attackAura, AttackActive, PowerUpStyle.Attack, 0.75f, 1, 120f);
        UpdateAura(ref defenseAura, DefenseActive, PowerUpStyle.Defense, 0.9f, 1, -60f);

        if (!AttackActive && !DefenseActive && hud == null)
            return;

        EnsureHud();
        SetChip(attackChip, AttackActive, "ATK UP", attackRemaining, PowerUpStyle.Attack);
        SetChip(defenseChip, DefenseActive, "DEF UP", defenseRemaining, PowerUpStyle.Defense);
    }

    private void UpdateAura(ref VfxRing aura, bool on, Color color, float radiusScale, int step, float spin)
    {
        if (!on || auraTarget == null)
        {
            StopAura(ref aura);
            return;
        }

        if (aura != null && aura.IsAlive)
            return;

        float radius = SkillVFX.GetVisualRadius(auraTarget) * radiusScale;
        aura = SkillVFX.Aura(auraTarget, color.WithAlpha(0.8f), Mathf.Max(0.5f, radius), 0.04f, -1f, 0.08f, 8, step, spin);
    }

    private static void StopAura(ref VfxRing aura)
    {
        if (aura != null && aura.IsAlive)
            aura.Stop(0.15f);

        aura = null;
    }

    private void EnsureHud()
    {
        if (hud != null)
            return;

        hud = RuntimeUIKit.NewOverlayCanvas("PowerUpBuffHUD", 40);
        hud.GetComponent<GraphicRaycaster>().enabled = false;

        TMP_FontAsset font = RuntimeUIKit.FindFont();
        attackChip = NewChip("AttackChip", font, -80f);
        defenseChip = NewChip("DefenseChip", font, 80f);
    }

    private TMP_Text NewChip(string name, TMP_FontAsset font, float x)
    {
        Image back = RuntimeUIKit.NewImage(name, hud.transform, new Color(0f, 0f, 0f, 0.55f), null);
        RectTransform rt = back.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(150f, 30f);
        rt.anchoredPosition = new Vector2(x, 28f);
        back.raycastTarget = false;

        TMP_Text text = RuntimeUIKit.NewText("Label", rt, font, "", 18f, Color.white, Vector2.zero, rt.sizeDelta);
        back.gameObject.SetActive(false);
        return text;
    }

    private static void SetChip(TMP_Text chip, bool on, string label, float remaining, Color color)
    {
        if (chip == null)
            return;

        GameObject back = chip.transform.parent.gameObject;
        if (back.activeSelf != on)
            back.SetActive(on);

        if (!on)
            return;

        chip.text = $"{label}  {Mathf.CeilToInt(remaining)}s";
        chip.color = remaining < 2f && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f ? Color.white : color;
    }
}
