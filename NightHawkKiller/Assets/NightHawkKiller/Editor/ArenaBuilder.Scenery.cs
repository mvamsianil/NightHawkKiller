using System;
using NightHawkKiller.Core;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>The five places a mission can be set in.</summary>
    public static partial class ArenaBuilder
    {
        private static Object[] BuildScenery()
        {
            Material timber = Scanned("Timber", 0.6f, 0.25f, new Color(0.75f, 0.62f, 0.52f));
            Material hedge = Scanned("Hedge", 0.7f, 0.1f, Color.white);
            Material marble = Scanned("Marble", 0.5f, 0.75f, new Color(0.95f, 0.93f, 0.9f));
            Material plaster = Scanned("Plaster", 0.4f, 0.12f, new Color(1f, 0.96f, 0.88f));
            Material dark = Lit("PaintedSteel", new Color(0.16f, 0.18f, 0.2f), 0.45f, 0.4f);
            Material aluminium = Lit("Aluminium", new Color(0.7f, 0.72f, 0.75f), 0.6f, 0.2f);
            Material daylight = Bright("Skylight", new Color(0.86f, 0.94f, 1f), 1.25f), led = Bright("LedPanel", new Color(0.95f, 0.98f, 1f), 1.35f);
            Material flood = Bright("FloodLamp", new Color(1f, 0.95f, 0.82f), 1.6f);

            Object fortress = Place(Theme.Fortress, "Night fortress", p =>
            {
                p("wall", Scanned("StoneWall", 0.4f, 0.15f, new Color(0.82f, 0.84f, 0.9f)));
                p("trim", timber);
                p("floor", Scanned("StoneFloor", 0.4f, 0.25f, new Color(0.75f, 0.77f, 0.82f)));
                p("cover", timber);
                p("lamp", _lamp);
                p("lampStyle", LampStyle.Torch);
                Lighting(p, new Color(0.62f, 0.74f, 1f), 1.2f, new Vector2(52f, -35f), new Color(0.25f, 0.31f, 0.43f), new Color(0.19f, 0.21f, 0.27f), new Color(0.1f, 0.09f, 0.09f),
                    new Color(0.07f, 0.1f, 0.16f), 0.022f);
                Lamps(p, new Color(1f, 0.62f, 0.3f), 7f, 9f);
                p("dark", true);
            }, "StepStone", "AmbientNight");

            Object garden = Place(Theme.Garden, "Hedge garden", p =>
            {
                p("wall", hedge);
                p("trim", timber);
                p("floor", Scanned("Gravel", 0.5f, 0.05f, new Color(0.86f, 0.84f, 0.8f)));
                p("cover", Scanned("Tiles", 0.8f, 0.3f, new Color(0.95f, 0.72f, 0.55f)));
                p("coverStyle", CoverStyle.Planter);
                p("lampStyle", LampStyle.None);
                p("leafyWalls", true);
                p("hedge", hedge);
                p("sprigs", Sprigs());
                Lighting(p, new Color(1f, 0.93f, 0.78f), 1.9f, new Vector2(48f, 32f), new Color(0.5f, 0.6f, 0.74f), new Color(0.42f, 0.46f, 0.42f), new Color(0.28f, 0.27f, 0.2f),
                    new Color(0.7f, 0.8f, 0.9f), 0.008f);
                p("skybox", Sky());
                Lamps(p, Color.white, 0f, 1f);
            }, "StepGrass", "AmbientGarden");

            Object villa = Place(Theme.Villa, "Grand villa", p =>
            {
                p("wall", plaster);
                p("trim", Lit("Moulding", new Color(0.93f, 0.9f, 0.84f), 0.35f));
                p("floor", Scanned("Parquet", 0.5f, 0.55f, new Color(1f, 0.9f, 0.8f)));
                p("ceiling", Scanned("Ceiling", 0.25f, 0.1f, new Color(1f, 0.98f, 0.94f)));
                p("ceilingHeight", WallHeight);
                p("cover", timber);
                p("coverStyle", CoverStyle.Cabinet);
                p("lamp", daylight);
                p("lampStyle", LampStyle.Skylight);
                p("panels", Sheet("Villa", 1f, 0.2f));
                Panels(p, "innerPanels", 45, 0, 4, new Vector2(1.5f, 1.5f), 1.75f);
                Panels(p, "outerPanels", 70, 4, 4, new Vector2(2.1f, 2.3f), 1.55f);
                Lighting(p, Color.white, 0f, new Vector2(50f, 0f), new Color(0.74f, 0.77f, 0.8f), new Color(0.8f, 0.79f, 0.76f), new Color(0.66f, 0.62f, 0.57f), new Color(0.72f, 0.72f, 0.7f), 0.012f);
                Lamps(p, new Color(1f, 0.97f, 0.9f), 4.5f, 8f);
            }, "StepWood", "AmbientHall");

            Object factory = Place(Theme.Factory, "Steel factory", p =>
            {
                p("wall", Scanned("Corrugated", 0.4f, 0.4f, new Color(0.86f, 0.92f, 0.96f), 0.1f));
                p("trim", dark);
                p("floor", Scanned("Concrete", 0.25f, 0.35f, new Color(0.85f, 0.85f, 0.85f)));
                p("ceiling", dark);
                p("ceilingHeight", 7f);
                p("cover", Scanned("MetalPlate", 0.7f, 0.45f, new Color(1f, 0.8f, 0.36f), 0.1f));
                p("lamp", flood);
                p("lampStyle", LampStyle.FloodLight);
                p("panels", Sheet("Factory", 1.2f, 0.35f));
                Panels(p, "innerPanels", 40, 0, 8, new Vector2(2f, 2f), 1.6f);
                Panels(p, "outerPanels", 55, 0, 8, new Vector2(2f, 2f), 1.6f);
                Lighting(p, Color.white, 0f, new Vector2(50f, 0f), new Color(0.5f, 0.52f, 0.56f), new Color(0.6f, 0.61f, 0.63f), new Color(0.42f, 0.41f, 0.39f), new Color(0.2f, 0.21f, 0.23f), 0.014f);
                Lamps(p, new Color(1f, 0.93f, 0.8f), 45f, 16f);
                p("dark", true);
            }, "StepConcrete", "AmbientFactory");

            Object mall = Place(Theme.Mall, "Shopping mall", p =>
            {
                p("wall", plaster);
                p("trim", aluminium);
                p("floor", marble);
                p("ceiling", Lit("MallCeiling", new Color(0.86f, 0.87f, 0.88f), 0.2f));
                p("ceilingHeight", WallHeight);
                p("cover", marble);
                p("coverStyle", CoverStyle.Planter);
                p("hedge", hedge);
                p("sprigs", Sprigs());
                p("lamp", led);
                p("lampStyle", LampStyle.LedPanel);
                p("panels", Sheet("Shops", 1f, 0.5f));
                Panels(p, "innerPanels", 72, 0, 8, new Vector2(3.1f, 2.8f), 1.62f);
                Panels(p, "outerPanels", 85, 0, 8, new Vector2(3.1f, 2.8f), 1.62f);
                Lighting(p, Color.white, 0f, new Vector2(50f, 0f), new Color(0.56f, 0.59f, 0.63f), new Color(0.58f, 0.6f, 0.62f), new Color(0.5f, 0.5f, 0.5f), new Color(0.74f, 0.77f, 0.8f), 0.01f);
                Lamps(p, new Color(0.9f, 0.96f, 1f), 4f, 7f);
            }, "StepStone", "AmbientHall");

            return new[] { fortress, garden, villa, factory, mall };
        }

        private static Object Place(Theme theme, string title, Action<Action<string, object>> describe, string steps, string ambience)
        {
            var place = SaveObject<SceneryDefinition>($"{Root}/Data/Scenery{theme}.asset");
            Set(place, "theme", theme);
            Set(place, "title", title);
            describe((field, value) => Set(place, field, value));
            SetArray(place, "footsteps", Clips(steps, 6));
            Set(place, "ambience", Clip(ambience));
            return place;
        }

        private static void Lighting(Action<string, object> p, Color sun, float intensity, Vector2 angles, Color sky, Color side, Color ground, Color fog, float density)
        {
            p("sunColor", sun);
            p("sunIntensity", intensity);
            p("sunAngles", angles);
            p("skyLight", sky);
            p("sideLight", side);
            p("groundLight", ground);
            p("fogColor", fog);
            p("fogDensity", density);
        }

        private static void Lamps(Action<string, object> p, Color color, float intensity, float range)
        {
            p("lampColor", color);
            p("lampIntensity", intensity);
            p("lampRange", range);
        }

        private static void Panels(Action<string, object> p, string field, int chance, int first, int count, Vector2 size, float height)
        {
            p(field + ".chance", chance);
            p(field + ".firstPicture", first);
            p(field + ".pictures", count);
            p(field + ".size", size);
            p(field + ".height", height);
        }

        // Surfaces

        private static Texture2D Art(string name, TextureImporterType type, string folder = "Textures")
        {
            string path = null;
            foreach (string extension in new[] { "jpg", "png" })
                if (System.IO.File.Exists($"{Root}/Art/{folder}/{name}.{extension}")) path = $"{Root}/Art/{folder}/{name}.{extension}";
            if (path == null) throw new Exception("Missing picture " + name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool sheet = name.StartsWith("Villa") || name.StartsWith("Shops") || name.StartsWith("Factory") || name.StartsWith("Sprigs");
            TextureWrapMode wrap = sheet ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (importer.textureType != type || importer.wrapMode != wrap || importer.anisoLevel != 4)
            {
                importer.textureType = type;
                importer.wrapMode = wrap;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                if (name.StartsWith("Sprigs")) importer.mipMapsPreserveCoverage = true; // Leaves far away stay leafy.
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Scanned(string name, float tilesPerMetre, float smoothness, Color tint, float metallic = 0f)
        {
            Texture2D color = Art(name + "_Color", TextureImporterType.Default), normal = Art(name + "_Normal", TextureImporterType.NormalMap);
            return SaveMaterial("Surface" + name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", tint);
                m.SetTexture("_BaseMap", color);
                m.SetTextureScale("_BaseMap", Vector2.one * tilesPerMetre);
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            });
        }

        /// <summary>A sheet of eight wall pictures. The second picture says what shines by itself.</summary>
        private static Material Sheet(string name, float glow, float smoothness)
        {
            Texture2D color = Art(name + "_Color", TextureImporterType.Default), light = Art(name + "_Glow", TextureImporterType.Default);
            return SaveMaterial("Panels" + name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", color);
                m.SetTexture("_EmissionMap", light);
                m.SetColor("_EmissionColor", Color.white * glow);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetFloat("_Smoothness", smoothness);
            });
        }

        private static Material Sprigs()
        {
            Texture2D leaves = Art("Sprigs_Color", TextureImporterType.Default);
            return SaveMaterial("Sprigs", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", leaves);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_Smoothness", 0.1f);
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.doubleSidedGI = true;
            });
        }

        private static Material Bright(string name, Color color, float strength) => Unlit(name, color * strength, null);

        private static Material Sky() => SaveMaterial("DaySky", "Skybox/Procedural", m =>
        {
            m.SetFloat("_SunSize", 0.05f);
            m.SetFloat("_AtmosphereThickness", 0.85f);
            m.SetColor("_SkyTint", new Color(0.46f, 0.5f, 0.56f));
            m.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.72f));
            m.SetFloat("_Exposure", 1.25f);
        });
    }
}
