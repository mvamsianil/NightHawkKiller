using System.Collections.Generic;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Moves a few real lights to the lanterns nearest the player, fading so none pops in.</summary>
    public sealed class LanternLights : MonoBehaviour
    {
        [SerializeField] private Light[] lights;

        private IReadOnlyList<Vector3> _lanterns;
        private int[] _lit;
        private int[] _wanted;
        private float _flicker;
        private float _intensity;
        private float _unsteady;

        public void Use(IReadOnlyList<Vector3> lanterns, SceneryDefinition scenery)
        {
            _intensity = scenery.LampIntensity;
            _unsteady = scenery.LampStyle == LampStyle.Torch ? 0.1f : 0f; // Only flames flicker.
            _lanterns = lanterns;
            _lit = new int[lights.Length];
            _wanted = new int[lights.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                _lit[i] = -1;
                lights[i].intensity = 0f;
                lights[i].color = scenery.LampColor;
                lights[i].range = scenery.LampRange;
                lights[i].enabled = false;
            }
        }

        public void Follow(Vector3 player)
        {
            if (_lanterns == null) return;
            FindNearest(player);
            _flicker += Time.deltaTime * 6f;
            for (int i = 0; i < lights.Length; i++)
            {
                bool keep = _lit[i] >= 0 && Contains(_wanted, _lit[i]);
                float glow = _intensity * (1f - _unsteady + _unsteady * Mathf.PerlinNoise(_flicker, i * 7.3f));
                lights[i].intensity = Mathf.MoveTowards(lights[i].intensity, keep ? glow : 0f, _intensity * 2f * Time.deltaTime);
                lights[i].enabled = lights[i].intensity > 0.01f;
                if (keep || lights[i].enabled) continue;

                _lit[i] = -1;
                foreach (int candidate in _wanted)
                {
                    if (candidate < 0 || Contains(_lit, candidate)) continue;
                    _lit[i] = candidate;
                    lights[i].transform.position = _lanterns[candidate];
                    break;
                }
            }
        }

        private void FindNearest(Vector3 player)
        {
            for (int slot = 0; slot < _wanted.Length; slot++)
            {
                _wanted[slot] = -1;
                float best = float.MaxValue;
                for (int i = 0; i < _lanterns.Count; i++)
                {
                    float distance = (_lanterns[i] - player).sqrMagnitude;
                    if (distance >= best || Contains(_wanted, i, slot)) continue;
                    best = distance;
                    _wanted[slot] = i;
                }
            }
        }

        private static bool Contains(int[] items, int value, int count = -1)
        {
            if (count < 0) count = items.Length;
            for (int i = 0; i < count; i++) if (items[i] == value) return true;
            return false;
        }
    }
}
