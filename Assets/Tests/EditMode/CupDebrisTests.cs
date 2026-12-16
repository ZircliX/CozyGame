using System.Linq;
using CozyGame.Editor;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Tests.EditMode
{
    /// <summary>La découpe de la tasse en morceaux, et les assets qu'elle produit.</summary>
    public class CupDebrisTests
    {
        private const int IgnoreRaycastLayer = 2;

        // ---------- Découpe ----------

        private static SliceMesh Cube(float size, bool insideOut = false)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                return SliceMesh.From(cube.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.Scale(Vector3.one * (insideOut ? -size : size)));
            }
            finally
            {
                Object.DestroyImmediate(cube);
            }
        }

        [Test]
        public void Slice_Cube_GivesTwoClosedHalves()
        {
            SliceMesh cube = Cube(1f);
            Assert.AreEqual(1f, cube.Volume, 1e-4f);
            var plane = new Plane(new Vector3(1f, 0.4f, 0.2f).normalized, new Vector3(0.1f, 0f, 0f));

            Assert.IsTrue(MeshSlicer.TrySlice(cube, plane, out SliceMesh front, out SliceMesh back));

            Assert.IsTrue(front.IsClosed, "La section est rebouchée devant.");
            Assert.IsTrue(back.IsClosed, "Et derrière.");
            Assert.AreEqual(1f, front.Volume + back.Volume, 1e-4f, "Rien n'est perdu.");
            Assert.That(front.Volume, Is.InRange(0.2f, 0.5f), "Le plan est décalé vers l'avant : petit morceau devant.");
            Assert.IsTrue(front.Vertices.All(vertex => plane.GetDistanceToPoint(vertex.Position) > -1e-3f));
            Assert.IsTrue(back.Vertices.All(vertex => plane.GetDistanceToPoint(vertex.Position) < 1e-3f));
        }

        [Test]
        public void Slice_PlaneOutside_IsRefused() =>
            Assert.IsFalse(MeshSlicer.TrySlice(Cube(1f), new Plane(Vector3.up, Vector3.up * 2f), out _, out _));

        [Test]
        public void Slice_AlongAFace_IsRefused() =>
            Assert.IsFalse(MeshSlicer.TrySlice(Cube(1f), new Plane(Vector3.up, Vector3.up * 0.5f), out _, out _));

        [Test]
        public void Slice_ThroughACavity_IsRefused()
        {
            // Un cube creux : la section est un anneau, qu'on ne sait pas reboucher.
            SliceMesh hollow = Cube(1f);
            SliceMesh cavity = Cube(0.5f);
            for (int i = 0; i < cavity.Vertices.Count; i += 3)
                hollow.AddTriangle(cavity.Vertices[i], cavity.Vertices[i + 2], cavity.Vertices[i + 1]);
            Assert.AreEqual(1f - 0.125f, hollow.Volume, 1e-4f);

            Assert.IsFalse(MeshSlicer.TrySlice(hollow, new Plane(Vector3.up, Vector3.up * 0.1f), out _, out _));
        }

        [Test]
        public void Close_OpenMesh_FillsTheHole()
        {
            SliceMesh cube = Cube(1f);
            cube.Vertices.RemoveRange(0, 6);
            Assert.IsFalse(cube.IsClosed);

            Assert.IsTrue(cube.TryClose());

            Assert.IsTrue(cube.IsClosed);
            Assert.AreEqual(1f, cube.Volume, 1e-4f);
        }

        [Test]
        public void From_MirroredMesh_KeepsItsFacesOutwards() =>
            Assert.AreEqual(1f, Cube(1f, insideOut: true).Volume, 1e-4f);

        // ---------- Assets ----------

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} introuvable.");
            return prefab;
        }

        [Test]
        public void Debris_MatchTheCup()
        {
            GameObject debris = Load(CupDebrisBuilder.DebrisPath);
            MeshRenderer[] shards = debris.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(CupDebrisBuilder.ShardCount, shards.Length);

            MeshRenderer[] model = Load(CupDebrisBuilder.CupPath).transform.Find("Cup").GetComponentsInChildren<MeshRenderer>();
            Bounds whole = Encapsulate(model);
            Bounds pieces = Encapsulate(shards);
            Assert.Less(Vector3.Distance(whole.min, pieces.min), 0.002f, "Les morceaux assemblés ont la taille de la tasse.");
            Assert.Less(Vector3.Distance(whole.max, pieces.max), 0.002f);
            Assert.IsTrue(shards.All(shard => shard.sharedMaterial == model[0].sharedMaterial), "Et son matériau.");

            foreach (MeshRenderer shard in shards)
            {
                SliceMesh mesh = SliceMesh.From(shard.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity);
                Assert.IsTrue(mesh.IsClosed, $"{shard.name} : section ouverte.");
                Assert.AreEqual(1, mesh.PartCount, $"{shard.name} : en plusieurs bouts.");
                Assert.Greater(mesh.Volume, 0f, $"{shard.name} : faces à l'envers.");
            }
        }

        private static Bounds Encapsulate(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers)
                bounds.Encapsulate(part.bounds);
            return bounds;
        }

        [Test]
        public void Debris_AreInvisibleToTheAimRay()
        {
            foreach (Rigidbody shard in Load(CupDebrisBuilder.DebrisPath).GetComponentsInChildren<Rigidbody>())
            {
                Assert.AreEqual(IgnoreRaycastLayer, shard.gameObject.layer, $"{shard.name} gênerait les clics.");
                var collider = shard.GetComponent<MeshCollider>();
                Assert.IsTrue(collider.convex, $"{shard.name} : un Rigidbody demande un collider convexe.");
                Assert.AreEqual(1 << IgnoreRaycastLayer, collider.excludeLayers.value, $"{shard.name} repousserait ses voisins.");
            }
        }

        [Test]
        public void Debris_FadeMaterialIsATransparentCup()
        {
            AssetDatabase.ImportAsset(CupDebrisBuilder.FadeMaterialPath, ImportAssetOptions.ForceUpdate);
            var fade = AssetDatabase.LoadAssetAtPath<Material>(CupDebrisBuilder.FadeMaterialPath);
            Assert.IsNotNull(fade);
            var debris = new SerializedObject(Load(CupDebrisBuilder.DebrisPath).GetComponent<Debris>());
            Assert.AreEqual(fade, debris.FindProperty("fadeMaterial").objectReferenceValue);

            Assert.AreEqual((float)BlendMode.SrcAlpha, fade.GetFloat("_SrcBlend"));
            Assert.AreEqual((float)BlendMode.OneMinusSrcAlpha, fade.GetFloat("_DstBlend"));
            Assert.IsTrue(fade.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"));
            Assert.GreaterOrEqual(fade.renderQueue, (int)RenderQueue.Transparent);

            Material cup = Load(CupDebrisBuilder.CupPath).transform.Find("Cup").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(cup.GetTexture("_BaseMap"), fade.GetTexture("_BaseMap"), "Même couleur que la tasse.");
            Assert.AreEqual(0f, cup.GetFloat("_Surface"), "Le matériau de la tasse, partagé, reste opaque.");
        }

        [Test]
        public void Cup_BreaksIntoItsDebris()
        {
            Assert.IsTrue(Load(CupDebrisBuilder.CupPath).TryGetComponent(out Throwable throwable), "La tasse se lance.");
            var serialized = new SerializedObject(throwable);
            Assert.AreEqual(Load(CupDebrisBuilder.DebrisPath).GetComponent<Debris>(), serialized.FindProperty("debrisPrefab").objectReferenceValue);
            Assert.That(serialized.FindProperty("center").vector3Value.y, Is.InRange(0.1f, 0.18f), "Le centre de la tasse, pas sa base.");
            Assert.That(serialized.FindProperty("radius").floatValue, Is.InRange(0.1f, 0.16f));
        }
    }
}
