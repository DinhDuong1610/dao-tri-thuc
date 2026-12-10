using System;
using System.Linq;
using DaoTriThuc.Sandbox.Perf.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Tests.EditMode.Perf
{
    public sealed class PerfSeaTests
    {
        private const string MaterialPath = "Assets/_Project/Art/Materials/M_Water_Sea.mat";
        private const string ShaderPath = "Assets/_Project/Art/Shaders/Water/Sea.shader";

        [Test]
        public void SeaMaterialUsesWaterShader()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);

            Assert.That(material, Is.Not.Null);
            Assert.That(shader, Is.Not.Null);
            Assert.That(material.shader, Is.EqualTo(shader));
        }

        [Test]
        public void SeaMaterialUsesLinearShoreDistanceWithDeepWaterAtMapEdges()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.That(material, Is.Not.Null);
            var shore = material.GetTexture("_ShoreDistance") as Texture2D;

            Assert.That(shore, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(shore),
                Is.EqualTo("Assets/_Project/Art/Shaders/Water/T_Sea_ShoreDistance.asset"));
            Assert.That(shore.width, Is.EqualTo(256));
            Assert.That(shore.height, Is.EqualTo(256));
            Assert.That(shore.format, Is.EqualTo(TextureFormat.R8));
            Assert.That(shore.isDataSRGB, Is.False);
            Assert.That(shore.mipmapCount, Is.EqualTo(1));
            Assert.That(shore.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(shore.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));

            var pixels = shore.GetPixelData<byte>(0);
            for (int i = 0; i < shore.width; i++)
            {
                Assert.That(pixels[i], Is.EqualTo(255));
                Assert.That(pixels[(shore.height - 1) * shore.width + i], Is.EqualTo(255));
                Assert.That(pixels[i * shore.width], Is.EqualTo(255));
                Assert.That(pixels[i * shore.width + shore.width - 1], Is.EqualTo(255));
            }

            Assert.That(pixels.Any(pixel => pixel > 42 && pixel < 170), Is.True);
        }

        [Test]
        public void ShoreBakeClassifiesTheStandardIslandCenterAsLand()
        {
            var root = new GameObject("Shore Bake Test");
            try
            {
                var island = PerfSceneBuilder.EnvironmentModel("SM_Env_IslandBase", root.transform, Vector3.zero);
                var lodGroup = island.GetComponentInChildren<LODGroup>();
                Assert.That(lodGroup, Is.Not.Null);

                var pixels = PerfShoreDistance.GeneratePixels(lodGroup, PerfSceneBuilder.SeaLevel, out var mapping);
                const int size = PerfShoreDistance.Resolution;
                int x = Mathf.FloorToInt((24f - mapping.x) * mapping.z * size);
                int y = Mathf.FloorToInt((14f - mapping.y) * mapping.w * size);
                Assert.That(x, Is.InRange(1, size - 2));
                Assert.That(y, Is.InRange(1, size - 2));
                Assert.That(pixels[y * size + x], Is.Zero);
                Assert.That(pixels[0], Is.EqualTo(255));
                Assert.That(pixels.Any(pixel => pixel > 42 && pixel < 170), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(ShaderType.Vertex)]
        [TestCase(ShaderType.Fragment)]
        public void SeaPassCompilesForWindows(ShaderType stage)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            Assert.That(shader, Is.Not.Null);
            var subshader = ShaderUtil.GetShaderData(shader).GetSerializedSubshader(0);
            Assert.That(subshader, Is.Not.Null);
            var pass = subshader.GetPass(0);
            Assert.That(pass, Is.Not.Null);

            var result = pass.CompileVariant(stage, Array.Empty<string>(), ShaderCompilerPlatform.D3D,
                BuildTarget.StandaloneWindows64);
            Assert.That(result.Success, Is.True,
                string.Join("\n", result.Messages?.Select(message => message.message) ?? Array.Empty<string>()));
        }

        [Test]
        public void PerfBuilderAssignsSeaMaterial()
        {
            var root = new GameObject("Perf Island");
            try
            {
                PerfSceneBuilder.AddSea(root.transform, Vector3.zero, 200f);
                var sea = root.transform.Find("Sea");
                Assert.That(sea, Is.Not.Null);
                var material = sea.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(AssetDatabase.GetAssetPath(material), Is.EqualTo(MaterialPath));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
