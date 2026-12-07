using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    public class HitBoxOverlay
    {
        private const int Segments = 24;

        public static bool Shown;

        private readonly List<Vector3> _vertexList = new List<Vector3>(4096);

        private readonly List<Color> _colorList = new List<Color>(4096);

        private readonly List<int> _indexList = new List<int>(4096);

        private Mesh _mesh;

        public void Render(CombatContext context, MeshFilter filter)
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            renderer.enabled = Shown;
            if (Shown == false)
            {
                return;
            }
            _vertexList.Clear();
            _colorList.Clear();
            _indexList.Clear();
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Dead)
                {
                    continue;
                }
                var count = EnemyHitShapes.Count(enemy);
                for(int k = 0; k < count; ++k)
                {
                    EnemyHitShapes.Circle(enemy, k, out var x, out var y, out var r);
                    Add(x, y, r, Color.green);
                }
            }
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                if (shots[i].Removed)
                {
                    continue;
                }
                var circles = shots[i].CircleCount;
                for(int k = 0; k < circles; ++k)
                {
                    shots[i].CircleAt(k, out var x, out var y, out var r);
                    Add(x, y, r, new Color(0.35f, 1f, 1f));
                }
            }
            var projectiles = context.ProjectileList;
            for(int i = 0; i < projectiles.Count; ++i)
            {
                if (projectiles[i].Removed == false)
                {
                    Add(projectiles[i].X, projectiles[i].Y, projectiles[i].R, Color.yellow);
                }
            }
            var player = context.PlayerState;
            Add(player.X, player.Y, CombatCollision.ElpisRadius(context), Color.cyan);
            if (_mesh == null)
            {
                _mesh = new Mesh { hideFlags = HideFlags.DontSave };
                _mesh.MarkDynamic();
                filter.sharedMesh = _mesh;
            }
            _mesh.Clear();
            _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.SetVertices(_vertexList);
            _mesh.SetColors(_colorList);
            _mesh.SetIndices(_indexList, MeshTopology.Lines, 0);
        }

        private void Add(float x, float y, float r, Color color)
        {
            var center = CombatWorldSpace.ToWorld(x, y);
            var radius = CombatWorldSpace.ToWorldLength(r);
            var first = _vertexList.Count;
            for(int s = 0; s < Segments; ++s)
            {
                var angle = Mathf.PI * 2f * s / Segments;
                _vertexList.Add(new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + Mathf.Sin(angle) * radius, 0f));
                _colorList.Add(color);
                _indexList.Add(first + s);
                _indexList.Add(first + (s + 1) % Segments);
            }
        }
    }
}
