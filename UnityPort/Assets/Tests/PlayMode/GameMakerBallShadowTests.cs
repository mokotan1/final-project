using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class GameMakerBallShadowTests
    {
        [UnityTest]
        public IEnumerator BallShadowsMatchGmsEllipsesFollowBallsAndReleaseMeshes()
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            SceneManager.LoadScene("GamePlay", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var room = Object.FindFirstObjectByType<GameRoomController>();
            var table = room.transform.Find("Table").GetComponent<SpriteRenderer>();
            var player = room.transform.Find("PlayerBall");
            Mesh playerMesh = null;
            var ballCount = 0;
            foreach (var ball in room.GetComponentsInChildren<BilliardBallView>())
            {
                var shadow = ball.transform.Find("GmShadow");
                Assert.IsNotNull(shadow, ball.name);
                var meshRenderer = shadow.GetComponent<MeshRenderer>();
                var mesh = shadow.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(mesh, ball.name);
                Assert.AreEqual("CushionChallenge/GameMakerBallShadow", meshRenderer.sharedMaterial.shader.name);
                Assert.Greater(meshRenderer.sortingOrder, table.sortingOrder);
                Assert.Less(meshRenderer.sortingOrder, ball.transform.Find("GmVisual").GetComponent<SpriteRenderer>().sortingOrder);
                Assert.That(shadow.position.x, Is.EqualTo(ball.transform.position.x + 3f).Within(0.001f));
                Assert.That(shadow.position.y, Is.EqualTo(720f - ball.transform.position.y - 5f).Within(0.001f));

                // Exact GMS physics_radius=16 ellipse extents; each fan is centre + 64 rim points.
                var vertices = mesh.vertices;
                var colors = mesh.colors;
                Assert.AreEqual(195, vertices.Length);
                Assert.That(vertices[1].x, Is.EqualTo(17.92f).Within(0.001f));
                Assert.That(vertices[17].y, Is.EqualTo(9.12f).Within(0.001f));
                Assert.That(vertices[66].x, Is.EqualTo(15.68f).Within(0.001f));
                Assert.That(vertices[82].y, Is.EqualTo(7.68f).Within(0.001f));
                Assert.That(vertices[131].x, Is.EqualTo(13.44f).Within(0.001f));
                Assert.That(vertices[147].y, Is.EqualTo(6.24f).Within(0.001f));
                Assert.That(colors[0].a, Is.EqualTo(0.08f).Within(0.0001f));
                Assert.That(colors[65].a, Is.EqualTo(0.12f).Within(0.0001f));
                Assert.That(colors[130].a, Is.EqualTo(0.14f).Within(0.0001f));
                Assert.AreEqual(0f, colors[0].r);
                if (ball.transform == player) playerMesh = mesh;
                ballCount++;
            }
            Assert.Greater(ballCount, 1);

            player.position = new Vector3(500f, 300f, 0f);
            player.GetComponent<BilliardBallView>().Motor.Radius = 20f;
            yield return null;
            var playerShadow = player.Find("GmShadow");
            Assert.That(playerShadow.position.x, Is.EqualTo(503f).Within(0.001f));
            Assert.That(playerShadow.position.y, Is.EqualTo(415f).Within(0.001f));
            Assert.That(playerShadow.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, Is.EqualTo(44.8f).Within(0.001f),
                "shadow uses the motor physics radius");
            Assert.IsNotNull(playerMesh);

            SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.IsTrue(playerMesh == null, "runtime shadow mesh must be released on scene unload");
        }
    }
}
