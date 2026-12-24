using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    public enum PickupKind { Weapon, Ammo, Medkit }

    /// <summary>The weapons, ammunition and medical kits lying in the maze. Walking over one takes it.</summary>
    public sealed class PickupField : MonoBehaviour
    {
        private const float Reach = 1.3f;
        private const float NoticeDistance = 6f;

        [Tooltip("One of each, in the order of WeaponKind. The pistol is never found.")]
        [SerializeField] private Transform[] weapons;
        [SerializeField] private Transform[] ammo;
        [SerializeField] private Transform[] medkits;

        private readonly List<Item> _items = new List<Item>();
        private float _clock;

        public sealed class Item
        {
            public PickupKind Kind;
            public WeaponKind Weapon;
            public int Cell;
            public Transform Body;
            public Vector3 Home;
        }

        /// <summary>What still lies in the maze.</summary>
        public IReadOnlyList<Item> Items => _items;
        /// <summary>The weapon close enough to read its name, if any.</summary>
        public Item Nearest { get; private set; }

        public event Action<Item> Taken;

        public void Place(MissionPlan plan, BuiltMaze maze, ICollection<int> collected)
        {
            Clear();
            for (int i = 0; i < plan.WeaponPickups.Count; i++)
                Add(PickupKind.Weapon, plan.WeaponPickups[i], weapons[(int)plan.WeaponKinds[i]], plan.WeaponKinds[i]);
            for (int i = 0; i < plan.AmmoPickups.Count; i++) Add(PickupKind.Ammo, plan.AmmoPickups[i], ammo[i]);
            for (int i = 0; i < plan.Medkits.Count; i++) Add(PickupKind.Medkit, plan.Medkits[i], medkits[i]);

            void Add(PickupKind kind, int cell, Transform body, WeaponKind weapon = WeaponKind.Pistol)
            {
                if (collected.Contains(cell)) return;
                Vector3 home = maze.Center(cell);
                body.position = home;
                body.gameObject.SetActive(true);
                _items.Add(new Item { Kind = kind, Weapon = weapon, Cell = cell, Body = body, Home = home });
            }
        }

        public void Clear()
        {
            foreach (Item item in _items) item.Body.gameObject.SetActive(false);
            _items.Clear();
            Nearest = null;
        }

        /// <summary>Called while the player can act. The first child of each pickup is the part that floats and turns.</summary>
        public void Follow(Vector3 player, float dt)
        {
            _clock += dt;
            Nearest = null;
            float nearest = NoticeDistance;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Item item = _items[i];
                Transform floating = item.Body.GetChild(0);
                floating.localPosition = Vector3.up * (0.95f + 0.06f * Mathf.Sin(_clock * 2.2f + i));
                floating.localRotation = Quaternion.Euler(0f, _clock * 70f + i * 40f, 0f);
                Vector3 to = item.Home - player;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance <= Reach)
                {
                    item.Body.gameObject.SetActive(false);
                    _items.RemoveAt(i);
                    Taken?.Invoke(item);
                }
                else if (item.Kind == PickupKind.Weapon && distance < nearest)
                {
                    nearest = distance;
                    Nearest = item;
                }
            }
        }
    }
}
