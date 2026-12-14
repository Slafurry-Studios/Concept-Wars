using UnityEngine;

/// <summary>
/// Sprites for UI built at runtime that are not loaded in every scene (RuntimeUIKit can only find
/// sprites that are already in memory). One asset lives at Resources/RuntimeUISkin.
/// </summary>
[CreateAssetMenu(fileName = "RuntimeUISkin", menuName = "Scriptable Objects/Runtime UI Skin")]
public class RuntimeUISkin : ScriptableObject
{
    public const string ResourcePath = "RuntimeUISkin";

    [Tooltip("Slider track, the same sprite as the player EXP bar background (Profile Bar_Sliders_1).")]
    [SerializeField] private Sprite sliderBackground;

    [Tooltip("Slider fill, the same sprite as the player EXP bar fill (Profile Bar_Sliders_0).")]
    [SerializeField] private Sprite sliderFill;

    public Sprite SliderBackground => sliderBackground;
    public Sprite SliderFill => sliderFill;

    private static RuntimeUISkin cached;

    /// <summary>The project skin, or null if the asset is missing.</summary>
    public static RuntimeUISkin Instance => cached != null ? cached : cached = Resources.Load<RuntimeUISkin>(ResourcePath);
}
