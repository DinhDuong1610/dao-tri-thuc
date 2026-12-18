using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Infrastructure.Mock;
using DaoTriThuc.Presentation;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class BuildingModelsTests
    {
        private static string Content => Path.Combine(UnityEngine.Application.dataPath, "../../content");

        [Test]
        public void EveryCatalogLevelHasPrefab()
        {
            var config = JObject.Parse(File.ReadAllText(Path.Combine(Content, "config/island.json")));
            foreach (var item in config["catalog"])
            {
                string type = (string)item["type"];
                var levels = item["levels"].Select(row => (int)row["level"]);
                if (item["startLevel"] != null) levels = levels.Append((int)item["startLevel"]);
                foreach (int level in levels.Distinct())
                {
                    string name = BuildingModels.Name(type, level);
                    Assert.That(name, Is.Not.Null, $"{type} level {level}");
                    string path = $"Assets/_Project/Art/Prefabs/{BuildingModels.Folder(name)}/{name}.prefab";
                    Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path), Is.Not.Null, path);
                }
            }
        }

        [Test]
        public void MissingPrefabWarnsAndShowsMarker()
        {
            LogAssert.Expect(LogType.Warning, "Missing building prefab: PF_Prop_Torch");
            var marker = BuildingModels.Spawn(new GameObject[] { null }, BuildingModels.Name("torch", 1),
                Vector3.zero, null);
            try
            {
                Assert.That(marker.GetComponent<Renderer>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(marker);
            }
        }

        [Test]
        public async Task ShowcaseAddsPlacedBuildingsWithoutSpendingMaterials()
        {
            var mock = new FullMockBackend(Content);
            var login = await mock.LoginAsync(new LoginRequest("demo", "1234", "0.1.0"), default);
            var request = new GetIslandRequest(login.Student.Id);
            var before = await mock.GetIslandAsync(request, default);
            mock.SeedShowcaseBuildings();
            var after = await mock.GetIslandAsync(request, default);
            Assert.That(after.Balance, Is.EqualTo(before.Balance));
            CollectionAssert.IsSubsetOf(new[] { "library", "windmill", "class_flag" },
                after.Buildings.Where(b => !b.Stored).Select(b => b.Type).ToArray());
        }
    }
}
