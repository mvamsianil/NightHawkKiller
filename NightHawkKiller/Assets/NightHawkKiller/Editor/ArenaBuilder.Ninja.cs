using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Generates the ninjas: one skinned mesh with one material, so each body costs a single draw.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private const string NinjaMeshPath = Generated + "/Ninja.asset";

        // Cells of the outfit texture.
        private const int Skin = 0, SkinShade = 1, Denim = 2, Shirt = 3, Accent = 4, Cap = 5, Hair = 6, EyeWhite = 7,
            Iris = 8, Lips = 9, Leather = 10, Sole = 11, Metal = 12;

        private static Mesh _figure;

        private sealed class Bones
        {
            public Transform Hips, Spine, Head, ArmL, ForeL, ArmR, ForeR, LegL, ShinL, LegR, ShinR;
            public Transform[] All => new[] { Hips, Spine, Head, ArmL, ForeL, ArmR, ForeR, LegL, ShinL, LegR, ShinR };
        }

        private static void NameNinjaLayer()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(Ninja.Layer).stringValue = "Ninja";
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NinjaSquad BuildSquad(PlayerController player, PlayerHealth health, WeaponController weapon,
            Transform view, CharacterController body, ImpactEffects impacts)
        {
            Object[] outfits = Outfits();
            var ninjas = new Object[MissionPlan.EnemyCount];
            for (int i = 0; i < ninjas.Length; i++) ninjas[i] = BuildNinja((Material)outfits[0]);

            var root = new GameObject("NinjaSquad");
            var stars = new Object[16];
            for (int i = 0; i < stars.Length; i++)
            {
                Transform star = new GameObject("Shuriken").transform;
                star.SetParent(root.transform);
                for (int blade = 0; blade < 2; blade++)
                {
                    GameObject part = Box("Blade", star, Vector3.zero, new Vector3(0.24f, 0.015f, 0.05f), _steel, false);
                    part.transform.localRotation = Quaternion.Euler(0f, blade * 90f, 0f);
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                }
                stars[i] = star;
            }
            var pool = root.AddComponent<ShurikenPool>();
            SetArray(pool, "stars", stars);
            Set(pool, "health", health);
            Set(pool, "body", body);
            Set(pool, "impacts", impacts);

            var squad = root.AddComponent<NinjaSquad>();
            SetArray(squad, "ninjas", ninjas);
            SetArray(squad, "outfits", outfits);
            Set(squad, "player", player);
            Set(squad, "health", health);
            Set(squad, "weapon", weapon);
            Set(squad, "view", view);
            Set(squad, "shuriken", pool);
            Set(squad, "ash", Ash());
            return squad;
        }

        private static Object[] Outfits() => new Object[]
        {
            Outfit("NinjaScout", 1, new Color(0.24f, 0.42f, 0.56f), new Color(0.13f, 0.22f, 0.32f), new Color(0.2f, 0.28f, 0.42f), new Color(0.78f, 0.56f, 0.42f), new Color(0.16f, 0.1f, 0.07f)),
            Outfit("NinjaAmbush", 2, new Color(0.34f, 0.4f, 0.22f), new Color(0.2f, 0.24f, 0.14f), new Color(0.24f, 0.29f, 0.36f), new Color(0.6f, 0.41f, 0.29f), new Color(0.07f, 0.055f, 0.05f)),
            Outfit("NinjaHunter", 3, new Color(0.56f, 0.15f, 0.12f), new Color(0.13f, 0.12f, 0.13f), new Color(0.17f, 0.21f, 0.31f), new Color(0.82f, 0.61f, 0.48f), new Color(0.33f, 0.17f, 0.08f)),
            Outfit("NinjaElite", 4, new Color(0.13f, 0.13f, 0.15f), new Color(0.72f, 0.52f, 0.16f), new Color(0.12f, 0.14f, 0.19f), new Color(0.7f, 0.49f, 0.36f), new Color(0.3f, 0.29f, 0.29f))
        };

        /// <summary>Paints the fabric, skin and hair for one archetype: 16 small swatches in one texture.</summary>
        private static Material Outfit(string name, int seed, Color shirt, Color cap, Color denim, Color skin, Color hair)
        {
            const int size = 256, cells = 4, swatch = size / cells;
            var colors = new Color[16];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.gray;
            colors[Skin] = skin;
            colors[SkinShade] = skin * 0.66f;
            colors[Denim] = denim;
            colors[Shirt] = shirt;
            colors[Accent] = Color.Lerp(cap, Color.white, 0.55f);
            colors[Cap] = cap;
            colors[Hair] = hair;
            colors[EyeWhite] = new Color(0.9f, 0.88f, 0.84f);
            colors[Iris] = new Color(0.07f, 0.045f, 0.03f);
            colors[Lips] = Color.Lerp(skin, new Color(0.6f, 0.22f, 0.2f), 0.5f);
            colors[Leather] = new Color(0.2f, 0.125f, 0.075f);
            colors[Sole] = new Color(0.07f, 0.065f, 0.06f);
            colors[Metal] = new Color(0.6f, 0.62f, 0.66f);

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int cell = y / swatch * cells + x / swatch;
                float fine = TileNoise(x, y, size, 128, seed), soft = TileNoise(x, y, size, 24, seed + 9);
                float shade = 1f;
                switch (cell)
                {
                    case Skin: case SkinShade: shade = 0.94f + 0.08f * soft + 0.04f * fine; break;
                    case Denim: shade = 0.72f + 0.3f * soft + ((x + y) % 4 < 2 ? 0.1f : -0.02f) + 0.12f * fine; break;
                    case Shirt: case Cap: shade = 0.84f + 0.16f * soft + (x % 2 == 0 ? 0.05f : 0f) + 0.06f * fine; break;
                    case Hair: shade = 0.7f + 0.65f * TileNoise(x, y / 6, size, 128, seed + 3); break;
                    case Leather: shade = 0.75f + 0.35f * soft + 0.15f * fine; break;
                }
                Color color = colors[cell] * shade;
                color.a = 1f;
                pixels[y * size + x] = color;
            }
            Texture2D texture = SaveTexture(name + "_Color", size, pixels, TextureImporterType.Default);
            return SaveMaterial(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", texture);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.22f);
                m.SetTexture("_EmissionMap", null);
                m.DisableKeyword("_EMISSION");
            });
        }

        private static Transform Bone(string name, Transform parent, float x, float y, float z)
        {
            Transform bone = new GameObject(name) { layer = Ninja.Layer }.transform;
            bone.SetParent(parent, false);
            bone.localPosition = new Vector3(x, y, z);
            return bone;
        }

        /// <summary>The jointed body on its own, for both the game and the menu.</summary>
        private static (NinjaRig rig, Bones bones) BuildFigure(GameObject root, Material material)
        {
            Transform pivot = Bone("Pivot", root.transform, 0f, 0f, 0f);
            var b = new Bones { Hips = Bone("Hips", pivot, 0f, 0.95f, 0f) };
            b.Spine = Bone("Spine", b.Hips, 0f, 0.08f, 0f);
            b.Head = Bone("Head", b.Spine, 0f, 0.47f, 0f);
            b.ArmL = Bone("ArmL", b.Spine, -0.205f, 0.395f, 0f);
            b.ForeL = Bone("ForeL", b.ArmL, 0f, -0.28f, 0f);
            b.ArmR = Bone("ArmR", b.Spine, 0.205f, 0.395f, 0f);
            b.ForeR = Bone("ForeR", b.ArmR, 0f, -0.28f, 0f);
            b.LegL = Bone("LegL", b.Hips, -0.088f, -0.02f, 0f);
            b.ShinL = Bone("ShinL", b.LegL, 0f, -0.43f, 0f);
            b.LegR = Bone("LegR", b.Hips, 0.088f, -0.02f, 0f);
            b.ShinR = Bone("ShinR", b.LegR, 0f, -0.43f, 0f);

            if (_figure == null)
            {
                AssetDatabase.DeleteAsset(NinjaMeshPath);
                _figure = Sculpt(pivot, b);
                AssetDatabase.CreateAsset(_figure, NinjaMeshPath);
            }
            var skinObject = new GameObject("Skin") { layer = Ninja.Layer };
            skinObject.transform.SetParent(pivot, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = _figure;
            skin.bones = b.All;
            skin.rootBone = b.Hips;
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone1;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);

            // Held in the right fist, blade forward.
            Transform knife = Bone("Knife", b.ForeR, -0.005f, -0.315f, 0.01f);
            KnifePart("Handle", knife, new Vector3(0f, 0f, 0f), new Vector3(0.022f, 0.03f, 0.12f), 0f, _grip);
            KnifePart("Guard", knife, new Vector3(0f, 0f, 0.065f), new Vector3(0.016f, 0.06f, 0.012f), 0f, _metal);
            KnifePart("Blade", knife, new Vector3(0f, 0.003f, 0.155f), new Vector3(0.005f, 0.034f, 0.17f), 0f, _steel);
            KnifePart("Tip", knife, new Vector3(0f, 0.003f, 0.24f), new Vector3(0.0045f, 0.024f, 0.024f), 45f, _steel);

            var rig = root.AddComponent<NinjaRig>();
            Set(rig, "pivot", pivot);
            Set(rig, "hips", b.Hips); Set(rig, "spine", b.Spine); Set(rig, "head", b.Head);
            Set(rig, "armL", b.ArmL); Set(rig, "foreL", b.ForeL); Set(rig, "armR", b.ArmR); Set(rig, "foreR", b.ForeR);
            Set(rig, "legL", b.LegL); Set(rig, "shinL", b.ShinL); Set(rig, "legR", b.LegR); Set(rig, "shinR", b.ShinR);
            Set(rig, "knife", knife.gameObject);
            Set(rig, "skin", skin);
            return (rig, b);
        }

        private static Ninja BuildNinja(Material material)
        {
            var root = new GameObject("Ninja") { layer = Ninja.Layer };
            var health = root.AddComponent<Damageable>();
            (NinjaRig rig, Bones b) = BuildFigure(root, material);

            var torso = b.Hips.gameObject.AddComponent<CapsuleCollider>();
            torso.center = new Vector3(0f, -0.12f, 0f);
            torso.radius = 0.26f;
            torso.height = 1.5f;
            Set(b.Hips.gameObject.AddComponent<Hitbox>(), "owner", health);
            var skull = b.Head.gameObject.AddComponent<SphereCollider>();
            skull.center = new Vector3(0f, 0.14f, 0.01f);
            skull.radius = 0.16f;
            var headBox = b.Head.gameObject.AddComponent<Hitbox>();
            Set(headBox, "owner", health);
            Set(headBox, "isHead", true);
            Set(root.AddComponent<AimTarget>(), "aimPoint", Bone("AimPoint", b.Spine, 0f, 0.25f, 0f));

            var voice = root.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.minDistance = 2f;
            voice.maxDistance = 28f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.dopplerLevel = 0f;
            var muffle = root.AddComponent<AudioLowPassFilter>();

            var ninja = root.AddComponent<Ninja>();
            Set(ninja, "rig", rig);
            Set(ninja, "hand", b.ForeR);
            Set(ninja, "voice", voice);
            Set(ninja, "muffle", muffle);
            root.SetActive(false);
            return ninja;
        }

        private static void KnifePart(string name, Transform knife, Vector3 position, Vector3 size, float tilt, Material material)
        {
            GameObject part = Box(name, knife, position, size, material, false);
            part.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            part.layer = Ninja.Layer;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        private static FigureMesh.Ring R(float y, float rx, float rz, float z = 0f, float x = 0f) => new FigureMesh.Ring(y, rx, rz, z, x);

        /// <summary>A bearded man in a cap, T-shirt, jeans and boots, 1.78 m tall.</summary>
        private static Mesh Sculpt(Transform pivot, Bones b)
        {
            var m = new FigureMesh(pivot, b.All);

            // Head: chin, jaw, cheekbones, skull.
            m.Tube(b.Head, Skin, new[]
            {
                R(0.018f, 0.012f, 0.014f, 0.045f), R(0.024f, 0.036f, 0.034f, 0.044f), R(0.045f, 0.056f, 0.058f, 0.03f),
                R(0.075f, 0.067f, 0.077f, 0.018f), R(0.11f, 0.073f, 0.088f, 0.011f), R(0.145f, 0.076f, 0.094f, 0.006f),
                R(0.18f, 0.077f, 0.096f, 0.002f), R(0.215f, 0.07f, 0.088f, -0.002f), R(0.245f, 0.046f, 0.06f, -0.004f), R(0.256f, 0.003f, 0.004f, -0.004f)
            }, 20, 2.15f);
            // Nose, mouth, eyes, brows and ears.
            m.Ellipsoid(b.Head, Skin, new Vector3(0f, 0.133f, 0.099f), new Vector3(0.0085f, 0.025f, 0.011f), new Vector3(-14f, 0f, 0f));
            m.Ellipsoid(b.Head, Skin, new Vector3(0f, 0.114f, 0.108f), new Vector3(0.0125f, 0.0095f, 0.0125f));
            m.Ellipsoid(b.Head, Lips, new Vector3(0f, 0.0815f, 0.099f), new Vector3(0.0215f, 0.0042f, 0.0085f));
            m.Ellipsoid(b.Head, Lips, new Vector3(0f, 0.0745f, 0.0985f), new Vector3(0.0185f, 0.0052f, 0.0085f));
            for (int side = -1; side <= 1; side += 2)
            {
                m.Ellipsoid(b.Head, Skin, new Vector3(side * 0.0115f, 0.1105f, 0.101f), new Vector3(0.0065f, 0.006f, 0.008f), default, 8);
                m.Ellipsoid(b.Head, SkinShade, new Vector3(side * 0.031f, 0.146f, 0.0855f), new Vector3(0.0195f, 0.0125f, 0.0065f), new Vector3(0f, side * 16f, 0f));
                m.Ellipsoid(b.Head, EyeWhite, new Vector3(side * 0.031f, 0.1455f, 0.0875f), new Vector3(0.0145f, 0.0078f, 0.0075f), new Vector3(0f, side * 14f, 0f));
                m.Ellipsoid(b.Head, Iris, new Vector3(side * 0.0305f, 0.1455f, 0.0935f), new Vector3(0.006f, 0.0066f, 0.0028f), new Vector3(0f, side * 10f, 0f));
                m.Ellipsoid(b.Head, Skin, new Vector3(side * 0.031f, 0.1545f, 0.0885f), new Vector3(0.0175f, 0.0042f, 0.009f), new Vector3(12f, side * 14f, 0f));
                m.Ellipsoid(b.Head, Hair, new Vector3(side * 0.0325f, 0.1655f, 0.0905f), new Vector3(0.0205f, 0.0042f, 0.0065f), new Vector3(0f, side * 18f, side * 9f));
                m.Ellipsoid(b.Head, Skin, new Vector3(side * 0.079f, 0.133f, -0.004f), new Vector3(0.0085f, 0.029f, 0.0175f), new Vector3(-8f, side * -18f, side * -7f));
                m.Ellipsoid(b.Head, SkinShade, new Vector3(side * 0.0835f, 0.134f, 0f), new Vector3(0.0062f, 0.019f, 0.0105f), new Vector3(-8f, side * -18f, side * -7f));
                m.Ellipsoid(b.Head, Hair, new Vector3(side * 0.071f, 0.125f, 0.026f), new Vector3(0.006f, 0.055f, 0.016f), new Vector3(-10f, 0f, 0f));
                m.Ellipsoid(b.Head, Hair, new Vector3(side * 0.014f, 0.0925f, 0.098f), new Vector3(0.0185f, 0.0052f, 0.0085f), new Vector3(0f, side * 14f, side * -14f));
            }
            // Full beard: hugs the jaw from ear to ear and stands out at the chin.
            m.Tube(b.Head, Hair, new[]
            {
                R(-0.012f, 0.012f, 0.014f, 0.062f), R(-0.002f, 0.038f, 0.038f, 0.055f), R(0.02f, 0.056f, 0.055f, 0.045f), R(0.045f, 0.066f, 0.07f, 0.032f),
                R(0.066f, 0.0725f, 0.0785f, 0.021f), R(0.084f, 0.0735f, 0.075f, 0.017f), R(0.1f, 0.0725f, 0.066f, 0.015f)
            }, 20, 2.1f, 210f);
            // Short hair under the cap.
            m.Tube(b.Head, Hair, new[]
            {
                R(0.07f, 0.058f, 0.082f, -0.006f), R(0.1f, 0.074f, 0.097f, -0.002f), R(0.15f, 0.08f, 0.102f, -0.001f), R(0.195f, 0.08f, 0.101f, -0.001f)
            }, 16, 2.1f, 190f, Vector3.zero, new Vector3(0f, 180f, 0f));
            // Baseball cap with a curved peak.
            m.Tube(b.Head, Cap, new[]
            {
                R(0.176f, 0.084f, 0.104f, 0.002f), R(0.182f, 0.0865f, 0.1065f, 0.002f), R(0.215f, 0.085f, 0.104f, 0f), R(0.245f, 0.074f, 0.09f, -0.002f),
                R(0.267f, 0.052f, 0.064f, -0.004f), R(0.278f, 0.024f, 0.03f, -0.005f), R(0.281f, 0.002f, 0.002f, -0.005f)
            }, 20);
            m.Ellipsoid(b.Head, Cap, new Vector3(0f, 0.181f, 0.128f), new Vector3(0.074f, 0.0065f, 0.066f), new Vector3(9f, 0f, 0f), 18);
            m.Ellipsoid(b.Head, Accent, new Vector3(0f, 0.281f, -0.005f), new Vector3(0.008f, 0.005f, 0.008f), default, 8);
            m.Ellipsoid(b.Head, Accent, new Vector3(0f, 0.219f, 0.1f), new Vector3(0.024f, 0.014f, 0.005f), new Vector3(-14f, 0f, 0f));

            // Neck, and a fitted T-shirt with a collar.
            m.Tube(b.Spine, Skin, new[] { R(0.4f, 0.064f, 0.062f, -0.004f), R(0.45f, 0.056f, 0.057f, 0.002f), R(0.5f, 0.053f, 0.055f, 0.008f), R(0.56f, 0.052f, 0.054f, 0.014f) });
            m.Tube(b.Spine, Shirt, new[]
            {
                R(-0.055f, 0.152f, 0.108f), R(0f, 0.15f, 0.106f, 0.002f), R(0.07f, 0.151f, 0.108f, 0.004f), R(0.15f, 0.161f, 0.114f, 0.006f),
                R(0.23f, 0.178f, 0.121f, 0.008f), R(0.3f, 0.192f, 0.122f, 0.008f), R(0.355f, 0.204f, 0.11f, 0.004f), R(0.395f, 0.2f, 0.092f, 0f),
                R(0.422f, 0.165f, 0.08f, -0.002f), R(0.442f, 0.112f, 0.072f, -0.001f), R(0.456f, 0.062f, 0.062f, 0f)
            }, 22, 2.5f);
            m.Tube(b.Spine, Cap, new[] { R(0.441f, 0.078f, 0.072f), R(0.45f, 0.076f, 0.0715f), R(0.459f, 0.066f, 0.0655f), R(0.459f, 0.058f, 0.059f) }, 16);
            m.Ellipsoid(b.Spine, Accent, new Vector3(-0.078f, 0.31f, 0.117f), new Vector3(0.027f, 0.027f, 0.006f), new Vector3(-4f, -14f, 0f));
            m.Ellipsoid(b.Spine, Cap, new Vector3(-0.078f, 0.31f, 0.12f), new Vector3(0.017f, 0.017f, 0.006f), new Vector3(-4f, -14f, 0f));

            // Jeans, belt, pockets and a sheath.
            m.Tube(b.Hips, Denim, new[]
            {
                R(-0.13f, 0.03f, 0.04f, -0.008f), R(-0.1f, 0.12f, 0.076f, -0.012f), R(-0.05f, 0.16f, 0.1f, -0.009f), R(0f, 0.161f, 0.112f, -0.003f), R(0.045f, 0.154f, 0.111f)
            }, 20, 2.4f);
            m.Tube(b.Hips, Leather, new[] { R(0.028f, 0.154f, 0.11f), R(0.03f, 0.16f, 0.116f), R(0.062f, 0.159f, 0.115f), R(0.064f, 0.152f, 0.108f) }, 20, 2.4f);
            m.Block(b.Hips, Metal, new Vector3(0f, 0.046f, 0.117f), new Vector3(0.05f, 0.036f, 0.01f));
            m.Block(b.Hips, Leather, new Vector3(0f, 0.046f, 0.12f), new Vector3(0.03f, 0.018f, 0.01f));
            m.Block(b.Hips, Leather, new Vector3(-0.168f, -0.055f, 0.01f), new Vector3(0.018f, 0.17f, 0.045f), new Vector3(8f, 0f, -4f));
            m.Block(b.Hips, Sole, new Vector3(-0.166f, 0.06f, 0.026f), new Vector3(0.02f, 0.08f, 0.026f), new Vector3(8f, 0f, -4f));
            for (int side = -1; side <= 1; side += 2)
                m.Block(b.Hips, Denim, new Vector3(side * 0.07f, -0.035f, -0.12f), new Vector3(0.085f, 0.09f, 0.008f), new Vector3(3f, 0f, side * 3f));

            // Arms: short sleeves over bare arms, and hands with fingers and a thumb.
            foreach ((Transform upper, Transform fore, int side) in new[] { (b.ArmL, b.ForeL, -1), (b.ArmR, b.ForeR, 1) })
            {
                m.Tube(upper, Skin, new[] { R(-0.29f, 0.037f, 0.04f), R(-0.25f, 0.04f, 0.043f), R(-0.18f, 0.047f, 0.051f), R(-0.1f, 0.05f, 0.054f), R(-0.04f, 0.048f, 0.052f) });
                m.Tube(upper, Shirt, new[]
                {
                    R(-0.168f, 0.053f, 0.057f), R(-0.172f, 0.061f, 0.065f), R(-0.15f, 0.061f, 0.065f), R(-0.08f, 0.06f, 0.067f), R(-0.035f, 0.058f, 0.069f),
                    R(-0.005f, 0.05f, 0.064f, 0f, side * -0.006f), R(0.015f, 0.036f, 0.05f, 0f, side * -0.018f), R(0.024f, 0.003f, 0.003f, 0f, side * -0.03f)
                }, 16);
                m.Ellipsoid(fore, Skin, Vector3.zero, new Vector3(0.038f, 0.04f, 0.041f));
                m.Tube(fore, Skin, new[] { R(-0.255f, 0.024f, 0.029f), R(-0.22f, 0.026f, 0.031f), R(-0.15f, 0.036f, 0.039f), R(-0.08f, 0.043f, 0.044f), R(-0.02f, 0.04f, 0.042f), R(0.01f, 0.036f, 0.038f) });
                m.Tube(fore, Leather, new[] { R(-0.235f, 0.027f, 0.032f), R(-0.234f, 0.031f, 0.036f), R(-0.212f, 0.032f, 0.037f), R(-0.211f, 0.028f, 0.033f) });
                if (side < 0) m.Ellipsoid(fore, Metal, new Vector3(-0.033f, -0.223f, 0f), new Vector3(0.006f, 0.017f, 0.017f)); // Watch.
                m.Ellipsoid(fore, Skin, new Vector3(0f, -0.292f, 0.003f), new Vector3(0.0195f, 0.046f, 0.041f));
                for (int finger = 0; finger < 4; finger++)
                {
                    float z = 0.031f - finger * 0.0185f, length = finger == 0 || finger == 2 ? 0.024f : finger == 1 ? 0.026f : 0.019f;
                    // The right hand closes around the knife; the left hangs loosely curled.
                    float curl = side > 0 ? 62f : 24f;
                    m.Ellipsoid(fore, Skin, new Vector3(side * -0.004f, -0.338f, z), new Vector3(0.009f, length, 0.0088f), new Vector3(0f, 0f, side * -curl * 0.4f), 8);
                    m.Ellipsoid(fore, Skin, new Vector3(side * (-0.012f - curl * 0.0002f), -0.338f - length * (side > 0 ? 0.55f : 1.25f), z),
                        new Vector3(0.0082f, length * 0.85f, 0.0082f), new Vector3(0f, 0f, side * -curl), 8);
                }
                m.Ellipsoid(fore, Skin, new Vector3(side * -0.012f, -0.29f, 0.043f), new Vector3(0.011f, 0.03f, 0.011f), new Vector3(-28f, 0f, side * -12f), 8);
                m.Ellipsoid(fore, Skin, new Vector3(side * -0.019f, -0.318f, 0.054f), new Vector3(0.0092f, 0.02f, 0.0095f), new Vector3(-8f, 0f, side * -20f), 8);
            }

            // Legs: jeans with a turned-up cuff over laced boots.
            foreach ((Transform thigh, Transform shin, int side) in new[] { (b.LegL, b.ShinL, -1), (b.LegR, b.ShinR, 1) })
            {
                m.Tube(thigh, Denim, new[]
                {
                    R(-0.455f, 0.054f, 0.06f), R(-0.42f, 0.061f, 0.068f, 0.004f), R(-0.36f, 0.063f, 0.069f, 0.003f), R(-0.25f, 0.071f, 0.079f, 0.002f),
                    R(-0.13f, 0.08f, 0.092f), R(-0.04f, 0.083f, 0.1f), R(0.03f, 0.07f, 0.09f)
                }, 16);
                m.Block(thigh, Denim, new Vector3(side * 0.045f, -0.02f, 0.082f), new Vector3(0.06f, 0.006f, 0.01f), new Vector3(0f, side * 24f, side * 28f));
                m.Tube(shin, Denim, new[]
                {
                    R(-0.31f, 0.055f, 0.06f), R(-0.25f, 0.056f, 0.062f, -0.004f), R(-0.13f, 0.06f, 0.07f, -0.01f), R(-0.04f, 0.058f, 0.066f, -0.002f), R(0.02f, 0.055f, 0.06f)
                }, 16);
                m.Tube(shin, Denim, new[] { R(-0.318f, 0.054f, 0.058f), R(-0.32f, 0.063f, 0.068f), R(-0.284f, 0.063f, 0.068f), R(-0.282f, 0.054f, 0.059f) }, 16);
                m.Tube(shin, Leather, new[] { R(-0.45f, 0.044f, 0.05f), R(-0.41f, 0.047f, 0.056f, 0.004f), R(-0.36f, 0.046f, 0.052f), R(-0.29f, 0.049f, 0.054f) }, 14);
                m.Tube(shin, Leather, new[]
                {
                    R(-0.478f, 0.045f, 0.128f, 0.052f), R(-0.45f, 0.047f, 0.128f, 0.05f), R(-0.425f, 0.045f, 0.105f, 0.036f), R(-0.4f, 0.04f, 0.072f, 0.016f), R(-0.375f, 0.034f, 0.05f, 0.004f)
                }, 18, 2.4f);
                m.Tube(shin, Sole, new[] { R(-0.5f, 0.001f, 0.001f, 0.052f), R(-0.5f, 0.048f, 0.134f, 0.052f), R(-0.474f, 0.05f, 0.136f, 0.052f), R(-0.472f, 0.042f, 0.12f, 0.052f) }, 18, 2.6f);
                for (int lace = 0; lace < 4; lace++)
                    m.Block(shin, Accent, new Vector3(0f, -0.425f + lace * 0.026f, 0.118f - lace * 0.0195f), new Vector3(0.042f, 0.005f, 0.006f), new Vector3(-40f, 0f, lace % 2 == 0 ? 7f : -7f));
            }
            return m.ToMesh("Ninja");
        }
    }
}
