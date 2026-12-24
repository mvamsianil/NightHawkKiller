using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Generates the stand-in ninja: one skinned mesh with one material, so each costs a single draw.
    /// Licensed characters replace it at the vertical slice.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private const string NinjaMeshPath = Generated + "/Ninja.asset";

        // Columns of the palette texture.
        private const int Cloth = 0, Dark = 1, Accent = 2, Skin = 3, Eyes = 4;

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
            var outfits = new Object[]
            {
                Outfit("NinjaScout", new Color(0.16f, 0.2f, 0.27f), new Color(0.35f, 0.62f, 0.75f)),
                Outfit("NinjaAmbush", new Color(0.13f, 0.19f, 0.14f), new Color(0.45f, 0.6f, 0.25f)),
                Outfit("NinjaHunter", new Color(0.24f, 0.11f, 0.11f), new Color(0.85f, 0.28f, 0.16f)),
                Outfit("NinjaElite", new Color(0.1f, 0.09f, 0.12f), new Color(0.92f, 0.7f, 0.25f))
            };
            AssetDatabase.DeleteAsset(NinjaMeshPath);
            Mesh mesh = null;
            var ninjas = new Object[MissionPlan.EnemyCount];
            for (int i = 0; i < ninjas.Length; i++) ninjas[i] = BuildNinja(ref mesh, (Material)outfits[0]);

            var root = new GameObject("NinjaSquad");
            var stars = new Object[16];
            for (int i = 0; i < stars.Length; i++)
            {
                Transform star = new GameObject("Shuriken").transform;
                star.SetParent(root.transform);
                for (int blade = 0; blade < 2; blade++)
                {
                    GameObject part = Box("Blade", star, Vector3.zero, new Vector3(0.24f, 0.015f, 0.05f), _lamp, false);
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

        private static Material Outfit(string name, Color cloth, Color accent)
        {
            const int size = 8;
            Color[] palette = { cloth, cloth * 0.45f, accent, new Color(0.72f, 0.52f, 0.4f), new Color(1f, 0.85f, 0.5f) };
            var color = new Color[size * size];
            var glow = new Color[size * size];
            for (int i = 0; i < color.Length; i++)
            {
                int column = Mathf.Min(i % size, palette.Length - 1);
                color[i] = palette[column];
                color[i].a = 1f;
                glow[i] = column == Eyes ? Color.white : Color.black;
            }
            Texture2D colors = Palette(name + "_Color", size, color), glows = Palette("Ninja_Glow", size, glow);
            return SaveMaterial(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", colors);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.2f);
                m.SetTexture("_EmissionMap", glows);
                m.SetColor("_EmissionColor", accent * 2.2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
        }

        private static Texture2D Palette(string name, int size, Color[] pixels)
        {
            SaveTexture(name, size, pixels, TextureImporterType.Default);
            string path = $"{Generated}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Transform Bone(string name, Transform parent, float x, float y, float z)
        {
            Transform bone = new GameObject(name) { layer = Ninja.Layer }.transform;
            bone.SetParent(parent, false);
            bone.localPosition = new Vector3(x, y, z);
            return bone;
        }

        private static Ninja BuildNinja(ref Mesh mesh, Material material)
        {
            var root = new GameObject("Ninja") { layer = Ninja.Layer };
            var health = root.AddComponent<Damageable>();
            Transform pivot = Bone("Pivot", root.transform, 0f, 0f, 0f);
            var b = new Bones { Hips = Bone("Hips", pivot, 0f, 0.9f, 0f) };
            b.Spine = Bone("Spine", b.Hips, 0f, 0.08f, 0f);
            b.Head = Bone("Head", b.Spine, 0f, 0.53f, 0f);
            b.ArmL = Bone("ArmL", b.Spine, -0.21f, 0.43f, 0f);
            b.ForeL = Bone("ForeL", b.ArmL, 0f, -0.28f, 0f);
            b.ArmR = Bone("ArmR", b.Spine, 0.21f, 0.43f, 0f);
            b.ForeR = Bone("ForeR", b.ArmR, 0f, -0.28f, 0f);
            b.LegL = Bone("LegL", b.Hips, -0.1f, -0.02f, 0f);
            b.ShinL = Bone("ShinL", b.LegL, 0f, -0.43f, 0f);
            b.LegR = Bone("LegR", b.Hips, 0.1f, -0.02f, 0f);
            b.ShinR = Bone("ShinR", b.LegR, 0f, -0.43f, 0f);

            if (mesh == null)
            {
                mesh = NinjaMesh(pivot, b);
                AssetDatabase.CreateAsset(mesh, NinjaMeshPath);
            }
            var skinObject = new GameObject("Skin") { layer = Ninja.Layer };
            skinObject.transform.SetParent(pivot, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = b.All;
            skin.rootBone = b.Hips;
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone1;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);

            Transform sword = Bone("Sword", b.ForeR, 0f, -0.27f, 0.02f);
            SwordPart("Blade", sword, new Vector3(0f, 0f, 0.46f), new Vector3(0.012f, 0.035f, 0.72f), _metal);
            SwordPart("Guard", sword, new Vector3(0f, 0f, 0.09f), new Vector3(0.07f, 0.09f, 0.015f), _lamp);
            SwordPart("Handle", sword, new Vector3(0f, 0f, -0.02f), new Vector3(0.028f, 0.034f, 0.2f), _grip);

            var torso = b.Hips.gameObject.AddComponent<CapsuleCollider>();
            torso.center = new Vector3(0f, -0.12f, 0f);
            torso.radius = 0.26f;
            torso.height = 1.5f;
            Set(b.Hips.gameObject.AddComponent<Hitbox>(), "owner", health);
            var skull = b.Head.gameObject.AddComponent<SphereCollider>();
            skull.center = new Vector3(0f, 0.13f, 0.01f);
            skull.radius = 0.17f;
            var headBox = b.Head.gameObject.AddComponent<Hitbox>();
            Set(headBox, "owner", health);
            Set(headBox, "isHead", true);
            Set(root.AddComponent<AimTarget>(), "aimPoint", Bone("AimPoint", b.Spine, 0f, 0.25f, 0f));

            var rig = root.AddComponent<NinjaRig>();
            Set(rig, "pivot", pivot);
            Set(rig, "hips", b.Hips); Set(rig, "spine", b.Spine); Set(rig, "head", b.Head);
            Set(rig, "armL", b.ArmL); Set(rig, "foreL", b.ForeL); Set(rig, "armR", b.ArmR); Set(rig, "foreR", b.ForeR);
            Set(rig, "legL", b.LegL); Set(rig, "shinL", b.ShinL); Set(rig, "legR", b.LegR); Set(rig, "shinR", b.ShinR);
            Set(rig, "sword", sword.gameObject);
            Set(rig, "skin", skin);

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

        private static void SwordPart(string name, Transform sword, Vector3 position, Vector3 size, Material material)
        {
            GameObject part = Box(name, sword, position, size, material, false);
            part.layer = Ninja.Layer;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        private static Mesh NinjaMesh(Transform pivot, Bones b)
        {
            const PrimitiveType ball = PrimitiveType.Sphere, rod = PrimitiveType.Capsule, box = PrimitiveType.Cube;
            var bones = new List<Transform>(b.All);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();

            void Part(Transform bone, PrimitiveType shape, int color, Vector3 at, Vector3 size, Vector3 turn = default)
            {
                GameObject source = GameObject.CreatePrimitive(shape);
                Mesh piece = source.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(source);
                // Unity's capsule is two units tall; sizes here are true metres.
                if (shape == rod) size.y *= 0.5f;
                Matrix4x4 place = pivot.worldToLocalMatrix * bone.localToWorldMatrix * Matrix4x4.TRS(at, Quaternion.Euler(turn), size);
                Matrix4x4 direction = place.inverse.transpose;
                int first = vertices.Count;
                foreach (Vector3 v in piece.vertices) vertices.Add(place.MultiplyPoint3x4(v));
                foreach (Vector3 n in piece.normals) normals.Add(direction.MultiplyVector(n).normalized);
                for (int i = 0; i < piece.vertexCount; i++)
                {
                    uvs.Add(new Vector2((color + 0.5f) / 8f, 0.5f));
                    weights.Add(new BoneWeight { boneIndex0 = bones.IndexOf(bone), weight0 = 1f });
                }
                foreach (int t in piece.triangles) triangles.Add(first + t);
            }

            Part(b.Hips, ball, Dark, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.26f, 0.24f));
            Part(b.Hips, box, Accent, new Vector3(0f, 0.09f, 0f), new Vector3(0.31f, 0.07f, 0.23f));
            Part(b.Hips, box, Accent, new Vector3(-0.09f, -0.1f, 0.13f), new Vector3(0.05f, 0.3f, 0.015f), new Vector3(-8f, 0f, 6f));
            Part(b.Hips, box, Cloth, new Vector3(0f, -0.12f, 0.1f), new Vector3(0.2f, 0.28f, 0.03f), new Vector3(-6f, 0f, 0f));
            Part(b.Hips, box, Cloth, new Vector3(0f, -0.12f, -0.1f), new Vector3(0.24f, 0.3f, 0.03f), new Vector3(6f, 0f, 0f));

            Part(b.Spine, rod, Cloth, new Vector3(0f, 0.22f, 0f), new Vector3(0.34f, 0.56f, 0.24f));
            Part(b.Spine, ball, Cloth, new Vector3(0f, 0.36f, 0.01f), new Vector3(0.46f, 0.28f, 0.27f));
            Part(b.Spine, box, Dark, new Vector3(0f, 0.24f, 0.125f), new Vector3(0.07f, 0.4f, 0.02f), new Vector3(0f, 0f, 28f));
            Part(b.Spine, box, Dark, new Vector3(0.05f, 0.28f, -0.17f), new Vector3(0.045f, 0.62f, 0.05f), new Vector3(0f, 0f, 38f));
            Part(b.Spine, rod, Accent, new Vector3(0f, 0.5f, 0f), new Vector3(0.21f, 0.14f, 0.2f));
            Part(b.Spine, box, Accent, new Vector3(0.05f, 0.36f, -0.19f), new Vector3(0.09f, 0.34f, 0.02f), new Vector3(14f, 0f, -10f));

            Part(b.Head, ball, Cloth, new Vector3(0f, 0.14f, 0f), new Vector3(0.27f, 0.31f, 0.29f));
            Part(b.Head, box, Skin, new Vector3(0f, 0.16f, 0.118f), new Vector3(0.18f, 0.055f, 0.06f));
            Part(b.Head, box, Eyes, new Vector3(-0.045f, 0.16f, 0.146f), new Vector3(0.045f, 0.016f, 0.012f), new Vector3(0f, 0f, -10f));
            Part(b.Head, box, Eyes, new Vector3(0.045f, 0.16f, 0.146f), new Vector3(0.045f, 0.016f, 0.012f), new Vector3(0f, 0f, 10f));
            Part(b.Head, ball, Dark, new Vector3(0f, 0.08f, 0.04f), new Vector3(0.23f, 0.17f, 0.24f));
            Part(b.Head, box, Accent, new Vector3(0f, 0.215f, 0.01f), new Vector3(0.262f, 0.04f, 0.27f));
            Part(b.Head, box, Accent, new Vector3(-0.04f, 0.13f, -0.17f), new Vector3(0.03f, 0.2f, 0.012f), new Vector3(20f, 0f, 14f));

            foreach (Transform arm in new[] { b.ArmL, b.ArmR })
            {
                Part(arm, ball, Cloth, Vector3.zero, new Vector3(0.17f, 0.17f, 0.17f));
                Part(arm, rod, Cloth, new Vector3(0f, -0.14f, 0f), new Vector3(0.12f, 0.36f, 0.12f));
            }
            foreach (Transform fore in new[] { b.ForeL, b.ForeR })
            {
                Part(fore, rod, Dark, new Vector3(0f, -0.12f, 0f), new Vector3(0.105f, 0.31f, 0.105f));
                Part(fore, box, Accent, new Vector3(0f, -0.2f, 0f), new Vector3(0.1f, 0.025f, 0.1f));
                Part(fore, ball, Skin, new Vector3(0f, -0.28f, 0f), new Vector3(0.085f, 0.1f, 0.085f));
            }
            foreach (Transform leg in new[] { b.LegL, b.LegR })
                Part(leg, rod, Cloth, new Vector3(0f, -0.21f, 0f), new Vector3(0.17f, 0.52f, 0.18f));
            foreach (Transform shin in new[] { b.ShinL, b.ShinR })
            {
                Part(shin, rod, Dark, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.48f, 0.13f));
                Part(shin, box, Dark, new Vector3(0f, -0.41f, 0.05f), new Vector3(0.1f, 0.07f, 0.24f));
            }

            var bind = new Matrix4x4[bones.Count];
            for (int i = 0; i < bind.Length; i++) bind[i] = bones[i].worldToLocalMatrix * pivot.localToWorldMatrix;
            var mesh = new Mesh { name = "Ninja" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
