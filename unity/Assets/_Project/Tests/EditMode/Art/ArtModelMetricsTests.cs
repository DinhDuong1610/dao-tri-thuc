using System;
using DaoTriThuc.EditorTools.Art;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Tests.EditMode.Art
{
    public sealed class ArtModelMetricsTests
    {
        [Test]
        public void CountsTrianglesAcrossSubmeshesAndIgnoresLines()
        {
            var cube = new Mesh();
            try
            {
                cube.vertices = new[]
                {
                    new Vector3(-1, -1, -1), new Vector3(1, -1, -1), new Vector3(1, 1, -1), new Vector3(-1, 1, -1),
                    new Vector3(-1, -1, 1), new Vector3(1, -1, 1), new Vector3(1, 1, 1), new Vector3(-1, 1, 1)
                };
                cube.subMeshCount = 3;
                cube.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 4, 7, 0, 7, 3 }, 0);
                cube.SetTriangles(new[] { 1, 2, 6, 1, 6, 5, 0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2 }, 1);
                cube.SetIndices(new[] { 0, 1, 1, 2, 2, 3 }, MeshTopology.Lines, 2);
                cube.UploadMeshData(true);

                Assert.That(ArtModelMetrics.CountTriangles(cube), Is.EqualTo(12));
            }
            finally
            {
                Object.DestroyImmediate(cube);
            }
        }

        [Test]
        public void CombinesRendererBoundsInWorldMeters()
        {
            var left = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var right = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                left.transform.position = new Vector3(2f, 1f, 3f);
                left.transform.localScale = new Vector3(2f, 2f, 4f);
                right.transform.position = new Vector3(6f, 0.5f, 4f);

                var bounds = ArtModelMetrics.CombinedBounds(new[] { left.GetComponent<Renderer>(), right.GetComponent<Renderer>() });

                Assert.That(bounds, Is.Not.Null);
                Assert.That(bounds.Value.min, Is.EqualTo(new Vector3(1f, 0f, 1f)));
                Assert.That(bounds.Value.size, Is.EqualTo(new Vector3(5.5f, 2f, 4f)));
            }
            finally
            {
                Object.DestroyImmediate(left);
                Object.DestroyImmediate(right);
            }
        }

        [Test]
        public void EmptyRendererListHasNoBounds()
        {
            Assert.That(ArtModelMetrics.CombinedBounds(Array.Empty<Renderer>()), Is.Null);
        }
    }
}
