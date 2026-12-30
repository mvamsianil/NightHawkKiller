using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>What the walls of a place are, and with them everything that is built from walls.</summary>
    public enum BuildStyle { Hedge, Jungle, Courtyard, Market, Street, Rock }

    /// <summary>Everything that makes one place look, sound and feel different from another. The rules are the same everywhere.</summary>
    public sealed class SceneryDefinition : ScriptableObject
    {
        [SerializeField] private Theme theme;
        [SerializeField] private string title;

        [Header("Building")]
        [SerializeField] private BuildStyle style;
        [Tooltip("The first is for walls between two paths. Houses take turns with the others.")]
        [SerializeField] private Material[] walls;
        [Tooltip("For everything with painted colours")]
        [SerializeField] private Material trim;
        [SerializeField] private Material floor;
        [SerializeField] private Material roof;
        [Tooltip("The bed or pavement along the walls, and the stones around it")]
        [SerializeField] private Material lawn, edging;
        [Tooltip("How far the bed reaches from the middle of the wall")]
        [SerializeField] private float bedWidth;
        [Tooltip("The sheet of plants near the ground and on the walls, and the one of the trees")]
        [SerializeField] private Material plants, foliage;
        [Tooltip("The inside of the crowns of trees")]
        [SerializeField] private Material crown;
        [Tooltip("What to hide behind: with a plant in it, and without")]
        [SerializeField] private Mesh[] planters, covers;
        [Tooltip("What stands at the walls, lies on counters and sits on top of hedges")]
        [SerializeField] private Mesh[] ornaments, goods, toppers;
        [SerializeField] private Mesh tree, smallTree;
        [Header("Stonework, for a garden with pillars, arches and landmarks")]
        [Tooltip("Without it there is none of all this")]
        [SerializeField] private Material stone;
        [Tooltip("The light of lamps")]
        [SerializeField] private Material glow;
        [Tooltip("The inside of the crowns of pink and of orange trees")]
        [SerializeField] private Material[] blossom;
        [Tooltip("A lamp post, then birds. What stands at a wall to hide behind, the bench first. What sits on a pillar, the lamp first")]
        [SerializeField] private Mesh[] fixtures, seats, caps;
        [Tooltip("The fountain, the pavilion and the bird house, which show above the hedges")]
        [SerializeField] private Mesh[] landmarks;

        [Header("More")]
        [SerializeField] private bool butterflies;
        [SerializeField] private Color mapColor;

        [Header("Light")]
        [SerializeField] private Vector2 sunAngles;
        [Tooltip("The air far away, and how much of it there is in a metre")]
        [SerializeField] private Color hazeColor;
        [SerializeField] private float haze;
        [SerializeField] private Material skybox;
        [Tooltip("Whether shade hides the player. Off where it is bright everywhere.")]
        [SerializeField] private bool dark;

        [Header("Sound")]
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField] private AudioClip ambience;

        private static readonly int PlaceHaze = Shader.PropertyToID("_PlaceHaze");

        public Theme Theme => theme;
        public string Title => title;
        public BuildStyle Style => style;
        public bool Leafy => style == BuildStyle.Hedge || style == BuildStyle.Jungle;
        public Material[] Walls => walls;
        public Material Trim => trim;
        public Material Floor => floor;
        public Material Roof => roof;
        public Material Lawn => lawn;
        public Material Edging => edging;
        public float BedWidth => bedWidth;
        public Material Plants => plants;
        public Material Foliage => foliage;
        public Material Crown => crown;
        public Mesh Tree => tree;
        public Mesh SmallTree => smallTree;
        public Mesh[] Planters => planters;
        public Mesh[] Covers => covers;
        public Mesh[] Ornaments => ornaments;
        public Mesh[] Goods => goods;
        public Mesh[] Toppers => toppers;
        public Material Stone => stone;
        public Material Glow => glow;
        public Material[] Blossom => blossom;
        public Mesh[] Fixtures => fixtures;
        public Mesh[] Seats => seats;
        public Mesh[] Caps => caps;
        public Mesh[] Landmarks => landmarks;
        public bool Butterflies => butterflies;
        public Color MapColor => mapColor;
        public bool Dark => dark;
        public AudioClip[] Footsteps => footsteps;
        public AudioClip Ambience => ambience;

        /// <summary>Sets the sun, the sky and the air.</summary>
        public void Light(Light sun, Camera view)
        {
            sun.color = Color.white;
            sun.intensity = 1f;
            sun.enabled = true;
            sun.transform.rotation = Quaternion.Euler(sunAngles.x, sunAngles.y, 0f);
            Color air = hazeColor.linear;
            Shader.SetGlobalVector(PlaceHaze, new Vector4(air.r, air.g, air.b, haze));
            RenderSettings.fogDensity = 0f;
            RenderSettings.skybox = skybox;
            view.clearFlags = CameraClearFlags.Skybox;
            view.backgroundColor = hazeColor;
        }
    }
}
