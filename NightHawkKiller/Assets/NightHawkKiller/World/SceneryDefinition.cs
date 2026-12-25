using System;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    public enum LampStyle { None, Torch, Skylight, LedPanel, FloodLight }

    public enum CoverStyle { Crate, Planter, Cabinet }

    /// <summary>Pictures hung on walls, cut from a sheet of eight.</summary>
    [Serializable]
    public struct PanelStyle
    {
        [Tooltip("Percentage of walls that get one")]
        public int chance;
        public int firstPicture;
        public int pictures;
        public Vector2 size;
        public float height;
    }

    /// <summary>Everything that makes one place look, sound and feel different from another. The maze itself is the same.</summary>
    public sealed class SceneryDefinition : ScriptableObject
    {
        [SerializeField] private Theme theme;
        [SerializeField] private string title;

        [Header("Building")]
        [SerializeField] private Material wall;
        [SerializeField] private Material trim;
        [SerializeField] private Material floor;
        [Tooltip("Empty for open sky")]
        [SerializeField] private Material ceiling;
        [SerializeField] private float ceilingHeight;
        [SerializeField] private Material cover;
        [SerializeField] private CoverStyle coverStyle;
        [SerializeField] private Material lamp;
        [SerializeField] private LampStyle lampStyle;
        [Tooltip("Leaves that stick out of the walls and planters")]
        [SerializeField] private Material sprigs;
        [SerializeField] private Material hedge;
        [SerializeField] private bool leafyWalls;
        [Tooltip("The bed along a hedge, and the stones around it")]
        [SerializeField] private Material lawn, edging;
        [Tooltip("Painted things: what to hide behind, what stands at the walls and what sits on top of them")]
        [SerializeField] private Mesh[] planters, ornaments, toppers;
        [SerializeField] private Mesh tree, smallTree;
        [SerializeField] private Material panels;
        [SerializeField] private PanelStyle innerPanels, outerPanels;

        [Header("Light")]
        [SerializeField] private Color sunColor;
        [SerializeField] private float sunIntensity;
        [SerializeField] private Vector2 sunAngles;
        [SerializeField] private Color skyLight, sideLight, groundLight;
        [SerializeField] private Color fogColor;
        [SerializeField] private float fogDensity;
        [SerializeField] private Material skybox;
        [SerializeField] private Color lampColor;
        [SerializeField] private float lampIntensity;
        [SerializeField] private float lampRange;
        [Tooltip("Whether shade hides the player. Off where it is bright everywhere.")]
        [SerializeField] private bool dark;

        [Header("Sound")]
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField] private AudioClip ambience;

        public Theme Theme => theme;
        public string Title => title;
        public Material Wall => wall;
        public Material Trim => trim;
        public Material Floor => floor;
        public Material Ceiling => ceiling;
        public float CeilingHeight => ceilingHeight;
        public Material Cover => cover;
        public CoverStyle CoverStyle => coverStyle;
        public Material Lamp => lamp;
        public LampStyle LampStyle => lampStyle;
        public Material Sprigs => sprigs;
        public Material Hedge => hedge;
        public bool LeafyWalls => leafyWalls;
        public Material Lawn => lawn;
        public Material Edging => edging;
        public Mesh Tree => tree;
        public Mesh SmallTree => smallTree;
        public Mesh[] Planters => planters;
        public Mesh[] Ornaments => ornaments;
        public Mesh[] Toppers => toppers;
        public Material Panels => panels;
        public PanelStyle InnerPanels => innerPanels;
        public PanelStyle OuterPanels => outerPanels;
        public Color LampColor => lampColor;
        public float LampIntensity => lampIntensity;
        public float LampRange => lampRange;
        public bool Dark => dark;
        public AudioClip[] Footsteps => footsteps;
        public AudioClip Ambience => ambience;

        /// <summary>Sets the sun, the sky, the fog and the light that fills the shadows.</summary>
        public void Light(Light sun, Camera view)
        {
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.enabled = sunIntensity > 0f;
            sun.transform.rotation = Quaternion.Euler(sunAngles.x, sunAngles.y, 0f);
            RenderSettings.ambientSkyColor = skyLight;
            RenderSettings.ambientEquatorColor = sideLight;
            RenderSettings.ambientGroundColor = groundLight;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.skybox = skybox;
            view.clearFlags = skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            view.backgroundColor = fogColor;
        }
    }
}
