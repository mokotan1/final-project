using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameplayHudParityTests
    {
        [TestCase("Assets/Prefabs/UI/GameplayCanvas.prefab")]
        [TestCase("Assets/Resources/UI/GameplayCanvas.prefab")]
        public void SavedGeometry_HasAuthoredRenderer(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.NotNull(prefab);
            foreach (var shape in prefab.GetComponentsInChildren<GameMakerGameplayShapes>(true))
                Assert.NotNull(shape.GetComponent<CanvasRenderer>(), shape.transform.parent.name + " geometry must render without a lazy runtime repair.");
        }

        [Test]
        public void RoundPanel_CutsCornersAndPreservesPowerTrackBounds()
        {
            var root = new GameObject("Geometry", typeof(RectTransform));
            var mesh = new Mesh();
            try
            {
                var shape = root.AddComponent<GameMakerGameplayShapes>();
                shape.RoundRectangle(38, 50, 278, 16, Color.white, false);
                Populate(shape, mesh);
                Assert.IsFalse(Contains(mesh, new Vector2(38.5f, -50.5f)), "draw_roundrect must not draw a square corner.");
                Assert.IsTrue(Contains(mesh, new Vector2(177, -58)), "Power track must remain filled.");
                Assert.AreEqual(38, mesh.bounds.min.x, 0.001f);
                Assert.AreEqual(316, mesh.bounds.max.x, 0.001f);
                Assert.AreEqual(-66, mesh.bounds.min.y, 0.001f);
                Assert.AreEqual(-50, mesh.bounds.max.y, 0.001f);
                shape.ClearGeometry();
                shape.RoundRectangle(24, 8, 306, 68, Color.white, true);
                Populate(shape, mesh);
                Assert.IsTrue(Contains(mesh, new Vector2(177, -8.5f)));
                Assert.IsFalse(Contains(mesh, new Vector2(177, -9.5f)), "GMS outlines are one GUI pixel wide.");
                Assert.IsFalse(Contains(mesh, new Vector2(177, -42)));
            }
            finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(root); }
        }

        [TestCase(0, 0)]
        [TestCase(156, 11.7f)]
        [TestCase(240, 18)]
        [TestCase(400, 18)]
        public void CuePower_UsesGmsDistanceConversion(float distance, float expected)
        {
            Assert.AreEqual(expected, CueAimController.PowerForDragDistance(distance), 0.0001f,
                "obj_cue/Create_0 uses 0.075 power per room pixel, capped at 18.");
        }

        static void Populate(GameMakerGameplayShapes shape, Mesh mesh) => shape.BakeMeshForTests(mesh);

        static bool Contains(Mesh mesh, Vector2 p)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                Vector2 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                var area = Cross(b - a, c - a);
                if (Mathf.Abs(area) < 0.00001f) continue;
                var ab = Cross(b - a, p - a) / area;
                var bc = Cross(c - b, p - b) / area;
                var ca = Cross(a - c, p - c) / area;
                if (ab >= 0 && bc >= 0 && ca >= 0) return true;
            }
            return false;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
