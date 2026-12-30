using NightHawkKiller.Core;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>The maze from above, north up: the player, every living ninja, what can be picked up, and the exit.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class MiniMap : MonoBehaviour
    {
        private const int CellPixels = 12;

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
        private Vector2 _middle;

        private void OnDestroy() { if (_texture != null) Destroy(_texture); }

        private void LateUpdate()
        {
            if (game.Maze == null) return;
            if (_drawn != game.Maze) Draw(game.Maze);

            Place(player, game.Player.transform.position);
            player.localRotation = Quaternion.Euler(0f, 0f, -game.Player.Yaw);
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

        private void Place(RectTransform mark, Vector3 at) =>
            mark.anchoredPosition = (new Vector2(at.x, at.z) - _middle) * _scale;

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
            var frame = (RectTransform)map.transform.parent;
            _scale = (frame.rect.width - 16f) / (Mathf.Max(maze.Width, maze.Height) * BuiltMaze.CellSize);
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
