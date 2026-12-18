using System.IO;
using DaoTriThuc.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class GameBuildTests
    {
        [System.Serializable]
        sealed class AssemblyDefinition
        {
            public string[] defineConstraints = null;
        }

        [TestCase("Development", true)]
        [TestCase("Release", false)]
        public void DevelopmentDefineFollowsPlayerOptions(string config, bool expected)
        {
            var options = GameBuild.Options(config);
            Assert.That(options.HasFlag(BuildOptions.Development), Is.EqualTo(expected));
            Assert.That(options.HasFlag(BuildOptions.StrictMode), Is.True);
            var files = new[] { "DaoTriThuc.Presentation.dll", "DaoTriThuc.Infrastructure.Mock.dll", "DaoTriThuc.Sandbox.Perf.dll" };
            var filtered = new GameAssemblyFilter().OnFilterAssemblies(options, files);
            Assert.That(filtered, Is.EqualTo(expected ? files : new[] { files[0] }));
            var mock = UnityEngine.JsonUtility.FromJson<AssemblyDefinition>(
                File.ReadAllText("Assets/_Project/Scripts/Infrastructure/Mock/DaoTriThuc.Infrastructure.Mock.asmdef"));
            Assert.That(mock.defineConstraints, Does.Contain("UNITY_EDITOR || DEVELOPMENT_BUILD"));
        }

        [Test]
        public void UnknownConfigCannotEnableDevelopment() =>
            Assert.Throws<System.ArgumentException>(() => GameBuild.Options("Debug"));
    }
}
