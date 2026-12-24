using System;
using System.IO;
using System.Linq;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static NightHawkKiller.Editor.GunMesh;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>The five guns, with their rules, their models and what lies in the maze to be picked up.</summary>
    public static partial class ArenaBuilder
    {
        private static Material[] _gunSurfaces;

        private sealed class Gun
        {
            public WeaponKind Kind;
            public string Name;
            public float Damage, PerMinute, Reload, Range, Headshot = 2f, HipSpread, AimSpread, Pitch, Yaw, Fov;
            public int Magazine, Reserve, Pellets = 1;
            public bool Automatic, Silencer, Scoped;
            public string Sound, ReloadSound;
            // Model
            public GunMesh Body = new GunMesh(), Slide = new GunMesh();
            public Vector3 Muzzle, Hip;
            public float Sight, AimDistance, Travel;
        }

        private static Gun[] Guns() => new[] { M9(), Uzi(), Ak47(), Shotgun(), Sniper() };

        private static Gun M9()
        {
            var g = new Gun
            {
                Kind = WeaponKind.Pistol, Name = "Beretta M9", Damage = 25f, PerMinute = 300f, Magazine = 15, Reserve = 45, Reload = 1.4f, Range = 25f,
                HipSpread = 1.2f, AimSpread = 0.25f, Pitch = 1.6f, Yaw = 0.5f, Fov = 46f, Silencer = true, Sound = "ShotM9", ReloadSound = "ReloadPistol",
                Muzzle = new Vector3(0f, 0.045f, 0.137f), Hip = new Vector3(0.17f, -0.165f, 0.4f), Sight = 0.0715f, AimDistance = 0.36f, Travel = 0.036f
            };
            // The slide is cut open on top, so the barrel shows for most of its length. This is what makes the shape a Beretta.
            g.Slide.Plate(Metal, 0.029f, 0.003f, -0.083f, 0.03f, 0.024f, 0.03f, 0.024f, 0.052f, 0.018f, 0.061f, -0.078f, 0.061f, -0.083f, 0.056f)
                .PlateAt(Metal, 0f, 0.029f, 0.002f, 0.108f, 0.03f, 0.13f, 0.032f, 0.13f, 0.054f, 0.125f, 0.0595f, 0.108f, 0.0595f)
                .PlateAt(Metal, 0f, 0.004f, 0.001f, 0.108f, 0.0595f, 0.125f, 0.0595f, 0.12f, 0.0705f, 0.112f, 0.0705f)
                .Block(Dot, 0f, 0.0685f, 0.1118f, 0.0026f, 0.0026f, 0.0012f)
                .Block(Metal, -0.0072f, 0.066f, -0.068f, 0.0075f, 0.011f, 0.011f, 0.001f).Block(Metal, 0.0072f, 0.066f, -0.068f, 0.0075f, 0.011f, 0.011f, 0.001f)
                .Block(Dot, -0.0072f, 0.0685f, -0.074f, 0.0024f, 0.0024f, 0.0012f).Block(Dot, 0.0072f, 0.0685f, -0.074f, 0.0024f, 0.0024f, 0.0012f);
            for (int side = -1; side <= 1; side += 2)
            {
                g.Slide.PlateAt(Metal, side * 0.0125f, 0.004f, 0.001f, 0.02f, 0.03f, 0.112f, 0.03f, 0.112f, 0.042f, 0.034f, 0.042f, 0.024f, 0.05f, 0.02f, 0.05f);
                for (int i = 0; i < 7; i++) g.Slide.Block(Grip, side * 0.0147f, 0.045f, -0.077f + i * 0.0042f, 0.0008f, 0.022f, 0.0018f);
                g.Slide.Block(Metal, side * 0.0165f, 0.05f, -0.04f, 0.005f, 0.007f, 0.018f, 0.001f); // Safety lever.
            }
            g.Body.Tube(Steel, 0.0455f, 0.0f, 0.137f, 0.0078f, 0.0072f, 0.0046f)
                .Plate(Metal, 0.0275f, 0.002f, -0.082f, 0.032f, -0.092f, 0.025f, -0.074f, 0.004f, 0.002f, 0.006f, 0.04f, 0.009f, 0.116f, 0.013f, 0.119f, 0.032f)
                .Tube(Steel, 0.0235f, 0.06f, 0.121f, 0.0052f)
                .Plate(Metal, 0.026f, 0.003f, -0.072f, 0.012f, -0.014f, 0.012f, -0.021f, -0.022f, -0.034f, -0.078f, -0.037f, -0.094f, -0.09f, -0.094f, -0.094f, -0.084f, -0.082f, -0.03f)
                .Plate(Grip, 0.0335f, 0.003f, -0.066f, 0.004f, -0.024f, 0.004f, -0.029f, -0.026f, -0.042f, -0.084f, -0.086f, -0.084f, -0.076f, -0.03f)
                .Plate(Metal, 0.027f, 0.002f, -0.034f, -0.094f, -0.03f, -0.1f, -0.092f, -0.1f, -0.092f, -0.094f)
                .Bar(Metal, 0.011f, 0.0045f, -0.018f, -0.013f, -0.004f, -0.019f, 0.022f, -0.02f, 0.037f, -0.014f, 0.0415f, 0f, 0.046f, 0.012f)
                .Bar(Steel, 0.007f, 0.005f, 0.009f, 0.01f, 0.013f, -0.003f, 0.008f, -0.013f)
                .Plate(Metal, 0.008f, 0.001f, -0.082f, 0.034f, -0.09f, 0.036f, -0.101f, 0.056f, -0.094f, 0.06f, -0.082f, 0.046f); // Hammer.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 9; i++) g.Body.Block(Metal, side * 0.0168f, -0.018f - i * 0.0066f, -0.052f - i * 0.0015f, 0.0006f, 0.0014f, 0.034f);
                g.Body.Pin(Steel, side * 0.0165f, 0f, -0.045f, 0.002f, 0.0032f).Pin(Steel, side * 0.0165f, -0.077f, -0.062f, 0.002f, 0.0032f);
                g.Body.Pin(Metal, side * 0.0145f, 0.0195f, 0.045f, 0.004f, 0.0045f);
            }
            g.Body.Block(Metal, -0.0155f, 0.0245f, -0.006f, 0.004f, 0.006f, 0.034f, 0.001f);
            return g;
        }

        private static Gun Uzi()
        {
            var g = new Gun
            {
                Kind = WeaponKind.Uzi, Name = "Uzi", Damage = 17f, PerMinute = 600f, Magazine = 32, Reserve = 64, Reload = 2f, Range = 18f, Automatic = true,
                HipSpread = 2.2f, AimSpread = 0.7f, Pitch = 0.75f, Yaw = 0.5f, Fov = 46f, Silencer = true, Sound = "ShotUzi", ReloadSound = "ReloadPistol",
                Muzzle = new Vector3(0f, 0.04f, 0.262f), Hip = new Vector3(0.17f, -0.17f, 0.36f), Sight = 0.095f, AimDistance = 0.34f, Travel = 0.045f
            };
            g.Slide.Block(Metal, 0f, 0.079f, 0.09f, 0.014f, 0.01f, 0.018f, 0.002f).Pin(Metal, 0f, 0.0855f, 0.09f, 0.022f, 0.006f);
            g.Body.Plate(Metal, 0.044f, 0.003f, -0.135f, 0.008f, 0.17f, 0.008f, 0.17f, 0.068f, 0.16f, 0.073f, -0.125f, 0.073f, -0.135f, 0.064f)
                .Tube(Metal, 0.04f, 0.17f, 0.19f, 0.018f).Tube(Steel, 0.04f, 0.19f, 0.262f, 0.0095f, 0f, 0.0046f)
                .Plate(Grip, 0.048f, 0.005f, 0.045f, -0.016f, 0.158f, -0.016f, 0.162f, -0.004f, 0.162f, 0.026f, 0.045f, 0.026f)
                .Plate(Grip, 0.036f, 0.005f, -0.036f, 0.008f, 0.016f, 0.008f, 0.014f, -0.09f, -0.038f, -0.09f, -0.045f, -0.02f)
                .Plate(Metal, 0.024f, 0.002f, -0.03f, -0.09f, 0.008f, -0.09f, 0.008f, -0.19f, -0.03f, -0.19f).Block(Metal, 0f, -0.192f, -0.011f, 0.028f, 0.008f, 0.046f, 0.001f)
                .Bar(Metal, 0.012f, 0.004f, 0.012f, -0.03f, 0.045f, -0.034f, 0.056f, -0.022f, 0.056f, 0.008f)
                .Bar(Steel, 0.007f, 0.005f, 0.028f, 0.008f, 0.031f, -0.008f, 0.026f, -0.02f)
                .Bar(Metal, 0.03f, 0.007f, -0.135f, 0.05f, -0.152f, 0.03f, -0.146f, -0.004f, -0.05f, -0.004f) // Folded stock.
                .Block(Metal, 0f, 0.084f, 0.142f, 0.004f, 0.024f, 0.005f).Block(Dot, 0f, 0.0945f, 0.139f, 0.003f, 0.003f, 0.001f);
            for (int side = -1; side <= 1; side += 2)
            {
                g.Body.PlateAt(Metal, side * 0.0135f, 0.004f, 0.001f, 0.128f, 0.072f, 0.156f, 0.072f, 0.15f, 0.099f, 0.134f, 0.099f)
                    .PlateAt(Metal, side * 0.0125f, 0.004f, 0.001f, -0.11f, 0.072f, -0.08f, 0.072f, -0.086f, 0.1f, -0.104f, 0.1f)
                    .Block(Metal, side * 0.0065f, 0.085f, -0.095f, 0.006f, 0.02f, 0.004f);
                for (int i = 0; i < 4; i++) g.Body.Block(Metal, side * 0.0228f, 0.056f - i * 0.01f, 0.08f, 0.0015f, 0.003f, 0.15f);
                for (int i = 0; i < 5; i++) g.Body.Block(Metal, side * 0.0184f, -0.02f - i * 0.013f, -0.012f, 0.001f, 0.004f, 0.036f);
            }
            g.Body.Block(Steel, 0.0215f, 0.048f, -0.01f, 0.002f, 0.022f, 0.05f);
            return g;
        }

        private static Gun Ak47()
        {
            var g = new Gun
            {
                Kind = WeaponKind.AssaultRifle, Name = "AK-47", Damage = 28f, PerMinute = 540f, Magazine = 30, Reserve = 60, Reload = 2.3f, Range = 40f, Automatic = true,
                HipSpread = 2f, AimSpread = 0.35f, Pitch = 1.25f, Yaw = 0.7f, Fov = 38f, Sound = "ShotAk47", ReloadSound = "ReloadRifle",
                Muzzle = new Vector3(0f, 0.035f, 0.57f), Hip = new Vector3(0.16f, -0.17f, 0.3f), Sight = 0.096f, AimDistance = 0.3f, Travel = 0.07f
            };
            g.Slide.Block(Steel, 0.017f, 0.045f, 0.055f, 0.012f, 0.014f, 0.075f, 0.002f).Pin(Steel, 0.033f, 0.045f, 0.082f, 0.026f, 0.0055f);
            g.Body.Plate(Metal, 0.034f, 0.002f, -0.13f, 0f, 0.135f, 0f, 0.135f, 0.034f, 0.12f, 0.04f, -0.12f, 0.04f, -0.13f, 0.03f)
                .Plate(Metal, 0.032f, 0.009f, -0.122f, 0.038f, 0.1f, 0.038f, 0.1f, 0.066f, 0.05f, 0.07f, -0.106f, 0.07f, -0.122f, 0.056f)
                .Plate(Wood, 0.04f, 0.009f, 0.135f, -0.004f, 0.3f, 0.004f, 0.3f, 0.032f, 0.135f, 0.036f).Plate(Wood, 0.032f, 0.01f, 0.14f, 0.04f, 0.29f, 0.04f, 0.29f, 0.073f, 0.14f, 0.075f)
                .Tube(Metal, 0.035f, 0.12f, 0.55f, 0.0085f).Tube(Metal, 0.035f, 0.54f, 0.57f, 0.0115f, 0f, 0.0055f).Tube(Metal, 0.06f, 0.28f, 0.38f, 0.0095f)
                .Block(Metal, 0f, 0.046f, 0.375f, 0.018f, 0.044f, 0.024f, 0.003f).Block(Metal, 0f, 0.04f, 0.305f, 0.026f, 0.05f, 0.018f, 0.003f)
                .Tube(Steel, 0.014f, 0.29f, 0.53f, 0.003f)
                .Plate(Metal, 0.02f, 0.002f, 0.49f, 0.024f, 0.525f, 0.024f, 0.518f, 0.07f, 0.498f, 0.07f).Block(Metal, 0f, 0.082f, 0.508f, 0.0035f, 0.026f, 0.004f)
                .Block(Dot, 0f, 0.0945f, 0.5055f, 0.003f, 0.003f, 0.001f)
                .Block(Metal, 0f, 0.077f, 0.115f, 0.022f, 0.014f, 0.045f, 0.002f)
                .Plate(Metal, 0.026f, 0.003f, 0.03f, 0f, 0.095f, 0f, 0.102f, -0.055f, 0.122f, -0.11f, 0.152f, -0.158f, 0.1f, -0.186f, 0.062f, -0.13f, 0.04f, -0.065f)
                .Plate(Wood, 0.032f, 0.007f, -0.075f, 0f, -0.03f, 0f, -0.045f, -0.045f, -0.07f, -0.098f, -0.112f, -0.09f, -0.09f, -0.04f)
                .Bar(Metal, 0.012f, 0.004f, -0.034f, -0.032f, 0.01f, -0.036f, 0.024f, -0.024f, 0.026f, 0f).Bar(Steel, 0.007f, 0.005f, -0.006f, 0f, -0.001f, -0.012f, -0.006f, -0.025f)
                .Plate(Wood, 0.036f, 0.008f, -0.13f, 0.036f, -0.13f, 0f, -0.2f, -0.03f, -0.33f, -0.09f, -0.345f, 0.018f, -0.2f, 0.03f).Block(Metal, 0f, -0.035f, -0.341f, 0.034f, 0.106f, 0.008f);
            for (int side = -1; side <= 1; side += 2)
            {
                g.Body.Block(Metal, side * 0.0075f, 0.087f, 0.1f, 0.007f, 0.012f, 0.005f).PlateAt(Metal, side * 0.0095f, 0.004f, 0.001f, 0.498f, 0.068f, 0.518f, 0.068f, 0.514f, 0.099f, 0.502f, 0.099f);
                for (int i = 0; i < 3; i++) g.Body.PlateAt(Grip, side * 0.0133f, 0.0008f, 0f, 0.052f + i * 0.016f, -0.02f, 0.056f + i * 0.016f, -0.02f, 0.078f + i * 0.018f, -0.128f, 0.072f + i * 0.018f, -0.128f);
            }
            g.Body.Bar(Steel, 0.04f, 0.007f, -0.02f, 0.02f, 0.05f, 0.03f);
            return g;
        }

        private static Gun Shotgun()
        {
            var g = new Gun
            {
                Kind = WeaponKind.Shotgun, Name = "Pump Shotgun", Damage = 12f, Pellets = 9, PerMinute = 70f, Magazine = 6, Reserve = 18, Reload = 2.8f, Range = 8f, Headshot = 1.25f,
                HipSpread = 4f, AimSpread = 2.6f, Pitch = 4.5f, Yaw = 1f, Fov = 50f, Sound = "ShotShotgun", ReloadSound = "ReloadShotgun",
                Muzzle = new Vector3(0f, 0.045f, 0.6f), Hip = new Vector3(0.16f, -0.165f, 0.3f), Sight = 0.071f, AimDistance = 0.3f, Travel = 0.085f
            };
            g.Slide.Plate(Wood, 0.044f, 0.01f, 0.25f, -0.006f, 0.4f, -0.006f, 0.405f, 0.004f, 0.405f, 0.026f, 0.245f, 0.026f, 0.245f, 0.004f);
            for (int i = 0; i < 8; i++) g.Slide.Block(Grip, 0f, 0.01f, 0.268f + i * 0.016f, 0.0448f, 0.02f, 0.003f);
            g.Body.Plate(Metal, 0.036f, 0.006f, -0.12f, 0.012f, -0.1f, -0.002f, 0.13f, -0.002f, 0.13f, 0.064f, -0.09f, 0.064f, -0.12f, 0.046f)
                .Tube(Metal, 0.045f, 0.12f, 0.6f, 0.0125f, 0f, 0.0095f).Tube(Metal, 0.016f, 0.12f, 0.53f, 0.0115f).Tube(Steel, 0.016f, 0.53f, 0.545f, 0.0125f)
                .Block(Metal, 0f, 0.031f, 0.5f, 0.02f, 0.05f, 0.014f, 0.003f).Block(Dot, 0f, 0.0615f, 0.588f, 0.005f, 0.01f, 0.006f)
                .Plate(Grip, 0.0368f, 0f, 0.01f, 0.03f, 0.095f, 0.03f, 0.095f, 0.054f, 0.01f, 0.054f)
                .Bar(Metal, 0.012f, 0.005f, -0.07f, -0.004f, -0.062f, -0.034f, -0.03f, -0.038f, -0.012f, -0.022f, -0.008f, 0f).Bar(Steel, 0.007f, 0.005f, -0.036f, 0f, -0.032f, -0.012f, -0.037f, -0.026f)
                .Plate(Wood, 0.038f, 0.01f, -0.1f, 0.05f, -0.1f, -0.002f, -0.13f, -0.03f, -0.17f, -0.045f, -0.34f, -0.096f, -0.35f, 0.018f, -0.18f, 0.024f, -0.14f, 0.032f).Block(Grip, 0f, -0.038f, -0.351f, 0.036f, 0.112f, 0.014f, 0.003f);
            return g;
        }

        private static Gun Sniper()
        {
            var g = new Gun
            {
                Kind = WeaponKind.Sniper, Name = "Sniper Rifle", Damage = 130f, PerMinute = 45f, Magazine = 5, Reserve = 15, Reload = 3f, Range = 100f, Scoped = true,
                HipSpread = 4.5f, AimSpread = 0.02f, Pitch = 4f, Yaw = 0.6f, Fov = 14f, Sound = "ShotSniper", ReloadSound = "ReloadRifle",
                Muzzle = new Vector3(0f, 0.04f, 0.7f), Hip = new Vector3(0.16f, -0.185f, 0.3f), Sight = 0.1f, AimDistance = 0.26f, Travel = 0.07f
            };
            g.Slide.Tube(Steel, 0.04f, -0.12f, 0.02f, 0.0105f).Pin(Steel, 0.026f, 0.036f, -0.075f, 0.05f, 0.0045f).Pin(Grip, 0.054f, 0.036f, -0.075f, 0.018f, 0.0095f);
            g.Body.Plate(Wood, 0.046f, 0.01f, -0.36f, -0.085f, -0.2f, -0.05f, -0.14f, -0.085f, -0.1f, -0.085f, -0.085f, -0.02f, 0.03f, -0.018f, 0.33f, -0.002f, 0.34f, 0.026f, -0.085f, 0.028f, -0.14f, 0.012f, -0.19f, 0.03f, -0.35f, 0.026f)
                .Block(Grip, 0f, -0.03f, -0.363f, 0.042f, 0.105f, 0.014f, 0.004f)
                .Plate(Metal, 0.032f, 0.008f, -0.1f, 0.02f, 0.13f, 0.02f, 0.13f, 0.056f, 0.03f, 0.056f, 0.026f, 0.036f, -0.06f, 0.036f, -0.064f, 0.056f, -0.1f, 0.05f)
                .Tube(Metal, 0.04f, 0.12f, 0.64f, 0.0135f, 0.0095f).Tube(Metal, 0.04f, 0.64f, 0.7f, 0.0135f, 0f, 0.006f)
                .Plate(Metal, 0.026f, 0.003f, 0.015f, -0.012f, 0.085f, -0.012f, 0.088f, -0.06f, 0.018f, -0.06f)
                .Bar(Metal, 0.012f, 0.005f, -0.07f, -0.02f, -0.06f, -0.046f, -0.028f, -0.048f, -0.012f, -0.034f, -0.01f, -0.014f).Bar(Steel, 0.007f, 0.005f, -0.036f, -0.016f, -0.032f, -0.026f, -0.037f, -0.038f)
                // Telescopic sight on two rings.
                .Tube(Metal, 0.1f, -0.07f, 0.15f, 0.0145f).Tube(Metal, 0.1f, 0.15f, 0.185f, 0.0145f, 0.026f).Tube(Metal, 0.1f, 0.185f, 0.23f, 0.026f, 0f, 0.022f)
                .Tube(Metal, 0.1f, -0.1f, -0.07f, 0.021f, 0.0145f).Tube(Metal, 0.1f, -0.13f, -0.1f, 0.021f).Tube(Steel, 0.1f, -0.131f, -0.13f, 0.017f)
                .Block(Metal, 0f, 0.07f, -0.035f, 0.02f, 0.04f, 0.016f, 0.002f).Block(Metal, 0f, 0.07f, 0.1f, 0.02f, 0.04f, 0.016f, 0.002f)
                .Block(Metal, 0f, 0.12f, 0.035f, 0.017f, 0.02f, 0.017f, 0.004f).Pin(Metal, 0.02f, 0.1f, 0.035f, 0.02f, 0.0085f);
            return g;
        }

        private static void CreateGunSurfaces()
        {
            Texture2D grain = Art("Timber_Color", TextureImporterType.Default);
            Material wood = SaveMaterial("GunWood", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", grain);
                m.SetColor("_BaseColor", new Color(1.15f, 0.92f, 0.62f));
                m.SetFloat("_Smoothness", 0.5f);
            });
            _gunSurfaces = new[]
            {
                Lit("Gunmetal", new Color(0.1f, 0.105f, 0.115f), 0.55f, 0.35f), Lit("Grip", new Color(0.035f, 0.035f, 0.038f), 0.3f), wood,
                Lit("GunSteel", new Color(0.3f, 0.31f, 0.33f), 0.65f, 0.5f), Unlit("SightDot", new Color(1f, 0.95f, 0.8f), null)
            };
        }

        private static GameObject GunPart(string name, Transform parent, Mesh mesh, int[] kinds, int layer)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = kinds.Select(k => _gunSurfaces[k]).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        private static (Mesh mesh, int[] kinds) SaveGunMesh(GunMesh shape, string name)
        {
            (Mesh mesh, System.Collections.Generic.List<int> kinds) = shape.Build(name);
            return (SaveMesh(mesh, name), kinds.ToArray());
        }

        /// <summary>Replaces the contents of an existing mesh file, so everything that points at it stays connected.</summary>
        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Generated}/{name}.asset";
            mesh.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, old);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(old);
            return old;
        }

        /// <summary>Two meshes under one parent: the gun, and the part that moves when it fires.</summary>
        private static (Transform root, Transform slide) GunModel(Gun gun, Transform parent, int layer)
        {
            Transform root = new GameObject(gun.Name) { layer = layer }.transform;
            root.SetParent(parent, false);
            (Mesh body, int[] bodyKinds) = SaveGunMesh(gun.Body, "Gun" + gun.Kind);
            (Mesh slide, int[] slideKinds) = SaveGunMesh(gun.Slide, "Gun" + gun.Kind + "Slide");
            GunPart("Body", root, body, bodyKinds, layer);
            return (root, GunPart("Slide", root, slide, slideKinds, layer).transform);
        }

        private static Object[] HeldGuns(Transform hand)
        {
            Gun[] guns = Guns();
            var models = new Object[guns.Length];
            for (int i = 0; i < guns.Length; i++)
            {
                (Transform root, Transform slide) = GunModel(guns[i], hand, PlayerLayer);
                var model = root.gameObject.AddComponent<WeaponModel>();
                Set(model, "hipPosition", guns[i].Hip);
                Set(model, "aimPosition", new Vector3(0f, -guns[i].Sight, guns[i].AimDistance));
                Set(model, "muzzle", guns[i].Muzzle);
                Set(model, "slide", slide);
                Set(model, "slideTravel", guns[i].Travel);
                root.gameObject.SetActive(i == 0);
                models[i] = model;
            }
            return models;
        }

        private static Object[] Arsenal() => Guns().Select(g =>
        {
            Directory.CreateDirectory(Root + "/Data");
            var weapon = SaveObject<WeaponDefinition>($"{Root}/Data/{g.Kind}.asset");
            Set(weapon, "displayName", g.Name);
            Set(weapon, "damage", g.Damage);
            Set(weapon, "roundsPerMinute", g.PerMinute);
            Set(weapon, "magazineSize", g.Magazine);
            Set(weapon, "reloadSeconds", g.Reload);
            Set(weapon, "effectiveRange", g.Range);
            Set(weapon, "headshotMultiplier", g.Headshot);
            Set(weapon, "automatic", g.Automatic);
            Set(weapon, "startingReserve", g.Reserve);
            Set(weapon, "pellets", g.Pellets);
            Set(weapon, "takesSilencer", g.Silencer);
            Set(weapon, "hipSpread", g.HipSpread);
            Set(weapon, "aimSpread", g.AimSpread);
            Set(weapon, "recoilPitch", g.Pitch);
            Set(weapon, "recoilYaw", g.Yaw);
            Set(weapon, "aimFov", g.Fov);
            Set(weapon, "scoped", g.Scoped);
            SetArray(weapon, "shots", Clips(g.Sound, 2));
            Set(weapon, "reload", Clip(g.ReloadSound));
            return (Object)weapon;
        }).ToArray();

        private static T SaveObject<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Sounds

        private static AudioClip Clip(string name)
        {
            string path = $"{Root}/Art/Sounds/{name}.wav";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter ?? throw new Exception("Missing sound " + name);
            bool loop = name.StartsWith("Ambient");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;
            if (!settings.Equals(importer.defaultSampleSettings) || !importer.forceToMono)
            {
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static Object[] Clips(string name, int count) => Enumerable.Range(1, count).Select(i => (Object)Clip(name + i)).ToArray();

        // Pickups

        private static PickupField BuildPickups()
        {
            var root = new GameObject("Pickups");
            Material amber = Unlit("PickupAmber", new Color(1f, 0.72f, 0.22f), _ring.texture), green = Unlit("PickupGreen", new Color(0.3f, 1f, 0.55f), _ring.texture);
            Material olive = Lit("AmmoBox", new Color(0.24f, 0.28f, 0.15f), 0.35f, 0.2f), white = Lit("MedkitCase", new Color(0.92f, 0.93f, 0.92f), 0.5f);
            Material brass = Lit("Brass", new Color(0.86f, 0.62f, 0.24f), 0.6f, 0.4f), cross = Unlit("MedkitCross", new Color(0.05f, 0.62f, 0.3f), null);

            Transform Spot(string name, Material ring)
            {
                Transform spot = new GameObject(name).transform;
                spot.SetParent(root.transform, false);
                Transform floating = new GameObject("Float").transform;
                floating.SetParent(spot, false);
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.name = "Ring";
                mark.transform.SetParent(spot, false);
                mark.transform.localPosition = Vector3.up * 0.03f;
                mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                mark.transform.localScale = Vector3.one * 1.3f;
                mark.GetComponent<Renderer>().sharedMaterial = ring;
                mark.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                spot.gameObject.SetActive(false);
                return floating;
            }

            void Part(Transform parent, Vector3 position, Vector3 size, Material material)
            {
                GameObject part = Box("Part", parent, position, size, material, false);
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }

            Object[] weapons = Guns().Select(gun =>
            {
                Transform floating = Spot(gun.Name, amber);
                (Transform model, _) = GunModel(gun, floating, 0);
                float scale = gun.Kind == WeaponKind.Pistol || gun.Kind == WeaponKind.Uzi ? 2f : 1.3f;
                model.localScale = Vector3.one * scale;
                model.localPosition = Vector3.back * (gun.Muzzle.z * 0.4f * scale);
                return (Object)floating.parent;
            }).ToArray();

            var ammo = new Object[MissionPlan.AmmoCount];
            for (int i = 0; i < ammo.Length; i++)
            {
                Transform floating = Spot("Ammunition", amber);
                Part(floating, Vector3.zero, new Vector3(0.36f, 0.2f, 0.2f), olive);
                Part(floating, Vector3.up * 0.105f, new Vector3(0.38f, 0.03f, 0.22f), olive);
                Part(floating, new Vector3(0f, 0.15f, 0f), new Vector3(0.14f, 0.02f, 0.03f), _metal);
                for (int b = 0; b < 5; b++)
                    for (int side = -1; side <= 1; side += 2) Part(floating, new Vector3(-0.1f + b * 0.05f, 0f, side * 0.102f), new Vector3(0.022f, 0.12f, 0.012f), brass);
                ammo[i] = floating.parent;
            }
            var medkits = new Object[MissionPlan.MedkitCount];
            for (int i = 0; i < medkits.Length; i++)
            {
                Transform floating = Spot("Medical kit", green);
                Part(floating, Vector3.zero, new Vector3(0.44f, 0.32f, 0.16f), white);
                Part(floating, Vector3.up * 0.185f, new Vector3(0.16f, 0.03f, 0.04f), _metal);
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(floating, Vector3.forward * (side * 0.081f), new Vector3(0.2f, 0.06f, 0.006f), cross);
                    Part(floating, Vector3.forward * (side * 0.081f), new Vector3(0.06f, 0.2f, 0.006f), cross);
                }
                medkits[i] = floating.parent;
            }

            var field = root.AddComponent<PickupField>();
            SetArray(field, "weapons", weapons);
            SetArray(field, "ammo", ammo);
            SetArray(field, "medkits", medkits);
            return field;
        }
    }
}
