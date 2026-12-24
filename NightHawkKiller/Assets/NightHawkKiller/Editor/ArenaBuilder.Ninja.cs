using System;
using System.Collections.Generic;
using System.IO;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Sets up the ninjas: one skinned mesh with one material, so each body costs a single draw.
    /// </summary>
    public static partial class ArenaBuilder
    {
        // The order of the bones in Ninjas.bytes, which tools/build_ninjas.py writes, and the parent of each.
        private static readonly string[] BoneNames = { "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
            "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR" };
        private static readonly int[] BoneParents = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        private static Object[] _bodies, _outfits;
        private static Vector3[] _joints;
        private static Vector3 _gripPoint, _gripWay;

        private static void NameNinjaLayer()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(Ninja.Layer).stringValue = "Ninja";
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NinjaSquad BuildSquad(PlayerController player, PlayerHealth health, WeaponController weapon,
            Transform view, CharacterController body, ImpactEffects impacts)
        {
            var ninjas = new Object[MissionPlan.EnemyCount];
            for (int i = 0; i < ninjas.Length; i++) ninjas[i] = BuildNinja();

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
            SetArray(squad, "outfits", _outfits);
            SetArray(squad, "bodies", _bodies);
            Set(squad, "player", player);
            Set(squad, "health", health);
            Set(squad, "weapon", weapon);
            Set(squad, "view", view);
            Set(squad, "shuriken", pool);
            Set(squad, "ash", Ash());
            return squad;
        }

        /// <summary>Loads the four men: one body mesh and one painted skin each, all on the same skeleton.</summary>
        private static void LoadNinjas()
        {
            using var file = new BinaryReader(File.OpenRead(Root + "/Art/Ninjas/Ninjas.bytes"));
            int boneCount = file.ReadInt32(), count = file.ReadInt32(), indexCount = file.ReadInt32(), men = file.ReadInt32();
            if (boneCount != BoneNames.Length) throw new Exception("Ninjas.bytes has another skeleton");
            Vector3 Point() => new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
            Vector3[] Points(int n) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = Point(); return p; }

            _joints = Points(boneCount);
            _gripPoint = Point();
            _gripWay = Point();
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++) uv[i] = new Vector2(file.ReadSingle(), file.ReadSingle());
            var index = new int[count * 4];
            for (int i = 0; i < index.Length; i++) index[i] = file.ReadInt32();
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
                weights[i] = new BoneWeight
                {
                    boneIndex0 = index[i * 4], boneIndex1 = index[i * 4 + 1], boneIndex2 = index[i * 4 + 2], boneIndex3 = index[i * 4 + 3],
                    weight0 = file.ReadSingle(), weight1 = file.ReadSingle(), weight2 = file.ReadSingle(), weight3 = file.ReadSingle()
                };
            var triangles = new int[indexCount];
            for (int i = 0; i < indexCount; i++) triangles[i] = file.ReadInt32();
            var binds = new Matrix4x4[boneCount];
            for (int i = 0; i < boneCount; i++) binds[i] = Matrix4x4.Translate(-_joints[i]);

            Texture2D folds = Art("Ninja_Normal", TextureImporterType.NormalMap, "Ninjas");
            _bodies = new Object[men];
            _outfits = new Object[men];
            for (int man = 0; man < men; man++)
            {
                string name = "Ninja" + (NinjaKind)man;
                var mesh = new Mesh { vertices = Points(count), normals = Points(count), uv = uv, boneWeights = weights, bindposes = binds, triangles = triangles };
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                MeshLodUtility.GenerateMeshLods(mesh); // Distant ninjas are drawn with fewer triangles.
                _bodies[man] = SaveMesh(mesh, name + "Body");
                Texture2D paint = Art(name + "_Color", TextureImporterType.Default, "Ninjas");
                _outfits[man] = SaveMaterial(name, "Universal Render Pipeline/Lit", m =>
                {
                    m.SetTexture("_BaseMap", paint);
                    m.SetColor("_BaseColor", Color.white);
                    m.SetTexture("_BumpMap", folds);
                    m.EnableKeyword("_NORMALMAP");
                    m.SetFloat("_Smoothness", 0.22f);
                });
            }
        }

        private static Transform Bone(string name, Transform parent, float x, float y, float z)
        {
            Transform bone = new GameObject(name) { layer = Ninja.Layer }.transform;
            bone.SetParent(parent, false);
            bone.localPosition = new Vector3(x, y, z);
            return bone;
        }

        /// <summary>The jointed body on its own, for both the game and the menu.</summary>
        private static (NinjaRig rig, Dictionary<string, Transform> bones) BuildFigure(GameObject root, int man)
        {
            Transform pivot = Bone("Pivot", root.transform, 0f, 0f, 0f);
            var all = new Transform[BoneNames.Length];
            var bones = new Dictionary<string, Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                int parent = BoneParents[i];
                Vector3 at = parent < 0 ? _joints[i] : _joints[i] - _joints[parent];
                bones[BoneNames[i]] = all[i] = Bone(BoneNames[i], parent < 0 ? pivot : all[parent], at.x, at.y, at.z);
            }

            var skinObject = new GameObject("Skin") { layer = Ninja.Layer };
            skinObject.transform.SetParent(pivot, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = (Mesh)_bodies[man];
            skin.bones = all;
            skin.rootBone = bones["Hips"];
            skin.sharedMaterial = (Material)_outfits[man];
            skin.quality = SkinQuality.Auto;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);

            // Held in the right fist.
            Vector3 grip = _gripPoint - _joints[Array.IndexOf(BoneNames, "HandR")];
            Transform knife = Bone("Knife", bones["HandR"], grip.x, grip.y, grip.z);
            knife.localRotation = Quaternion.LookRotation(_gripWay, Vector3.up);
            Material handle = _gunSurfaces[GunMesh.Grip];
            KnifePart("Handle", knife, new Vector3(0f, 0f, 0f), new Vector3(0.022f, 0.028f, 0.12f), 0f, handle);
            KnifePart("Guard", knife, new Vector3(0f, 0f, 0.065f), new Vector3(0.016f, 0.05f, 0.01f), 0f, _metal);
            KnifePart("Blade", knife, new Vector3(0f, 0.003f, 0.155f), new Vector3(0.004f, 0.03f, 0.17f), 0f, _steel);
            KnifePart("Tip", knife, new Vector3(0f, 0.003f, 0.24f), new Vector3(0.0038f, 0.0212f, 0.0212f), 45f, _steel);

            var rig = root.AddComponent<NinjaRig>();
            Set(rig, "pivot", pivot);
            foreach (string joint in new[] { "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR" })
                Set(rig, char.ToLowerInvariant(joint[0]) + joint.Substring(1), bones[joint]);
            Set(rig, "knife", knife.gameObject);
            Set(rig, "skin", skin);
            return (rig, bones);
        }

        private static Ninja BuildNinja()
        {
            var root = new GameObject("Ninja") { layer = Ninja.Layer };
            var health = root.AddComponent<Damageable>();
            (NinjaRig rig, Dictionary<string, Transform> bones) = BuildFigure(root, 0);
            GameObject hips = bones["Hips"].gameObject, head = bones["Head"].gameObject;

            var torso = hips.AddComponent<CapsuleCollider>();
            torso.center = new Vector3(0f, -0.12f, 0f);
            torso.radius = 0.26f;
            torso.height = 1.5f;
            Set(hips.AddComponent<Hitbox>(), "owner", health);
            var skull = head.AddComponent<SphereCollider>();
            skull.center = new Vector3(0f, 0.06f, 0f);
            skull.radius = 0.15f;
            var headBox = head.AddComponent<Hitbox>();
            Set(headBox, "owner", health);
            Set(headBox, "isHead", true);
            Set(root.AddComponent<AimTarget>(), "aimPoint", Bone("AimPoint", bones["Chest"], 0f, 0.02f, 0f));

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

        private static void KnifePart(string name, Transform knife, Vector3 position, Vector3 size, float tilt, Material material)
        {
            GameObject part = Box(name, knife, position, size, material, false);
            part.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            part.layer = Ninja.Layer;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }
}
