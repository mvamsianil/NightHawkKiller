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
    /// <summary>The five pop toys, with their rules and models, and what lies in the maze to be picked up.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Pink = Rgb(255, 104, 164), Sunny = Rgb(255, 212, 58), Aqua = Rgb(38, 198, 210), Tangerine = Rgb(255, 144, 44),
            Lilac = Rgb(162, 112, 240), Lime = Rgb(122, 214, 84), SkyBlue = Rgb(70, 170, 255), White = Rgb(255, 255, 255);

        private static Material _plastic;

        private sealed class Toy
        {
            public WeaponKind Kind;
            public string Name;
            public float Damage, PerMinute, Reload, Range, Headshot = 1.5f, HipSpread, AimSpread, Pitch, Yaw, Fov, Noise = 8f;
            public int Magazine, Reserve, Pellets = 1;
            public bool Automatic, Sneaky, Scoped;
            public string Sound;
            // Model: x is the width, y is up and z runs to the mouth of the barrel.
            public readonly ToyMesh Body = new ToyMesh(5f), Slide = new ToyMesh(5f);
            public Vector3 Muzzle, Hip, Cup;
            public float Sight, AimDistance, Travel;
        }

        private static Toy[] Toys() => new[] { PopPistol(), BubblePopper(), ColorBlaster(), RainbowBurst(), MegaPopLauncher() };

        private static Toy PopPistol()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Pistol, Name = "Pop pistol", Damage = 25f, PerMinute = 260f, Magazine = 15, Reserve = 45, Reload = 1.3f, Range = 30f, Sneaky = true,
                HipSpread = 0.8f, AimSpread = 0.2f, Pitch = 1.1f, Yaw = 0.3f, Fov = 46f, Sound = "PopPistol",
                Muzzle = new Vector3(0f, 0.045f, 0.225f), Hip = new Vector3(0.18f, -0.175f, 0.42f), Cup = new Vector3(0f, 0.122f, 0.01f), Sight = 0.185f, AimDistance = 0.46f, Travel = 0.03f
            };
            Handle(t.Body, Pink, -0.055f);
            t.Body.Block(Aqua, new Vector3(0f, 0.045f, -0.005f), new Vector3(0.082f, 0.088f, 0.2f), 0.036f).Ball(Sunny, new Vector3(0f, 0.045f, -0.105f), new Vector3(0.03f, 0.03f, 0.02f));
            Barrel(t.Body, Sunny, 0.045f, 0.08f, 0.225f, 0.034f, 0.05f);
            Holder(t.Body, t.Cup);
            for (int side = -1; side <= 1; side += 2) t.Body.Ball(White, new Vector3(side * 0.04f, 0.05f, 0.03f), new Vector3(0.006f, 0.02f, 0.02f)).Ball(Pink, new Vector3(side * 0.04f, 0.05f, -0.03f), new Vector3(0.006f, 0.014f, 0.014f));
            t.Slide.Band(Tangerine, new Vector3(0f, 0.045f, 0.125f), 0.038f, 0.038f, 0.016f, 0.012f, Forward);
            return t;
        }

        private static Toy BubblePopper()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Uzi, Name = "Bubble popper", Damage = 15f, PerMinute = 480f, Magazine = 30, Reserve = 60, Reload = 1.8f, Range = 20f, Automatic = true, Sneaky = true,
                HipSpread = 2f, AimSpread = 0.7f, Pitch = 0.5f, Yaw = 0.35f, Fov = 46f, Sound = "PopBubble",
                Muzzle = new Vector3(0f, 0.04f, 0.27f), Hip = new Vector3(0.18f, -0.18f, 0.38f), Cup = new Vector3(0f, 0.12f, 0.06f), Sight = 0.19f, AimDistance = 0.44f, Travel = 0.03f
            };
            Handle(t.Body, Sunny, -0.03f);
            t.Body.Block(Pink, new Vector3(0f, 0.04f, 0.02f), new Vector3(0.078f, 0.084f, 0.24f), 0.034f).Ball(Aqua, new Vector3(0f, 0.05f, -0.13f), 0.066f).Band(White, new Vector3(0f, 0.05f, -0.13f), 0.064f, 0.064f, 0.01f, 0.006f, Forward);
            Barrel(t.Body, Aqua, 0.04f, 0.13f, 0.27f, 0.028f, 0.058f);
            Holder(t.Body, t.Cup);
            t.Slide.Ball(Sunny, new Vector3(0f, 0.09f, -0.02f), 0.02f);
            return t;
        }

        private static Toy ColorBlaster()
        {
            var t = new Toy
            {
                Kind = WeaponKind.AssaultRifle, Name = "Color blaster", Damage = 24f, PerMinute = 400f, Magazine = 30, Reserve = 60, Reload = 2f, Range = 35f, Automatic = true, Noise = 14f,
                HipSpread = 1.8f, AimSpread = 0.45f, Pitch = 0.8f, Yaw = 0.4f, Fov = 42f, Sound = "PopBlaster",
                Muzzle = new Vector3(0f, 0.045f, 0.46f), Hip = new Vector3(0.2f, -0.22f, 0.42f), Cup = new Vector3(0f, 0.13f, 0.06f), Sight = 0.2f, AimDistance = 0.4f, Travel = 0.04f
            };
            Handle(t.Body, Lilac, -0.04f);
            t.Body.Block(Lime, new Vector3(0f, 0.045f, 0.03f), new Vector3(0.086f, 0.096f, 0.28f), 0.036f).Limb(Lilac, new Vector3(0f, 0.03f, -0.13f), new Vector3(0f, -0.01f, -0.25f), 0.034f, 0.05f);
            for (int side = -1; side <= 1; side += 2) t.Body.Limb(side < 0 ? Pink : SkyBlue, new Vector3(side * 0.055f, 0.03f, -0.05f), new Vector3(side * 0.055f, 0.03f, 0.1f), 0.03f);
            Barrel(t.Body, Tangerine, 0.045f, 0.16f, 0.46f, 0.032f, 0.052f);
            Holder(t.Body, t.Cup);
            t.Slide.Band(Sunny, new Vector3(0f, 0.045f, 0.24f), 0.037f, 0.037f, 0.03f, 0.013f, Forward).Band(Sunny, new Vector3(0f, 0.045f, 0.34f), 0.037f, 0.037f, 0.016f, 0.01f, Forward);
            return t;
        }

        private static Toy RainbowBurst()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Shotgun, Name = "Rainbow burst", Damage = 14f, Pellets = 7, PerMinute = 75f, Magazine = 6, Reserve = 18, Reload = 2.2f, Range = 10f, Headshot = 1.2f, Noise = 14f,
                HipSpread = 4f, AimSpread = 2.6f, Pitch = 2.6f, Yaw = 0.6f, Fov = 50f, Sound = "PopBurst",
                Muzzle = new Vector3(0f, 0.045f, 0.4f), Hip = new Vector3(0.2f, -0.22f, 0.42f), Cup = new Vector3(0f, 0.126f, 0.02f), Sight = 0.21f, AimDistance = 0.4f, Travel = 0.05f
            };
            Handle(t.Body, SkyBlue, -0.045f);
            t.Body.Block(White, new Vector3(0f, 0.045f, 0.01f), new Vector3(0.09f, 0.092f, 0.22f), 0.038f);
            for (int i = 0; i < 6; i++) t.Body.Band(PopColors.Rainbow[i], new Vector3(0f, 0.045f, 0.13f + i * 0.036f), 0.036f + i * 0.0045f, 0.036f + i * 0.0045f, 0.019f, 0.014f, Forward);
            Barrel(t.Body, Pink, 0.045f, 0.34f, 0.4f, 0.056f, 0.09f);
            Holder(t.Body, t.Cup);
            t.Slide.Limb(Sunny, new Vector3(0f, -0.03f, 0.15f), new Vector3(0f, -0.03f, 0.26f), 0.026f);
            return t;
        }

        private static Toy MegaPopLauncher()
        {
            var t = new Toy
            {
                Kind = WeaponKind.Sniper, Name = "Mega pop launcher", Damage = 130f, PerMinute = 50f, Magazine = 5, Reserve = 15, Reload = 2.4f, Range = 100f, Scoped = true, Noise = 16f,
                HipSpread = 4f, AimSpread = 0.02f, Pitch = 2.6f, Yaw = 0.4f, Fov = 16f, Sound = "PopMega",
                Muzzle = new Vector3(0f, 0.045f, 0.52f), Hip = new Vector3(0.24f, -0.27f, 0.52f), Cup = new Vector3(0f, 0.14f, -0.1f), Sight = 0.17f, AimDistance = 0.34f, Travel = 0.06f
            };
            Handle(t.Body, Tangerine, -0.045f);
            t.Body.Limb(Lilac, new Vector3(0f, 0.045f, -0.2f), new Vector3(0f, 0.045f, 0.2f), 0.06f).Band(Sunny, new Vector3(0f, 0.045f, -0.14f), 0.058f, 0.058f, 0.018f, 0.01f, Forward).Band(Sunny, new Vector3(0f, 0.045f, 0.1f), 0.058f, 0.058f, 0.018f, 0.01f, Forward);
            Barrel(t.Body, Pink, 0.045f, 0.2f, 0.52f, 0.052f, 0.082f);
            // A little telescope.
            t.Body.Limb(Aqua, new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.15f, 0.12f), 0.026f, 0.034f).Limb(White, new Vector3(0f, 0.11f, 0.05f), new Vector3(0f, 0.13f, 0.05f), 0.014f);
            Holder(t.Body, t.Cup);
            t.Slide.Band(Aqua, new Vector3(0f, 0.045f, 0.3f), 0.056f, 0.056f, 0.02f, 0.013f, Forward);
            return t;
        }

        /// <summary>Turns a band so that it goes round the barrel.</summary>
        private static readonly Quaternion Forward = Quaternion.Euler(90f, 0f, 0f);

        private static void Handle(ToyMesh toy, Color color, float z) => toy
            .Block(color, new Vector3(0f, -0.05f, z), new Vector3(0.056f, 0.14f, 0.066f), 0.026f, Quaternion.Euler(14f, 0f, 0f))
            .Limb(White, new Vector3(0f, -0.004f, z + 0.062f), new Vector3(0f, -0.032f, z + 0.054f), 0.0095f)
            .Band(color, new Vector3(0f, -0.016f, z + 0.062f), 0.034f, 0.026f, 0.009f, 0.008f, Quaternion.Euler(0f, 0f, 90f));

        /// <summary>A fat tube with a trumpet mouth, open at the front.</summary>
        private static void Barrel(ToyMesh toy, Color color, float y, float from, float to, float radius, float mouth)
        {
            float length = to - from, inside = mouth * 0.74f;
            toy.Turned(color, new Vector3(0f, y, from), Vector3.forward, 0f, 0f, 0f, radius, length - 0.045f, radius, length - 0.012f, mouth, length, mouth, length, inside, length - 0.02f, inside * 0.8f);
            toy.Turned(Navy, new Vector3(0f, y, to - 0.02f), Vector3.forward, 0f, inside * 0.82f, 0f, 0f);
        }

        /// <summary>A cup on top, in which the next ball sits.</summary>
        private static void Holder(ToyMesh toy, Vector3 cup) => toy
            .Turned(White, cup + Vector3.down * 0.045f, Vector3.up, 0f, 0f, 0f, 0.018f, 0.022f, 0.022f, 0.036f, 0.036f, 0.046f, 0.036f, 0.046f, 0.026f, 0.03f, 0f);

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
            m.SetFloat("_Shine", 0.8f);
            m.SetFloat("_OutlineWidth", 0.0042f);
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
            into.colors = from.colors;
            var coordinates = new List<Vector3>();
            for (int channel = 0; channel < 2; channel++)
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
                Set(model, "aimPosition", new Vector3(0f, -toys[i].Sight, toys[i].AimDistance));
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
            Set(weapon, "magazineSize", t.Magazine);
            Set(weapon, "reloadSeconds", t.Reload);
            Set(weapon, "effectiveRange", t.Range);
            Set(weapon, "headshotMultiplier", t.Headshot);
            Set(weapon, "automatic", t.Automatic);
            Set(weapon, "startingReserve", t.Reserve);
            Set(weapon, "pellets", t.Pellets);
            Set(weapon, "noise", t.Noise);
            Set(weapon, "sneaky", t.Sneaky);
            Set(weapon, "hipSpread", t.HipSpread);
            Set(weapon, "aimSpread", t.AimSpread);
            Set(weapon, "recoilPitch", t.Pitch);
            Set(weapon, "recoilYaw", t.Yaw);
            Set(weapon, "aimFov", t.Fov);
            Set(weapon, "scoped", t.Scoped);
            SetArray(weapon, "shots", Clips(t.Sound, 2));
            Set(weapon, "reload", Clip("Refill"));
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

            Object[] toys = Toys().Select(toy =>
            {
                Transform floating = Spot(toy.Name, amber);
                (Transform model, _, _) = ToyModel(toy, floating, 0);
                float scale = toy.Kind == WeaponKind.Pistol || toy.Kind == WeaponKind.Uzi ? 2.2f : 1.6f;
                model.localScale = Vector3.one * scale;
                model.localPosition = Vector3.back * (toy.Muzzle.z * 0.4f * scale);
                return (Object)floating.parent;
            }).ToArray();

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
            SetArray(field, "weapons", toys);
            SetArray(field, "ammo", Things(MissionPlan.AmmoCount, "Color balls", amber, balls));
            SetArray(field, "medkits", Things(MissionPlan.MedkitCount, "Towel", green, towel));
            return field;
        }
    }
}
