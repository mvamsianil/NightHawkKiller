using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Models and sets up the cartoon ninjas: one skinned mesh for the clothes, with a picture for the face.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private static readonly string[] BoneNames = { "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
            "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR", "TailL", "TailR", "PeaceR" };
        private static readonly int[] BoneParents = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15, 4, 4, 10 };

        /// <summary>A little larger than drawn, so a ninja is 1.7 m to the top of the hood and easy to hit.</summary>
        private const float NinjaScale = 1.12f;

        private static readonly Vector3[] Joints = Array.ConvertAll(new[]
        {
            new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0.45f, 0f), new Vector3(0f, 0.57f, 0f), new Vector3(0f, 0.72f, 0f), new Vector3(0f, 0.76f, 0f),
            new Vector3(-0.19f, 0.665f, 0f), new Vector3(-0.21f, 0.55f, 0f), new Vector3(-0.215f, 0.42f, 0f),
            new Vector3(0.19f, 0.665f, 0f), new Vector3(0.21f, 0.55f, 0f), new Vector3(0.215f, 0.42f, 0f),
            new Vector3(-0.11f, 0.34f, 0f), new Vector3(-0.12f, 0.2f, 0f), new Vector3(-0.12f, 0.08f, 0f),
            new Vector3(0.11f, 0.34f, 0f), new Vector3(0.12f, 0.2f, 0f), new Vector3(0.12f, 0.08f, 0f),
            new Vector3(-0.375f, 1.2f, -0.17f), new Vector3(-0.365f, 1.19f, -0.19f), new Vector3(0.215f, 0.35f, 0f)
        }, j => j * NinjaScale);

        // Scout, Ambush, Hunter, Elite. All wear the same dark clothes; the headband and the belt tell them apart.
        // The skins match the faces in Art/Kids/Faces.png.
        private static readonly Color[] Sashes = { Rgb(36, 190, 214), Rgb(124, 208, 74), Rgb(255, 146, 43), Rgb(168, 108, 244) };
        private static readonly Color[] Skins = { Rgb(255, 212, 178), Rgb(238, 188, 146), Rgb(255, 222, 196), Rgb(198, 140, 100) };
        private static readonly Color Cloth = Rgb(50, 59, 92), ClothLight = Rgb(78, 90, 134), ClothDark = Rgb(36, 41, 68), Ink = Rgb(30, 23, 44);
        private static readonly Color Cream = Rgb(255, 246, 226), Navy = Rgb(62, 56, 122);

        private static Object[] _bodies;
        private static Material[] _ninjaMaterials;
        private static Material _heart;
        private static Mesh _ballMesh;
        private static Material _ballMaterial, _smallBall;

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static void NameNinjaLayer()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(Ninja.Layer).stringValue = "Ninja";
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NinjaSquad BuildSquad(PlayerController player, PlayerHealth health, WeaponController weapon,
            Transform view, CharacterController body, PaintSplats splats)
        {
            var ninjas = new Object[LevelRules.MostNinjas];
            for (int i = 0; i < ninjas.Length; i++) ninjas[i] = BuildNinja();

            var root = new GameObject("NinjaSquad");
            var balls = new Object[36]; // Four volleys of four, twice over.
            for (int i = 0; i < balls.Length; i++) balls[i] = ColorBall("NinjaBall", root.transform, 0.24f, 0);
            var pool = root.AddComponent<NinjaBalls>();
            SetArray(pool, "balls", balls);
            Set(pool, "health", health);
            Set(pool, "body", body);
            Set(pool, "splats", splats);

            var squad = root.AddComponent<NinjaSquad>();
            SetArray(squad, "pool", ninjas);
            SetArray(squad, "bodies", _bodies);
            Set(squad, "player", player);
            Set(squad, "health", health);
            Set(squad, "weapon", weapon);
            Set(squad, "view", view);
            Set(squad, "balls", pool);
            Set(squad, "puff", Puff());
            Set(squad, "sounds", BuildNinjaSounds(root));
            return squad;
        }

        private static Material Toon(string name, Action<Material> setup = null) => SaveMaterial(name, "NightHawkKiller/Toon", m =>
        {
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_VertexColor", 1f);
            setup?.Invoke(m);
        });

        /// <summary>A colour ball that is ready to be tinted, without a collider.</summary>
        private static Renderer ColorBall(string name, Transform parent, float size, int layer)
        {
            var ball = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            ball.transform.SetParent(parent, false);
            ball.transform.localScale = Vector3.one * size;
            ball.GetComponent<MeshFilter>().sharedMesh = _ballMesh;
            var renderer = ball.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _ballMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        private static void CreateBalls()
        {
            _ballMesh = SaveMesh(new ToyMesh(0.7f).Ball(Color.white, Vector3.zero, 0.5f).Build(), "ColorBall");
            _ballMaterial = Toon("ColorBall", m =>
            {
                m.SetFloat("_Shine", 1f);
                m.SetFloat("_OutlineWidth", 0.008f);
            });
            _smallBall = Toon("SmallBall", m =>
            {
                m.SetFloat("_Shine", 1f);
                m.SetFloat("_OutlineWidth", 0.0042f);
            });
        }

        /// <summary>Models the four ninjas: a big round head, a small round body, and large hands and feet.</summary>
        private static void MakeNinjas()
        {
            Material cloth = Toon("NinjaCloth", m =>
            {
                m.SetFloat("_OutlineWidth", 0.013f);
                m.SetColor("_OutlineColor", Ink);
                m.SetColor("_ShadeColor", new Color(0.74f, 0.74f, 0.9f));
            });
            Texture2D faces = KidsArt("Faces");
            Material face = Toon("NinjaFace", m =>
            {
                m.SetTexture("_BaseMap", faces);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            });
            _ninjaMaterials = new[] { cloth, face };
            _heart = Unlit("HeartBubble", Color.white, KidsArt("Heart"));
            _bodies = new Object[Sashes.Length];
            for (int i = 0; i < _bodies.Length; i++) _bodies[i] = SaveMesh(NinjaBody((NinjaKind)i), "Ninja" + (NinjaKind)i + "Body");
        }

        private static Mesh NinjaBody(NinjaKind kind)
        {
            Color sash = Sashes[(int)kind], skin = Skins[(int)kind];
            int B(string bone) => Array.IndexOf(BoneNames, bone);
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * NinjaScale;
            const float k = NinjaScale;
            // Without a line around it, for small details.
            Color Plain(Color color) => new Color(color.r, color.g, color.b, 0f);
            var m = new ToyMesh(2f);

            // A loose jacket that bends softly from the hips to the chest.
            float[] jacket = { 0.335f, 0f, 0.34f, 0.18f, 0.365f, 0.246f, 0.43f, 0.236f, 0.52f, 0.222f, 0.61f, 0.196f, 0.68f, 0.15f, 0.73f, 0.08f, 0.745f, 0f };
            const float deep = 0.82f;
            Vector3 Front(float x, float y)
            {
                float r = 0f;
                for (int i = 0; i + 3 < jacket.Length; i += 2)
                    if (y >= jacket[i] && y <= jacket[i + 2]) r = Mathf.Lerp(jacket[i + 1], jacket[i + 3], Mathf.InverseLerp(jacket[i], jacket[i + 2], y));
                return V(x, y, deep * Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)) + 0.004f);
            }
            void Hem(Vector2 from, Vector2 to, Color color, float width)
            {
                const int pieces = 5;
                for (int i = 0; i < pieces; i++)
                {
                    Vector2 a = Vector2.Lerp(from, to, (float)i / pieces), b = Vector2.Lerp(from, to, (i + 1f) / pieces);
                    m.Limb(Plain(color), Front(a.x, a.y), Front(b.x, b.y), width * k);
                }
            }
            m.Between((B("Hips"), 0.38f * k), (B("Spine"), 0.48f * k), (B("Chest"), 0.6f * k));
            m.Smooth(Cloth, Vector3.zero, new Vector3(k, k, k * deep), Quaternion.identity, jacket);
            Hem(new Vector2(0.105f, 0.705f), new Vector2(0.02f, 0.6f), ClothLight, 0.017f);
            Hem(new Vector2(-0.105f, 0.705f), new Vector2(0.11f, 0.45f), ClothLight, 0.019f);

            // The belt, with a knot and two loose ends.
            m.On(B("Hips")).Band(sash, V(0f, 0.425f, 0f), 0.24f * k, 0.198f * k, 0.042f * k, 0.022f * k);
            m.Block(sash, V(0.035f, 0.33f, 0.232f), V(0.062f, 0.17f, 0.022f), 0.01f * k, Quaternion.Euler(-6f, 0f, 24f));
            m.Block(sash, V(-0.05f, 0.335f, 0.234f), V(0.062f, 0.16f, 0.022f), 0.01f * k, Quaternion.Euler(-6f, 0f, -34f));
            m.Ball(sash, V(-0.005f, 0.425f, 0.225f), V(0.042f, 0.046f, 0.034f));

            foreach (string side in new[] { "L", "R" })
            {
                float x = side == "L" ? -1f : 1f;
                // Wide sleeves, wrapped wrists and bare hands.
                m.On(B("Arm" + side)).Limb(Cloth, V(x * 0.18f, 0.655f, 0f), V(x * 0.21f, 0.55f, 0f), 0.078f * k, 0.09f * k);
                m.On(B("Fore" + side)).Limb(Cloth, V(x * 0.21f, 0.55f, 0f), V(x * 0.213f, 0.515f, 0f), 0.09f * k, 0.088f * k);
                m.Limb(ClothDark, V(x * 0.213f, 0.5f, 0f), V(x * 0.215f, 0.43f, 0f), 0.056f * k, 0.053f * k);
                m.Band(Plain(ClothLight), V(x * 0.214f, 0.445f, 0f), 0.05f * k, 0.05f * k, 0.008f * k, 0.009f * k, Quaternion.Euler(0f, 0f, 14f));
                m.Band(Plain(ClothLight), V(x * 0.214f, 0.418f, 0f), 0.05f * k, 0.05f * k, 0.008f * k, 0.009f * k, Quaternion.Euler(0f, 0f, -10f));
                m.On(B("Hand" + side)).Ball(skin, V(x * 0.215f, 0.36f, 0f), V(0.066f, 0.066f, 0.058f));
                m.Limb(skin, V(x * 0.165f, 0.375f, 0.03f), V(x * 0.17f, 0.335f, 0.05f), 0.024f * k);
                for (int finger = 0; finger < 3; finger++) m.Ball(Plain(skin), V(x * (0.188f + 0.03f * finger), 0.318f + 0.006f * finger, 0.038f), 0.022f * k);

                // Baggy trousers, wrapped shins and sandals with bare toes.
                m.On(B("Leg" + side)).Limb(Cloth, V(x * 0.105f, 0.335f, 0f), V(x * 0.12f, 0.215f, 0f), 0.108f * k, 0.116f * k);
                m.On(B("Shin" + side)).Limb(Cloth, V(x * 0.12f, 0.215f, 0f), V(x * 0.12f, 0.195f, 0f), 0.115f * k, 0.1f * k);
                m.Limb(ClothDark, V(x * 0.12f, 0.15f, 0f), V(x * 0.12f, 0.07f, 0f), 0.069f * k, 0.064f * k);
                m.Band(Plain(ClothLight), V(x * 0.12f, 0.112f, 0f), 0.064f * k, 0.064f * k, 0.008f * k, 0.009f * k, Quaternion.Euler(0f, 0f, 8f));
                m.On(B("Foot" + side)).Ball(ClothDark, V(x * 0.125f, 0.024f, 0.045f), V(0.088f, 0.026f, 0.138f)).Ball(ClothDark, V(x * 0.123f, 0.062f, 0.025f), V(0.074f, 0.054f, 0.098f));
                m.Ball(skin, V(x * 0.1f, 0.058f, 0.128f), 0.031f * k).Ball(skin, V(x * 0.15f, 0.055f, 0.122f), 0.027f * k);
            }
            m.On(B("LegR")).Block(ClothDark, V(0.222f, 0.27f, 0f), V(0.05f, 0.13f, 0.11f), 0.018f * k);

            // Two fingers for the peace sign. They stay hidden in the hand until they are needed.
            m.On(B("PeaceR")).Limb(skin, V(0.2f, 0.335f, 0f), V(0.168f, 0.215f, 0f), 0.026f * k, 0.024f * k).Limb(skin, V(0.23f, 0.335f, 0f), V(0.262f, 0.215f, 0f), 0.026f * k, 0.024f * k);

            // The head is as big as the rest together.
            m.On(B("Head"));
            Vector3 middle = V(0f, 1.1f, 0f), size = V(0.395f, 0.36f, 0.365f);
            m.Ball(Cloth, middle, size);
            m.Face(middle, size * 1.012f, -0.07f * k, 0.3f * k, 0.13f * k);

            // A wide soft cap over a wrapped headband.
            m.Smooth(Cloth, V(0f, 1.235f, -0.01f), new Vector3(k, k, k * 0.94f), Quaternion.Euler(-4f, 0f, -4f),
                0f, 0f, 0f, 0.33f, 0.02f, 0.412f, 0.055f, 0.438f, 0.095f, 0.425f, 0.17f, 0.36f, 0.235f, 0.26f, 0.28f, 0.14f, 0.295f, 0f);
            Quaternion shine = Quaternion.LookRotation(new Vector3(0.5f, 0.78f, 0.62f));
            m.Ball(Plain(ClothLight), V(0.17f, 1.447f, 0.222f), V(0.05f, 0.022f, 0.012f), shine * Quaternion.Euler(0f, 0f, 24f)).Ball(Plain(ClothLight), V(0.262f, 1.395f, 0.222f), V(0.018f, 0.014f, 0.01f), shine);
            const float bandX = 0.388f, bandZ = 0.36f;
            m.Band(sash, V(0f, 1.2f, 0f), bandX * k, bandZ * k, 0.074f * k, 0.026f * k);
            Color metal = kind == NinjaKind.Elite ? Rgb(255, 214, 84) : Rgb(208, 216, 230);
            m.Plate(metal, V(0f, 1.2f, 0f), (bandX + 0.024f) * k, (bandZ + 0.024f) * k, 0.47f, 0.056f * k, 0.014f * k);
            void Stud(float x, float y, float radius)
            {
                float a = x / (bandX + 0.038f);
                var way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                m.Ball(Plain(Ink), V(0f, 1.2f + y, 0f) + new Vector3(way.x * (bandX + 0.038f), 0f, way.z * (bandZ + 0.038f)) * k, V(radius, radius, 0.006f), Quaternion.LookRotation(way));
            }
            // A splat of paint is their sign.
            Stud(0f, 0f, 0.026f);
            for (int drop = 0; drop < 7; drop++)
            {
                float a = drop * Mathf.PI * 2f / 7f, reach = drop % 2 == 0 ? 0.041f : 0.033f;
                Stud(Mathf.Sin(a) * reach, Mathf.Cos(a) * reach, drop % 2 == 0 ? 0.0085f : 0.011f);
            }
            foreach (float x in new[] { -0.165f, 0.165f }) foreach (float y in new[] { -0.032f, 0.032f }) Stud(x, y, 0.0075f);

            // The knot of the headband at the side, and its two ends.
            m.Ball(sash, V(-0.375f, 1.2f, -0.17f), V(0.05f, 0.056f, 0.05f));
            m.On(B("TailL")).Block(sash, V(-0.375f, 1.07f, -0.17f), V(0.105f, 0.25f, 0.024f), 0.011f * k);
            m.On(B("TailR")).Block(sash, V(-0.365f, 1.07f, -0.19f), V(0.095f, 0.23f, 0.024f), 0.011f * k);
            return m.Build(Joints);
        }

        private static Transform Bone(string name, Transform parent, float x, float y, float z)
        {
            Transform bone = new GameObject(name) { layer = Ninja.Layer }.transform;
            bone.SetParent(parent, false);
            bone.localPosition = new Vector3(x, y, z);
            return bone;
        }

        /// <summary>The jointed body on its own, for both the game and the menu.</summary>
        private static (NinjaRig rig, Dictionary<string, Transform> bones) BuildFigure(GameObject root, int kind)
        {
            Transform pivot = Bone("Pivot", root.transform, 0f, 0f, 0f);
            var all = new Transform[BoneNames.Length];
            var bones = new Dictionary<string, Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                int parent = BoneParents[i];
                Vector3 at = parent < 0 ? Joints[i] : Joints[i] - Joints[parent];
                bones[BoneNames[i]] = all[i] = Bone(BoneNames[i], parent < 0 ? pivot : all[parent], at.x, at.y, at.z);
            }

            var skinObject = new GameObject("Skin") { layer = Ninja.Layer };
            skinObject.transform.SetParent(pivot, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = (Mesh)_bodies[kind];
            skin.bones = all;
            skin.rootBone = bones["Hips"];
            skin.sharedMaterials = _ninjaMaterials;
            skin.quality = SkinQuality.Auto;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);

            Renderer ball = ColorBall("Ball", bones["HandR"], 1f, Ninja.Layer);
            Transform holder = Bone("BallHolder", bones["HandR"], 0f, -0.13f, 0.03f);
            holder.localScale = Vector3.one * 0.26f;
            ball.transform.SetParent(holder, false);

            var rig = root.AddComponent<NinjaRig>();
            Set(rig, "pivot", pivot);
            foreach (string joint in new[] { "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR", "TailL", "TailR", "PeaceR" })
                Set(rig, char.ToLowerInvariant(joint[0]) + joint.Substring(1), bones[joint]);
            Set(rig, "ball", ball);
            Set(rig, "skin", skin);

            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bubble.name = "HeartBubble";
            bubble.layer = Ninja.Layer;
            Object.DestroyImmediate(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(root.transform, false);
            var picture = bubble.GetComponent<Renderer>();
            picture.sharedMaterial = _heart;
            picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bubble.SetActive(false);
            Set(rig, "bubble", bubble.transform);
            return (rig, bones);
        }

        private static Ninja BuildNinja()
        {
            var root = new GameObject("Ninja") { layer = Ninja.Layer };
            var health = root.AddComponent<Damageable>();
            (NinjaRig rig, Dictionary<string, Transform> bones) = BuildFigure(root, 0);
            GameObject hips = bones["Hips"].gameObject, head = bones["Head"].gameObject;

            var torso = hips.AddComponent<CapsuleCollider>();
            torso.center = new Vector3(0f, 0.04f, 0f);
            torso.radius = 0.29f;
            torso.height = 0.92f;
            Set(hips.AddComponent<Hitbox>(), "owner", health);
            var skull = head.AddComponent<SphereCollider>();
            skull.center = new Vector3(0f, 0.4f, 0f);
            skull.radius = 0.43f;
            var headBox = head.AddComponent<Hitbox>();
            Set(headBox, "owner", health);
            Set(headBox, "isHead", true);
            Set(root.AddComponent<AimTarget>(), "aimPoint", Bone("AimPoint", bones["Chest"], 0f, 0.14f, 0f));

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
            Set(ninja, "hand", bones["HandR"]);
            Set(ninja, "voice", voice);
            Set(ninja, "muffle", muffle);
            root.SetActive(false);
            return ninja;
        }
    }
}
