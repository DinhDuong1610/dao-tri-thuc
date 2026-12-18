using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DaoTriThuc.Infrastructure.Mock;
using DaoTriThuc.Presentation.App;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class ClientStateTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string Assets = "Assets/_Project/";
        GameApp app;
        StaticMockBackend backend;
        VisualElement root;

        void SetField(string name, object value) =>
            typeof(GameApp).GetField(name, Private).SetValue(app, value);

        object Invoke(string name, params object[] args) =>
            typeof(GameApp).GetMethod(name, Private).Invoke(app, args);

        [SetUp]
        public void SetUp()
        {
            app = new GameObject("Client state test").AddComponent<GameApp>();
            app.Templates = new[] { "SCR-BOOT", "SCR-LOGIN", "OVL-RECONNECT", "Components/RegionLoading",
                "SCR-VISIT", "SCR-ISLAND", "SCR-REGION", "SCR-MISSIONS" }
                .Select(id => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Assets + "UI/UXML/" + id + ".uxml"))
                .ToArray();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Assets + "Data/Localization/vi.json");
            SetField("vi", JsonConvert.DeserializeObject<Dictionary<string, string>>(json.text));
            SetField("root", root = new VisualElement());
            SetField("api", backend = new StaticMockBackend());
            Invoke("Login");
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(app.gameObject);

        [TestCase("missing-604b.json")]
        [TestCase(Assets + "Data/Localization/vi.json")]
        [TestCase(Assets + "UI/UXML/SCR-BOOT.uxml")]
        public void MissingOrInvalidConfigurationStopsBoot(string path)
        {
            Assert.That(Invoke("ConfigureServer", path), Is.False);
            Assert.That(app.ScreenId, Is.EqualTo("SCR-BOOT"));
            Assert.That(app.Ui.Q<Label>("lbl-status").text, Does.Contain("supabase.json"));
            Assert.That(app.Ui.Q("bar-loading").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [TestCase("NETWORK")]
        [TestCase("TIMEOUT")]
        [TestCase("INTERNAL")]
        public void BootOffersRetry(string code)
        {
            Invoke("Page", "SCR-BOOT");
            backend.FailNextCall(code);
            Invoke("Run", (Func<Task>)(() => (Task)Invoke("CheckServer")));
            Assert.That(app.Ui.Q<Label>("lbl-status").text, Does.Contain("máy chủ"));
            Assert.That(app.Ui.Q<Button>("btn-retry").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(app.Busy, Is.False);
        }

        [TestCase("CLIENT_OUTDATED")]
        [TestCase("CONFIG_MISMATCH")]
        public void OldClientStopsAtUpdate(string code)
        {
            backend.FailNextCall(code);
            app.SignIn("demo", "1234");
            Assert.That(app.ScreenId, Is.EqualTo("SCR-BOOT"));
            Assert.That(app.Ui.Q<Label>("lbl-status").text, Does.StartWith("Cần cập nhật"));
            Assert.That(app.Ui.Q("btn-retry").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [TestCase("INVALID_CREDENTIALS", "mã PIN", true)]
        [TestCase("RATE_LIMITED", "37 giây", false)]
        [TestCase("ACCOUNT_LOCKED", "37 giây", false)]
        public void LoginErrorIsInline(string code, string expected, bool enabled)
        {
            backend.FailNextWithDetails(code, "{\"retryAfterSeconds\":37}");
            app.SignIn("demo", "1234");
            Assert.That(app.Ui.Q<Label>("lbl-error").text, Does.Contain(expected));
            Assert.That(app.Ui.Q("lbl-error").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(app.Ui.Q<Button>("btn-login").enabledInHierarchy, Is.EqualTo(enabled));
            Assert.That(app.Busy, Is.False);
        }

        [Test]
        public void RetryLoginCanReportCredentials()
        {
            backend.FailNextCall("NETWORK");
            app.SignIn("demo", "1234");
            Assert.That(app.OverlayId, Is.EqualTo("OVL-RECONNECT"));
            backend.FailNextCall("INVALID_CREDENTIALS");
            app.RetryConnection();
            Assert.That(app.OverlayId, Is.Null);
            Assert.That(app.Ui.Q<Label>("lbl-error").text, Does.Contain("mã PIN"));
        }

        [Test]
        public void PinIsMaskedAndLimited()
        {
            var pin = app.Ui.Q<TextField>("txt-password");
            Assert.That(pin.isPasswordField, Is.True);
            Assert.That(pin.maxLength, Is.EqualTo(6));
        }

        [TestCase("SCR-VISIT", "Region", "SCR-REGION")]
        [TestCase("SCR-ISLAND", "Region", "SCR-REGION")]
        [TestCase("SCR-ISLAND", "Missions", "SCR-MISSIONS")]
        [TestCase("SCR-REGION", "Contest", "SCR-CONTEST")]
        [TestCase("SCR-MISSIONS", "Contest", "SCR-CONTEST")]
        public async Task OnlyDestinationIsVisibleWhileLoading(string from, string method, string target)
        {
            Invoke("Page", from);
            var previous = app.Ui;
            backend.SimulatedLatencyMs = 100;
            backend.FailNextCall("NETWORK");
            var task = (Task)Invoke("Execute", (Func<Task>)(() => (Task)Invoke(method)), false, false);
            Assert.That(app.Busy, Is.True);
            var screens = root.Children().Where(e => e.name.StartsWith("SCR-") &&
                e.style.display.value != DisplayStyle.None);
            Assert.That(screens.Select(e => e.name), Is.EqualTo(new[] { target + "-loading" }));
            await task;
            Assert.That(root.Q(target + "-loading"), Is.Null);
            Assert.That(previous.style.display.value, Is.Not.EqualTo(DisplayStyle.None));
            Assert.That(app.OverlayId, Is.EqualTo("OVL-RECONNECT"));
        }

        [Test]
        public void FastFailureLeavesNoLoadingView()
        {
            backend.FailNextCall("NETWORK");
            app.GoRegion();
            Assert.That(app.OverlayId, Is.EqualTo("OVL-RECONNECT"));
            Assert.That(root.Q("RegionLoading"), Is.Null);
            Assert.That(root.childCount, Is.EqualTo(2));
        }
    }
}
