using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>
    /// Props shown around a building while it is being upgraded (visual only). The real set lives next to the licensed
    /// Fab assets (Assets/_Game/Art/Fab/Construction/Resources, not in git) and is built by
    /// Tools > DEADZONE > Fab > Build Construction Dressing Set. Without it no dressing is shown.
    /// </summary>
    [CreateAssetMenu(menuName = "DEADZONE/Construction Dressing Set", fileName = "ConstructionDressing")]
    public sealed class ConstructionDressingSet : ScriptableObject
    {
        [Tooltip("Barriers, fences and cones placed on the inner ring, aligned with the footprint edge.")]
        public GameObject[] perimeterProps = new GameObject[0];

        [Tooltip("Pallets, bags, crates and machines placed on the outer ring.")]
        public GameObject[] materialProps = new GameObject[0];

        [Min(0)] public int perimeterCount = 6;
        [Min(0)] public int materialCount = 5;
        [Min(0.2f)] public float margin = 0.8f;
        [Tooltip("Uniform scale for every prop (Fab props are authored in real-world metres).")]
        [Min(0.01f)] public float propScale = 1f;
    }
}
