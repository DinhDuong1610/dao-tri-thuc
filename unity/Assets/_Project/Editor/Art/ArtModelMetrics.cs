using System.Collections.Generic;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Art
{
    public static class ArtModelMetrics
    {
        public static long CountTriangles(Mesh mesh)
        {
            long count = 0;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) == MeshTopology.Triangles)
                    count += mesh.GetIndexCount(submesh) / 3;
            }
            return count;
        }

        public static Bounds? CombinedBounds(IEnumerable<Renderer> renderers)
        {
            Bounds? combined = null;
            foreach (Renderer renderer in renderers)
            {
                Bounds bounds = combined ?? renderer.bounds;
                bounds.Encapsulate(renderer.bounds);
                combined = bounds;
            }
            return combined;
        }
    }
}
