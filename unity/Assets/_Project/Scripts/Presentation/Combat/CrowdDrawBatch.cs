using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DaoTriThuc.Presentation.Combat
{
    [Serializable]
    public struct CrowdClip
    {
        public int StateHash;
        public int FirstFrame, FrameCount;
        public float Duration;
        public bool Loop;

        public int FrameAt(float elapsed)
        {
            float normalized = elapsed / Duration;
            if (Loop)
                normalized = Mathf.Repeat(normalized, 1f);
            return FirstFrame + Mathf.Clamp(Mathf.FloorToInt(normalized * FrameCount), 0, FrameCount - 1);
        }
    }

    [Serializable]
    public sealed class CrowdModel
    {
        public GameObject Prefab;
        public float Height, Speed;
        public CrowdClip[] Clips;
        public CrowdSurface[] Surfaces;
    }

    [Serializable]
    public sealed class CrowdSurface
    {
        public Mesh Mesh;
        public Material[] Materials;
    }

    internal sealed class CrowdDrawBatch
    {
        private static readonly int FrameProperty = Shader.PropertyToID("_CrowdFrame");
        private readonly CrowdSurface[] _surfaces;
        private readonly Matrix4x4[] _matrices;
        private readonly float[] _frames;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly Camera _camera;
        private int _count;

        public CrowdDrawBatch(CrowdModel model, int capacity, Camera camera)
        {
            _surfaces = model.Surfaces;
            _matrices = new Matrix4x4[capacity];
            _frames = new float[capacity];
            _camera = camera;
        }

        public void Add(Vector3 position, Quaternion rotation, int frame)
        {
            _matrices[_count] = Matrix4x4.TRS(position, rotation, Vector3.one);
            _frames[_count] = frame;
            _count++;
        }

        public void Draw(bool submit)
        {
            if (!submit) _count = 0;
            if (_count == 0)
                return;
            _properties.SetFloatArray(FrameProperty, _frames);
            foreach (var surface in _surfaces)
                for (int submesh = 0; submesh < surface.Materials.Length; submesh++)
                    Graphics.DrawMeshInstanced(surface.Mesh, submesh, surface.Materials[submesh],
                        _matrices, _count, _properties, ShadowCastingMode.On, true, 0, _camera, LightProbeUsage.Off);
            _count = 0;
        }
    }

    internal sealed class CrowdHealthBars : IDisposable
    {
        private readonly Mesh _mesh = new Mesh { name = "PerfCrowd health bars" };
        private readonly Material _material;
        private readonly Camera _camera;
        private readonly Vector3[] _vertices;
        private readonly Color32[] _colors;
        private readonly int[] _indices;
        private int _count;

        public CrowdHealthBars(Material material, int capacity, Camera camera)
        {
            _material = material;
            _camera = camera;
            _vertices = new Vector3[capacity * 8];
            _colors = new Color32[_vertices.Length];
            _indices = new int[capacity * 12];
            for (int quad = 0; quad < capacity * 2; quad++)
            {
                int v = quad * 4, i = quad * 6;
                _indices[i] = v;
                _indices[i + 1] = v + 2;
                _indices[i + 2] = v + 1;
                _indices[i + 3] = v;
                _indices[i + 4] = v + 3;
                _indices[i + 5] = v + 2;
            }
            _mesh.MarkDynamic();
        }

        public void Add(Vector3 position, float health, bool robot)
        {
            Transform view = _camera.transform;
            float halfHeight = _camera.orthographic ? _camera.orthographicSize :
                Vector3.Dot(position - view.position, view.forward) * Mathf.Tan(_camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float pixel = 2 * halfHeight / Mathf.Max(1, _camera.pixelHeight);
            Vector3 right = view.right * Mathf.Max(.46f, 11 * pixel);
            Vector3 up = view.up * Mathf.Max(.07f, 2.5f * pixel);
            Quad(position - right, position + right, up, new Color32(29, 25, 37, 255));
            position -= view.forward * 0.008f;
            Vector3 left = position - right * 0.94f;
            Quad(left, left + right * (1.88f * Mathf.Clamp01(health)), up * 0.61f,
                robot ? new Color32(93, 231, 123, 255) : new Color32(249, 88, 117, 255));
        }

        private void Quad(Vector3 left, Vector3 right, Vector3 up, Color32 color)
        {
            int v = _count * 4;
            _vertices[v] = left - up;
            _vertices[v + 1] = left + up;
            _vertices[v + 2] = right + up;
            _vertices[v + 3] = right - up;
            for (int i = 0; i < 4; i++)
                _colors[v + i] = color;
            _count++;
        }

        public void Draw(bool submit)
        {
            if (!submit) _count = 0;
            if (_count == 0)
                return;
            // Reset indices before shrinking the vertex buffer.
            _mesh.Clear(true);
            _mesh.SetVertices(_vertices, 0, _count * 4);
            _mesh.SetColors(_colors, 0, _count * 4);
            _mesh.SetTriangles(_indices, 0, _count * 6, 0);
            var parameters = new RenderParams(_material) { camera = _camera, worldBounds = _mesh.bounds };
            Graphics.RenderMesh(parameters, _mesh, 0, Matrix4x4.identity);
            _count = 0;
        }

        public void Dispose()
        {
            if (UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(_mesh);
            else UnityEngine.Object.DestroyImmediate(_mesh);
        }
    }
}
