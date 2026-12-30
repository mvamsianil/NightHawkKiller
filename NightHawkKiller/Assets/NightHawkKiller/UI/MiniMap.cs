using NightHawkKiller.Core;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>
    /// The maze around the player, seen from above. It turns with the player, so up is always straight ahead. What is
    /// too far away to fit stays at the edge, in its direction and a little smaller.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class MiniMap : MonoBehaviour
    {
        private const int CellPixels = 12;
        private const float Reach = 5.5f * BuiltMaze.CellSize; // How far the map shows in each direction.
        private const float Edge = 14f, FarSize = 0.75f;

        private static readonly Color32 Path = new Color32(255, 240, 206, 245);

        [SerializeField] private MazeGame game;
        [SerializeField] private RawImage map;
        [SerializeField] private RectTransform player;
        [SerializeField] private RectTransform exit;
        [SerializeField] private RectTransform[] ninjas;
        [SerializeField] private RectTransform[] weapons;
        [SerializeField] private RectTransform[] medkits;

        private Texture2D _texture;
        private BuiltMaze _drawn;
        private float _scale;
        private Vector2 _middle, _here;
        private float _limit;
        private Quaternion _turn;

        private void OnDestroy() { if (_texture != null) Destroy(_texture); }

        private void LateUpdate()
        {
            if (game.Maze == null) return;
            if (_drawn != game.Maze) Draw(game.Maze);

            Vector3 at = game.Player.transform.position;
            _here = new Vector2(at.x, at.z);
            _turn = Quaternion.Euler(0f, 0f, game.Player.Yaw);
            map.rectTransform.localRotation = _turn;
            map.rectTransform.anchoredPosition = _turn * ((_middle - _here) * _scale);
            Place(exit, game.Exit.transform.position);
            exit.localScale = Vector3.one * (game.Exit.IsOpen ? 1.35f + 0.25f * Mathf.Sin(Time.time * 6f) : 1f);
            for (int i = 0; i < ninjas.Length; i++)
            {
                bool alive = i < game.Squad.Ninjas.Count && game.Squad.Ninjas[i].IsAlive;
                Show(ninjas[i], alive);
                if (alive) Place(ninjas[i], game.Squad.Ninjas[i].transform.position);
            }

            int weapon = 0, medkit = 0;
            foreach (PickupField.Item item in game.Pickups.Items)
            {
                if (item.Kind == PickupKind.Weapon) Mark(weapons, ref weapon, item);
                else if (item.Kind == PickupKind.Medkit) Mark(medkits, ref medkit, item);
            }
            for (; weapon < weapons.Length; weapon++) Show(weapons[weapon], false);
            for (; medkit < medkits.Length; medkit++) Show(medkits[medkit], false);
        }

        private void Mark(RectTransform[] marks, ref int next, PickupField.Item item)
        {
            if (next == marks.Length) return;
            Show(marks[next], true);
            Place(marks[next++], item.Home);
        }

        private static void Show(RectTransform mark, bool visible)
        {
            if (mark.gameObject.activeSelf != visible) mark.gameObject.SetActive(visible);
        }

        private void Place(RectTransform mark, Vector3 at)
        {
            Vector2 spot = _turn * ((new Vector2(at.x, at.z) - _here) * _scale);
            float far = Mathf.Max(Mathf.Abs(spot.x), Mathf.Abs(spot.y)) / _limit;
            mark.anchoredPosition = far > 1f ? spot / far : spot;
            mark.localScale = Vector3.one * (far > 1f ? FarSize : 1f);
        }

        private void Draw(BuiltMaze built)
        {
            _drawn = built;
            MazeLayout maze = built.Maze;
            int width = maze.Width * CellPixels + 2, height = maze.Height * CellPixels + 2;
            if (_texture != null) Destroy(_texture);
            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            // Walls in the colour of the place, and what cannot be walked on in a paler one.
            Color32 wall = game.Scenery.MapColor, outside = Color32.Lerp(wall, Color.white, 0.45f);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = outside;
            for (int cell = 0; cell < maze.Count; cell++)
                if (!maze.IsSolid(cell)) Fill(maze.X(cell) * CellPixels, maze.Y(cell) * CellPixels, CellPixels + 2, CellPixels + 2, Path);
            for (int cell = 0; cell < maze.Count; cell++)
            {
                if (maze.IsSolid(cell)) continue;
                int x = maze.X(cell) * CellPixels, y = maze.Y(cell) * CellPixels;
                for (int dir = 0; dir < 4; dir++)
                {
                    if (maze.Linked(cell, dir)) continue;
                    int dx = MazeLayout.DeltaX(dir), dy = MazeLayout.DeltaY(dir);
                    if (dx != 0) Fill(dx > 0 ? x + CellPixels : x, y, 2, CellPixels + 2, wall);
                    else Fill(x, dy > 0 ? y + CellPixels : y, CellPixels + 2, 2, wall);
                }
            }
            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);

            map.texture = _texture;
            float half = ((RectTransform)map.transform.parent).rect.width * 0.5f;
            _scale = half / Reach;
            _limit = half - Edge;
            player.anchoredPosition = Vector2.zero;
            player.localRotation = Quaternion.identity;
            map.rectTransform.sizeDelta = new Vector2(maze.Width, maze.Height) * (BuiltMaze.CellSize * _scale);
            _middle = new Vector2(maze.Width, maze.Height) * (BuiltMaze.CellSize * 0.5f);

            void Fill(int left, int bottom, int w, int h, Color32 color)
            {
                for (int y = bottom; y < bottom + h; y++)
                    for (int x = left; x < left + w; x++) pixels[y * width + x] = color;
            }
        }
    }
}
