using UnityEngine;

/// <summary>Pickups dropped by defeated enemies (see <see cref="PowerUpDropper"/>).</summary>
public enum PowerUpType
{
    AttackUp,
    DefenseUp,
    Heal,
}

public static class PowerUpStyle
{
    public static readonly Color Attack = new Color(1f, 0.36f, 0.32f);
    public static readonly Color Defense = new Color(0.35f, 0.62f, 1f);
    public static readonly Color Heal = new Color(0.42f, 1f, 0.54f);

    public static Color ColorOf(PowerUpType type) => type switch
    {
        PowerUpType.AttackUp => Attack,
        PowerUpType.DefenseUp => Defense,
        _ => Heal,
    };

    /// <summary>Short label drawn on the pickup.</summary>
    public static string BadgeOf(PowerUpType type) => type switch
    {
        PowerUpType.AttackUp => "ATK",
        PowerUpType.DefenseUp => "DEF",
        _ => "+",
    };

    /// <summary>Callout shown when collected.</summary>
    public static string CalloutOf(PowerUpType type) => type switch
    {
        PowerUpType.AttackUp => "ATK UP!",
        PowerUpType.DefenseUp => "DEF UP!",
        _ => "HEAL!",
    };
}
