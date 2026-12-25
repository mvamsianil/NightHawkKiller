using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>The rainbow that all paint in the game comes from.</summary>
    public static class PopColors
    {
        public static readonly Color[] Rainbow =
        {
            new Color(1f, 0.33f, 0.4f), new Color(1f, 0.57f, 0.16f), new Color(1f, 0.83f, 0.2f),
            new Color(0.36f, 0.83f, 0.4f), new Color(0.22f, 0.68f, 1f), new Color(0.62f, 0.4f, 0.96f), new Color(1f, 0.42f, 0.74f)
        };

        public static Color Any() => Rainbow[Random.Range(0, Rainbow.Length)];
    }
}
