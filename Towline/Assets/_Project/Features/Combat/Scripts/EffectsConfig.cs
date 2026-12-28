using UnityEngine;

namespace Towline.Combat
{
    /// <summary>Turns all fighting effects up or down together. 1 is the strongest, original look.</summary>
    [CreateAssetMenu(menuName = "Towline/Effects Config")]
    public sealed class EffectsConfig : ScriptableObject
    {
        [Tooltip("Size of flashes, fireballs, smoke and rings.")]
        [Range(0.2f, 1.5f)] public float size = 0.68f;
        [Tooltip("How many particles each effect throws out.")]
        [Range(0.1f, 1.5f)] public float amount = 0.55f;
        [Tooltip("Strength of flashes and glows.")]
        [Range(0f, 1.5f)] public float brightness = 0.5f;
        [Tooltip("How solid smoke and dust are.")]
        [Range(0f, 1f)] public float smoke = 0.7f;
        [Tooltip("How far explosions shake the camera.")]
        [Range(0f, 1.5f)] public float shake = 0.4f;
    }
}
