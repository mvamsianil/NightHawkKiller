using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>The two pop toys, with their rules and models, and what lies in the maze to be picked up.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Pink = Rgb(255, 104, 164), Sunny = Rgb(255, 212, 58), Aqua = Rgb(38, 198, 210), Tangerine = Rgb(255, 144, 44),
            Lilac = Rgb(162, 112, 240), Lime = Rgb(122, 214, 84), SkyBlue = Rgb(70, 170, 255), White = Rgb(255, 255, 255);

        private static Material _plastic;

        private sealed class Toy
        {
            public WeaponKind Kind;
            public string Name;
            public float Damage, PerMinute, Range, Headshot = 1.5f, Spread, Pitch, Yaw, Noise = 8f;
            public int Balls, Bucket;
            public bool Automatic, Sneaky;
            public string Sound;
            // Model: x is the width, y is up and z runs to the mouth of the barrel.
            public readonly ToyMesh Body = new ToyMesh(5f), Slide = new ToyMesh(5f);
            public Vector3 Muzzle, Hip, Cup;
            public float Travel, BallSize;
        }

        private static Toy[] Toys() => new[] { PopPistol(), ColorBlaster() };

        // Deep, rich colours for the body and one hot accent, like good sports gear. The orange mouth is what marks a toy.
        private static readonly Color Royal = Rgb(44, 92, 206), Indigo = Rgb(58, 62, 132), IndigoDark = Rgb(40, 42, 92), Ember = Rgb(255, 112, 40), EmberDark = Rgb(214, 78, 24),
            Teal = Rgb(20, 168, 180), TealDark = Rgb(12, 122, 140), Pearl = Rgb(238, 242, 250);

        /// <summary>The same colour for a small detail that needs no line around it.</summary>
        private static Color Fine(Color color) => new Color(color.r, color.g, color.b, 0f);

        private static Toy PopPistol()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Pistol, Name = "Pop pistol", Damage = 25f, PerMinute = 260f, Balls = 60, Bucket = 15, Range = 30f, Sneaky = true,
                Spread = 0.6f, Pitch = 1.1f, Yaw = 0.3f, Sound = "PopPistol",
                Muzzle = new Vector3(0f, 0.058f, 0.185f), Hip = new Vector3(0.165f, -0.165f, 0.4f), Cup = new Vector3(0f, 0.081f, 0.028f), BallSize = 0.5f, Travel = 0.03f
            };
            // The handle, with a grip panel on each side and a foot.
            t.Body.Slab(Indigo, 0f, 0.021f, 0.008f, -0.012f, 0.012f, -0.022f, -0.03f, -0.042f, -0.112f, -0.098f, -0.112f, -0.088f, -0.05f, -0.092f, -0.012f, -0.112f, 0.004f, -0.106f, 0.014f)
                .Slab(Ember, 0f, 0.0235f, 0.007f, -0.038f, -0.112f, -0.042f, -0.126f, -0.106f, -0.126f, -0.104f, -0.112f);
            for (int side = -1; side <= 1; side += 2)
            {
                t.Body.Slab(IndigoDark, side * 0.02f, 0.004f, 0.002f, -0.034f, -0.022f, -0.05f, -0.098f, -0.088f, -0.098f, -0.078f, -0.046f, -0.08f, -0.022f);
                for (int i = 0; i < 5; i++) t.Body.Slab(Fine(Royal), side * 0.0235f, 0.0018f, 0.001f, -0.041f - i * 0.0036f, -0.036f - i * 0.013f, -0.078f - i * 0.0016f, -0.036f - i * 0.013f, -0.078f - i * 0.0016f, -0.041f - i * 0.013f, -0.041f - i * 0.0036f, -0.041f - i * 0.013f);
            }
            // The frame under the slide, the guard and the trigger.
            t.Body.Slab(Indigo, 0f, 0.02f, 0.006f, 0.142f, 0.036f, 0.142f, 0.018f, 0.128f, 0.01f, 0.055f, 0.008f, -0.02f, 0.002f, -0.1f, 0.006f, -0.1f, 0.036f)
                .Slab(Fine(Royal), 0f, 0.0212f, 0.001f, 0.132f, 0.021f, 0.132f, 0.016f, 0.066f, 0.014f, 0.066f, 0.019f);
            Guard(t.Body, Indigo, new Vector2(0.056f, 0.008f), new Vector2(0.058f, -0.022f), new Vector2(0.044f, -0.036f), new Vector2(0.004f, -0.038f), new Vector2(-0.022f, -0.03f));
            t.Body.Slab(Ember, 0f, 0.0055f, 0.002f, 0.022f, 0.004f, 0.012f, -0.012f, 0.018f, -0.027f, 0.011f, -0.029f, 0.002f, -0.012f, 0.006f, 0.004f);
            Tube(t.Body, Ember, 0.058f, 0.11f, 0.185f, 0.0165f, 0.0105f);
            // The slide, with a window for the next ball, grooves at the back and three sights.
            t.Slide.Slab(Royal, 0f, 0.0225f, 0.008f, 0.158f, 0.04f, 0.158f, 0.068f, 0.146f, 0.082f, -0.098f, 0.082f, -0.106f, 0.074f, -0.106f, 0.036f, 0.15f, 0.036f);
            for (int side = -1; side <= 1; side += 2)
            {
                t.Slide.Slab(Fine(Pearl), side * 0.0222f, 0.0012f, 0.0006f, 0.148f, 0.052f, 0.152f, 0.056f, -0.044f, 0.056f, -0.044f, 0.052f);
                for (int i = 0; i < 6; i++) t.Slide.Slab(Fine(IndigoDark), side * 0.0222f, 0.0014f, 0.0007f, -0.056f - i * 0.0075f, 0.042f, -0.052f - i * 0.0075f, 0.073f, -0.055f - i * 0.0075f, 0.073f, -0.059f - i * 0.0075f, 0.042f);
                t.Slide.Slab(IndigoDark, side * 0.0095f, 0.005f, 0.0015f, -0.084f, 0.08f, -0.084f, 0.095f, -0.098f, 0.095f, -0.1f, 0.08f).Ball(Fine(Pearl), new Vector3(side * 0.0095f, 0.0885f, -0.0985f), new Vector3(0.0028f, 0.0028f, 0.0014f));
            }
            t.Slide.Slab(IndigoDark, 0f, 0.0035f, 0.0012f, 0.142f, 0.08f, 0.138f, 0.095f, 0.128f, 0.093f, 0.122f, 0.08f).Ball(Fine(Ember), new Vector3(0f, 0.09f, 0.1265f), new Vector3(0.0032f, 0.0032f, 0.002f));
            Port(t.Slide, t.Cup, IndigoDark, 0.0165f);
            return t;
        }

        private static Toy ColorBlaster()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Blaster, Name = "Color blaster", Damage = 24f, PerMinute = 400f, Balls = 90, Bucket = 30, Range = 35f, Automatic = true, Noise = 14f,
                Spread = 1f, Pitch = 0.8f, Yaw = 0.4f, Sound = "PopBlaster",
                Muzzle = new Vector3(0f, 0.046f, 0.49f), Hip = new Vector3(0.17f, -0.2f, 0.36f), Cup = new Vector3(0f, 0.09f, 0.022f), BallSize = 0.52f, Travel = 0.045f
            };
            // The shoulder stock, thinner at the neck.
            t.Body.Slab(Ember, 0f, 0.019f, 0.009f, -0.115f, 0.052f, -0.16f, 0.048f, -0.275f, 0.036f, -0.28f, -0.066f, -0.262f, -0.07f, -0.17f, 0f, -0.115f, 0.006f)
                .Slab(IndigoDark, 0f, 0.0205f, 0.006f, -0.274f, 0.04f, -0.292f, 0.038f, -0.296f, -0.07f, -0.276f, -0.07f);
            for (int side = -1; side <= 1; side += 2) t.Body.Slab(Fine(EmberDark), side * 0.0186f, 0.0012f, 0.0006f, -0.176f, 0.032f, -0.258f, 0.022f, -0.26f, -0.034f, -0.25f, -0.036f, -0.184f, 0.012f);
            // The body, a ribbed cover on top and the selector on its side.
            t.Body.Slab(Indigo, 0f, 0.0215f, 0.005f, 0.112f, 0.062f, 0.112f, 0.004f, -0.05f, 0.002f, -0.124f, 0.01f, -0.124f, 0.062f)
                .Slab(Royal, 0f, 0.0195f, 0.012f, 0.078f, 0.058f, 0.078f, 0.084f, 0.066f, 0.091f, -0.1f, 0.089f, -0.12f, 0.078f, -0.124f, 0.058f);
            for (int i = 0; i < 4; i++) t.Body.Slab(Fine(Indigo), 0f, 0.0208f, 0.012f, -0.03f - i * 0.02f, 0.05f, -0.03f - i * 0.02f, 0.0922f, -0.036f - i * 0.02f, 0.0922f, -0.036f - i * 0.02f, 0.05f);
            for (int side = -1; side <= 1; side += 2)
                t.Body.Slab(Fine(Pearl), side * 0.0213f, 0.0012f, 0.0006f, 0.1f, 0.05f, 0.1f, 0.045f, -0.112f, 0.045f, -0.112f, 0.05f).Slab(IndigoDark, side * 0.022f, 0.002f, 0.001f, -0.03f, 0.034f, -0.034f, 0.024f, -0.1f, 0.02f, -0.106f, 0.028f, -0.1f, 0.036f)
                    .Ball(Fine(Ember), new Vector3(side * 0.0232f, 0.028f, -0.095f), new Vector3(0.002f, 0.005f, 0.005f));
            // The handle, the guard and the trigger.
            t.Body.Slab(Ember, 0f, 0.0185f, 0.009f, -0.046f, 0.008f, -0.062f, -0.03f, -0.092f, -0.108f, -0.132f, -0.102f, -0.106f, -0.03f, -0.1f, 0.008f);
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 4; i++) t.Body.Slab(Fine(EmberDark), side * 0.0182f, 0.0014f, 0.0007f, -0.074f - i * 0.0058f, -0.034f - i * 0.0155f, -0.101f - i * 0.0056f, -0.029f - i * 0.0155f, -0.103f - i * 0.0056f, -0.034f - i * 0.0155f, -0.076f - i * 0.0058f, -0.039f - i * 0.0155f);
            Guard(t.Body, IndigoDark, new Vector2(0.034f, 0.004f), new Vector2(0.032f, -0.026f), new Vector2(0.018f, -0.036f), new Vector2(-0.044f, -0.036f), new Vector2(-0.066f, -0.028f));
            t.Body.Slab(Pearl, 0f, 0.0055f, 0.002f, -0.012f, 0.004f, -0.02f, -0.012f, -0.014f, -0.026f, -0.021f, -0.028f, -0.031f, -0.012f, -0.028f, 0.004f);
            // The curved magazine, which everyone knows this shape by.
            var curve = new List<float>();
            Vector2 Bend(float along, bool front)
            {
                float a = along * 0.92f, radius = front ? 0.205f : 0.262f; // Around a point far in front of it.
                return new Vector2(0.302f - radius * Mathf.Cos(a), 0.006f - radius * Mathf.Sin(a) * 0.92f);
            }
            for (int i = 0; i <= 8; i++) { Vector2 p = Bend(i / 8f, true); curve.Add(p.x); curve.Add(p.y); }
            for (int i = 8; i >= 0; i--) { Vector2 p = Bend(i / 8f, false); curve.Add(p.x); curve.Add(p.y); }
            t.Body.Slab(Teal, 0f, 0.0155f, 0.006f, curve.ToArray());
            for (int side = -1; side <= 1; side += 2)
                for (int i = 1; i < 6; i++)
                {
                    Vector2 a = Vector2.Lerp(Bend(i / 6.4f + 0.06f, true), Bend(i / 6.4f + 0.06f, false), 0.14f), b = Vector2.Lerp(Bend(i / 6.4f + 0.06f, true), Bend(i / 6.4f + 0.06f, false), 0.86f);
                    t.Body.Limb(Fine(TealDark), new Vector3(side * 0.0152f, a.y, a.x), new Vector3(side * 0.0152f, b.y, b.x), 0.0026f);
                }
            // The front handguard in two halves, the barrel, the sights and the mouth.
            t.Body.Slab(Ember, 0f, 0.0245f, 0.011f, 0.112f, 0.052f, 0.112f, 0.004f, 0.15f, -0.004f, 0.25f, 0.002f, 0.268f, 0.012f, 0.268f, 0.052f).Slab(Ember, 0f, 0.0175f, 0.009f, 0.128f, 0.06f, 0.128f, 0.088f, 0.248f, 0.084f, 0.248f, 0.06f);
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) t.Body.Slab(Fine(EmberDark), side * 0.0244f, 0.0014f, 0.0007f, 0.14f, 0.038f - i * 0.0125f, 0.248f, 0.038f - i * 0.0125f, 0.248f, 0.033f - i * 0.0125f, 0.14f, 0.033f - i * 0.0125f);
            t.Body.Slab(IndigoDark, 0f, 0.0205f, 0.004f, 0.106f, 0.06f, 0.106f, 0.09f, 0.112f, 0.1f, 0.124f, 0.1f, 0.13f, 0.06f).Slab(IndigoDark, 0f, 0.021f, 0.005f, 0.262f, 0.008f, 0.262f, 0.086f, 0.282f, 0.08f, 0.284f, 0.012f)
                .Limb(Indigo, new Vector3(0f, 0.046f, 0.27f), new Vector3(0f, 0.046f, 0.45f), 0.0125f).Limb(Royal, new Vector3(0f, 0.072f, 0.27f), new Vector3(0f, 0.072f, 0.34f), 0.0095f)
                .Slab(IndigoDark, 0f, 0.013f, 0.004f, 0.33f, 0.032f, 0.33f, 0.082f, 0.345f, 0.082f, 0.352f, 0.032f)
                .Slab(IndigoDark, 0f, 0.0145f, 0.004f, 0.4f, 0.03f, 0.402f, 0.07f, 0.41f, 0.096f, 0.42f, 0.096f, 0.428f, 0.07f, 0.43f, 0.03f).Ball(Fine(Pearl), new Vector3(0f, 0.09f, 0.4095f), new Vector3(0.004f, 0.004f, 0.002f));
            for (int side = -1; side <= 1; side += 2) t.Body.Slab(IndigoDark, side * 0.013f, 0.0028f, 0.0012f, 0.106f, 0.096f, 0.108f, 0.108f, 0.12f, 0.108f, 0.124f, 0.096f);
            Tube(t.Body, Ember, 0.046f, 0.436f, 0.49f, 0.0195f, 0.012f);
            Port(t.Body, t.Cup, IndigoDark, 0.0175f);
            // The handle on the right that jumps back with every ball.
            t.Slide.Limb(Pearl, new Vector3(0.018f, 0.06f, 0.05f), new Vector3(0.044f, 0.063f, 0.052f), 0.0065f);
            return t;
        }

        /// <summary>The loop in front of the trigger.</summary>
        private static void Guard(ToyMesh toy, Color color, params Vector2[] line)
        {
            for (int i = 0; i + 1 < line.Length; i++) toy.Limb(color, new Vector3(0f, line[i].y, line[i].x), new Vector3(0f, line[i + 1].y, line[i + 1].x), 0.0052f);
        }

        /// <summary>A mouth with a rim, open at the front.</summary>
        private static void Tube(ToyMesh toy, Color color, float y, float from, float to, float radius, float inside)
        {
            float length = to - from;
            toy.Turned(color, new Vector3(0f, y, from), Vector3.forward, 0f, 0f, 0f, radius, length - 0.003f, radius, length, radius - 0.003f, length, inside, length - 0.03f, inside)
                .Turned(Fine(IndigoDark), new Vector3(0f, y, to - 0.028f), Vector3.forward, 0f, inside, 0f, 0f);
        }

        /// <summary>A round window in the top, in which half of the next ball can be seen.</summary>
        private static void Port(ToyMesh toy, Vector3 at, Color color, float radius) =>
            toy.Turned(color, at + Vector3.down * 0.004f, Vector3.up, 0f, radius + 0.003f, 0.006f, radius + 0.002f, 0.0072f, radius, 0.0072f, radius - 0.0025f, 0.003f, radius - 0.003f, 0.003f, 0f);

        private static GameObject ToyPart(string name, Transform parent, Mesh mesh, int layer)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _plastic;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        private static void CreatePlastic() => _plastic = Toon("ToyPlastic", m =>
        {
            m.SetFloat("_Shine", 0.55f);
            m.SetFloat("_Soft", 0.55f);
            m.SetFloat("_OutlineWidth", 0.0024f);
        });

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
            Refill(old, mesh);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(old);
            return old;
        }

        /// <summary>Part by part, because copying one jointed mesh over another as a whole mixes up their corners.</summary>
        private static void Refill(Mesh into, Mesh from)
        {
            into.Clear();
            into.indexFormat = from.indexFormat;
            into.vertices = from.vertices;
            into.normals = from.normals;
            into.tangents = from.tangents;
            into.colors = from.colors;
            var coordinates = new List<Vector3>();
            for (int channel = 0; channel < 3; channel++)
            {
                from.GetUVs(channel, coordinates);
                into.SetUVs(channel, coordinates);
            }
            into.bindposes = from.bindposes;
            into.boneWeights = from.boneWeights;
            into.subMeshCount = from.subMeshCount;
            for (int part = 0; part < from.subMeshCount; part++) into.SetTriangles(from.GetTriangles(part), part);
            into.RecalculateBounds();
        }

        /// <summary>The toy, the part that bounces when it pops, and the ball on top.</summary>
        private static (Transform root, Transform slide, Renderer ball) ToyModel(Toy toy, Transform parent, int layer)
        {
            Transform root = new GameObject(toy.Name) { layer = layer }.transform;
            root.SetParent(parent, false);
            ToyPart("Body", root, SaveMesh(toy.Body.Build(), "Toy" + toy.Kind), layer);
            Transform slide = ToyPart("Slide", root, SaveMesh(toy.Slide.Build(), "Toy" + toy.Kind + "Slide"), layer).transform;
            Renderer ball = ColorBall("NextBall", root, 0.062f, layer);
            ball.transform.localPosition = toy.Cup;
            ball.transform.localScale *= toy.BallSize;
            ball.sharedMaterial = _smallBall;
            return (root, slide, ball);
        }

        private static Object[] HeldToys(Transform hand)
        {
            Toy[] toys = Toys();
            var models = new Object[toys.Length];
            for (int i = 0; i < toys.Length; i++)
            {
                (Transform root, Transform slide, Renderer ball) = ToyModel(toys[i], hand, PlayerLayer);
                var model = root.gameObject.AddComponent<WeaponModel>();
                Set(model, "hipPosition", toys[i].Hip);
                Set(model, "muzzle", toys[i].Muzzle);
                Set(model, "slide", slide);
                Set(model, "slideTravel", toys[i].Travel);
                Set(model, "nextBall", ball);
                root.gameObject.SetActive(i == 0);
                models[i] = model;
            }
            return models;
        }

        private static Object[] Arsenal() => Toys().Select(t =>
        {
            Directory.CreateDirectory(Root + "/Data");
            var weapon = SaveObject<WeaponDefinition>($"{Root}/Data/{t.Kind}.asset");
            Set(weapon, "displayName", t.Name);
            Set(weapon, "damage", t.Damage);
            Set(weapon, "roundsPerMinute", t.PerMinute);
            Set(weapon, "effectiveRange", t.Range);
            Set(weapon, "headshotMultiplier", t.Headshot);
            Set(weapon, "automatic", t.Automatic);
            Set(weapon, "balls", t.Balls);
            Set(weapon, "bucket", t.Bucket);
            Set(weapon, "noise", t.Noise);
            Set(weapon, "sneaky", t.Sneaky);
            Set(weapon, "spread", t.Spread);
            Set(weapon, "recoilPitch", t.Pitch);
            Set(weapon, "recoilYaw", t.Yaw);
            SetArray(weapon, "shots", Clips(t.Sound, 2));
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

        private static NinjaSounds BuildNinjaSounds(GameObject root)
        {
            var sounds = root.AddComponent<NinjaSounds>();
            foreach ((string field, string clip) in new[] { ("notice", "NinjaNotice"), ("surprise", "NinjaSurprise"), ("windup", "NinjaWindup"), ("toss", "NinjaThrow"), ("tagged", "NinjaTagged"), ("puff", "Puff"), ("hum", "NinjaHum") })
                Set(sounds, field, Clip(clip));
            SetArray(sounds, "giggles", Clips("Giggle", 4));
            return sounds;
        }

        // Pickups

        private static PickupField BuildPickups()
        {
            var root = new GameObject("Pickups");
            Material amber = Unlit("PickupAmber", Sunny, _ring.texture), green = Unlit("PickupGreen", White, _ring.texture);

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

            Object Blaster()
            {
                Toy toy = ColorBlaster();
                Transform floating = Spot(toy.Name, amber);
                (Transform model, _, _) = ToyModel(toy, floating, 0);
                const float scale = 1.7f;
                model.localScale = Vector3.one * scale;
                model.localPosition = Vector3.back * (toy.Muzzle.z * 0.4f * scale);
                return floating.parent;
            }

            // A bucket full of balls.
            var bucket = new ToyMesh().Turned(Aqua, new Vector3(0f, -0.17f, 0f), Vector3.up, 0f, 0f, 0f, 0.14f, 0.26f, 0.19f, 0.26f, 0.21f, 0.3f, 0.21f, 0.3f, 0.18f, 0.24f, 0.17f, 0.24f, 0f)
                .Band(White, new Vector3(0f, -0.06f, 0f), 0.162f, 0.162f, 0.022f, 0.006f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 at = Quaternion.Euler(0f, i * 51f, 0f) * new Vector3(0f, 0f, i < 7 ? 0.115f : 0.03f);
                bucket.Ball(PopColors.Rainbow[i % PopColors.Rainbow.Length], at + Vector3.up * (i < 7 ? 0.11f : 0.19f), 0.066f);
            }
            Mesh balls = SaveMesh(bucket.Build(), "PropBucket");
            // A rolled towel with stripes.
            var roll = new ToyMesh().Turned(White, new Vector3(-0.24f, 0f, 0f), Vector3.right, 0f, 0f, 0f, 0.11f, 0.02f, 0.13f, 0.46f, 0.13f, 0.48f, 0.11f, 0.48f, 0f);
            for (int i = 0; i < 3; i++) roll.Band(i == 1 ? SkyBlue : Pink, new Vector3(-0.14f + i * 0.14f, 0f, 0f), 0.13f, 0.13f, 0.026f, 0.005f, Quaternion.Euler(0f, 0f, 90f));
            for (int side = -1; side <= 1; side += 2) roll.Band(SkyBlue, new Vector3(side * 0.242f, 0f, 0f), 0.06f, 0.06f, 0.006f, 0.008f, Quaternion.Euler(0f, 0f, 90f));
            Mesh towel = SaveMesh(roll.Build(), "PropTowel");

            Object[] Things(int count, string name, Material ring, Mesh mesh)
            {
                var things = new Object[count];
                for (int i = 0; i < count; i++)
                {
                    Transform floating = Spot(name, ring);
                    ToyPart("Model", floating, mesh, 0).GetComponent<Renderer>().sharedMaterial = _garden;
                    things[i] = floating.parent;
                }
                return things;
            }

            var field = root.AddComponent<PickupField>();
            Set(field, "blaster", Blaster());
            SetArray(field, "ammo", Things(LevelRules.MostBuckets, "Color balls", amber, balls));
            SetArray(field, "medkits", Things(LevelRules.MostTowels, "Towel", green, towel));
            return field;
        }
    }
}
