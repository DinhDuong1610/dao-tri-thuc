using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Infrastructure.Supabase;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DaoTriThuc.Infrastructure.Mock;
#endif
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Presentation.Combat;
using Newtonsoft.Json;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp : MonoBehaviour
    {
        public const string ClientVersion = "0.1.0";
        public VisualTreeAsset[] Templates;
        public TextAsset Vietnamese;
        public CombatPlayground Stage;
        public GameObject[] Buildings;
        public GameObject IslandBase;
        readonly ISessionStore session = new InMemorySessionStore();
        readonly CancellationTokenSource lifetime = new();
        CancellationToken Token => lifetime.Token;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool UseSupabase;
        FullMockBackend mock;
#endif
        IBackendClient api;
        PilotFlow pilot;
        Task signingOut = Task.CompletedTask;
        Label pendingLabel;
        const int LoadingDelayMs = 200;
        int reconnectCount;

        Guid? CurrentStudent() => session.Load() != null && Guid.TryParse(student?.Id, out var id) ? id : null;

        void StartPilot()
        {
            if (pilot != null || api is ITelemetry || CurrentStudent() is not Guid id) return;
            try
            {
                pilot = PilotFlow.Create(Path.Combine(UnityEngine.Application.persistentDataPath, "pilot"),
                    id, CurrentStudent, api);
                pilot.StartSession();
            }
            catch (Exception) { pilot = null; }
        }

        async Task EndPilot()
        {
            var previous = pilot;
            pilot = null;
            if (previous != null) await previous.EndSession();
            session.Clear();
            student = null;
        }

        async Task AnonymousError(string code)
        {
            try { await api.LogClientErrorAsync(new(ClientVersion, ScreenId, code, ""), Token); }
            catch (Exception) { }
        }

        CombatConfig config;
        IslandRules rules;
        StudentProfile student;
        GetIslandResponse home;
        Dictionary<string, string> vi;
        VisualElement root, page, overlay;
        float nextPoll;
        public bool Busy { get; private set; }
        Action retry;
        public void RetryConnection() => retry?.Invoke();
        public string ScreenId => page?.name;
        public string OverlayId => overlay?.name;
        public VisualElement Ui => overlay ?? page;
        public static string Key() => Guid.NewGuid().ToString();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void FailNext() => mock?.FailNextCall("INTERNAL");
        public int Latency { set { if (mock != null) mock.SimulatedLatencyMs = value; } }
#endif

#if UNITY_EDITOR
        public void LoadEditorAssets()
        {
            const string dir = "Assets/_Project/";
            Sounds = UnityEditor.AssetDatabase.LoadAssetAtPath<Fx.FxCatalog>(dir + "Art/VFX/FxCatalog.asset");
            Attribution = Credit.Read(File.ReadLines(Path.Combine(UnityEngine.Application.dataPath, "../../docs/art/ASSET_REGISTER.csv")));
            Templates = Directory.GetFiles(dir + "UI/UXML", "*.uxml", SearchOption.AllDirectories)
                .Select(x => UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(x.Replace('\\', '/'))).ToArray();
            Vietnamese = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(dir + "Data/Localization/vi.json");
            IslandBase = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "Art/Prefabs/Environment/PF_Env_IslandBase.prefab");
            Buildings = Directory.GetFiles(dir + "Art/Prefabs/Buildings", "*.prefab")
                .Concat(Directory.GetFiles(dir + "Art/Prefabs/Props", "PF_Ruin_Overlay_*.prefab"))
                .Concat(Directory.GetFiles(dir + "Art/Prefabs/Props", "PF_Prop_*.prefab")
                    .Where(path => BuildingModels.IsBuildingProp(Path.GetFileNameWithoutExtension(path))))
                .Select(x => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(x.Replace('\\', '/'))).ToArray();
        }
#endif

        void Start()
        {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (Environment.GetCommandLineArgs().Contains("-perfProbe"))
            {
                gameObject.AddComponent<GamePerfProbe>();
            }
#endif
            root = GetComponent<UIDocument>().rootVisualElement;
#if UNITY_EDITOR
            LoadEditorAssets();
            string content = Path.Combine(UnityEngine.Application.dataPath, "../../content");
#elif DEVELOPMENT_BUILD
            string content = Path.Combine(UnityEngine.Application.streamingAssetsPath, "mock");
#else
            string content = UnityEngine.Application.streamingAssetsPath;
#endif
            vi = JsonConvert.DeserializeObject<Dictionary<string, string>>(Vietnamese.text);
            InitializeOptions();
            root.schedule.Execute(() => pilot?.Retry()).Every(60000);
            Page("SCR-BOOT");
            Show(page, "btn-retry", false);
            Show(page, "bar-loading", false);
            Show(page, "lbl-status", false);
            string combat = File.ReadAllText(Path.Combine(content, "config/combat.json"));
            config = CombatConfig.Parse(combat);
            rules = IslandRules.Parse(File.ReadAllText(Path.Combine(content, "config/island.json")), combat);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-backend");
            string backend = index < 0 ? (UseSupabase || args.Contains("-dtt-supabase") ? "supabase" : "mock")
                : args.ElementAtOrDefault(index + 1);
            if (backend != "mock" && backend != "supabase")
            {
                BootError("Hãy chọn -backend mock hoặc -backend supabase.");
                return;
            }
            if (backend == "mock")
                api = mock = new FullMockBackend(content) { SimulatedLatencyMs = UnityEngine.Application.isEditor ? 0 : 140 };
            else
#endif
            {
                var path = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "supabase.json");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!File.Exists(path)) path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "supabase.local.json");
#endif
                if (!ConfigureServer(path)) return;
            }
            Run(CheckServer);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (mock != null) BeginCapture();
#endif
        }

        bool ConfigureServer(string path)
        {
            try
            {
                var settings = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path));
                if (settings["url"]?.Type != Newtonsoft.Json.Linq.JTokenType.String ||
                    settings["anonKey"]?.Type != Newtonsoft.Json.Linq.JTokenType.String)
                    throw new JsonException();
                api = new SupabaseBackendClient((string)settings["url"], (string)settings["anonKey"],
                    ClientVersion, new UnityWebRequestTransport(), session, config.ConfigVersion);
                return true;
            }
            catch (Exception ex) when (ex is IOException or JsonException or ArgumentException or UnauthorizedAccessException)
            {
                ConfigurationError();
                return false;
            }
        }

        async Task CheckServer()
        {
            await api.GetAppConfigAsync(new(), Token);
            Login();
        }

        void ConfigurationError() =>
            BootError("Thiếu hoặc sai tệp supabase.json cạnh tệp chạy. Em nhờ thầy cô kiểm tra url và anonKey rồi mở lại game nhé.");

        void BootError(string message)
        {
            Page("SCR-BOOT");
            Show(page, "bar-loading", false);
            Show(page, "btn-retry", false);
            Set(page, "lbl-status", message);
        }

        void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UnityEngine.Application.logMessageReceived -= AbortCapture;
#endif
            ClearCamera();
            _ = pilot?.EndSession(quit: true);
            ClearInteraction();
            if (hand) Destroy(hand);
            if (dustTint) Destroy(dustTint);
            if (islandBackdrop) Destroy(islandBackdrop);
            if (oceanGradient) Destroy(oceanGradient);
            if (regionShore) Destroy(regionShore);
            lifetime.Cancel();
            view?.Dispose();
            if (models) Destroy(models);
        }

        VisualElement Component(VisualElement parent, string id)
        {
            var element = Templates.Single(t => t.name == id).Instantiate();
            parent.Add(element);
            return element;
        }

        VisualElement Tree(string id, VisualElement parent = null)
        {
            var tree = Templates.Single(t => t.name == id).Instantiate();
            tree.name = id;
            tree.StretchToParentSize();
            tree.pickingMode = PickingMode.Ignore;
            (parent ?? root).Add(tree);
            return tree;
        }

        void Page(string id)
        {
            Close();
            root.Q("OVL-TOAST")?.RemoveFromHierarchy();
            page?.RemoveFromHierarchy();
            view?.Dispose();
            view = null;
            runner = null;
            refreshDeployment = null;
            positionPads = null;
            paused = false;
            if (models) Destroy(models);
            ClearInteraction();
            hallTarget = null;
            parts.Clear();
            tags.Clear();
            ClearCamera();
            if (ScreenId == "SCR-REGION") RestoreCamera();
            page = Tree(id);
        }

        static bool IsModal(string id) => id is "OVL-REWARD" or "OVL-TUTORIAL" or "OVL-CREDITS" or "OVL-SETTINGS" or "OVL-CONFIRM";

        void Close()
        {
            if (OverlayId is "PNL-BUILD" or "PNL-REPAIR") FocusGrid();
            if (IsModal(OverlayId)) page?.SetEnabled(true);
            if (OverlayId == "OVL-CONFIRM") cancelConfirm = null;
            overlay?.RemoveFromHierarchy();
            overlay = null;
        }

        VisualElement Open(string id)
        {
            Close();
            if (IsModal(id)) page.SetEnabled(false);
            return overlay = Tree(id);
        }

        public static T Need<T>(VisualElement scope, string id) where T : VisualElement =>
            scope.Q<T>(id) ?? throw new InvalidOperationException(scope.name + " / " + id + " / " + typeof(T).Name);
        static void Show(VisualElement scope, string id, bool on) =>
            Need<VisualElement>(scope, id).style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        static void Set(VisualElement scope, string id, string value) => Need<Label>(scope, id).text = value;
        static Button Bind(VisualElement scope, string id, Action action)
        {
            var button = Need<Button>(scope, id);
            button.clicked += action;
            return button;
        }
        static Button Choice(VisualElement host, string title, Action action)
        {
            var b = new Button(action) { text = title };
            b.style.minHeight = 38;
            b.style.fontSize = 17;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.style.color = Color.white;
            b.style.backgroundColor = new Color(.04f, .27f, .38f, .97f);
            host.Add(b);
            return b;
        }

        void Toast(string message)
        {
            root.Q("OVL-TOAST")?.RemoveFromHierarchy();
            page?.Q("OVL-TOAST")?.RemoveFromHierarchy();
            var toast = Tree("OVL-TOAST", ScreenId == "SCR-PVE" ? page : root);
            if (ScreenId != "SCR-PVE") toast.style.top = 96;
            var list = Need<VisualElement>(toast, "list-toasts");
            list.Clear();
            var line = new Label(message);
            line.style.backgroundColor = new Color(.03f, .14f, .21f, .98f);
            line.style.color = Color.white;
            line.style.fontSize = 19;
            line.style.paddingTop = line.style.paddingBottom = 12;
            line.style.whiteSpace = WhiteSpace.Normal;
            list.Add(line);
            toast.schedule.Execute(toast.RemoveFromHierarchy).StartingIn(3000);
        }

        public static string Route(string code) => code switch
        {
            "INTERNAL" or "TIMEOUT" or "NETWORK" => "OVL-RECONNECT",
            "UNAUTHENTICATED" => "SCR-LOGIN",
            "VERSION_CONFLICT" or "QUESTION_NOT_EXPECTED" or "WRONG_PHASE" or "SEQ_GAP" => "reload",
            "CONTEST_CLOSED" => "SCR-CONTEST",
            "CLIENT_OUTDATED" or "CONFIG_MISMATCH" => "update",
            _ => "OVL-TOAST"
        };

        string Message(string code)
        {
            string key = code switch
            {
                "OCCUPIED_SLOT" => "TOWER_SLOT_OCCUPIED",
                "SQUAD_LIMIT" => "SQUAD_CAP_REACHED",
                "TOWER_LEVEL_LIMIT" => "TOWER_MAX_LEVEL",
                "UNKNOWN_RALLY_POINT" => "INVALID_RALLY_POINT",
                "REPAIR_REQUIRED" => "BUILDING_DAMAGED",
                _ => code
            };
            return vi.TryGetValue("error." + key, out var text) ? text : "Thao tác chưa hợp lệ. Em thử lại nhé.";
        }

        void Run(Func<Task> work) => _ = Execute(work);
        async Task Execute(Func<Task> work, bool polling = false, bool recovering = false)
        {
            if (Busy || !this) return;
            Busy = true;
            var waiting = pendingLabel = new Label("Đang lưu…");
            waiting.style.display = DisplayStyle.None;
            if (ScreenId == "SCR-LOGIN") waiting.text = "Đang vào đảo…";
            waiting.style.position = Position.Absolute;
            waiting.style.top = 12;
            waiting.style.left = Length.Percent(45);
            waiting.style.backgroundColor = Color.black;
            waiting.style.color = Color.white;
            root.Add(waiting);
            if (!polling) waiting.schedule.Execute(() =>
            {
                if (ScreenId == "SCR-BOOT")
                {
                    Show(page, "bar-loading", true);
                    Show(page, "lbl-status", true);
                }
                else waiting.style.display = DisplayStyle.Flex;
            }).StartingIn(LoadingDelayMs);
            waiting.schedule.Execute(() => waiting.text = "Mạng hơi chậm, em chờ chút nhé.").StartingIn(8000);
            root.SetEnabled(false);
            try
            {
                await work();
                if (recovering)
                {
                    reconnectCount = 0;
                    pilot?.Reconnected();
                    Toast("Đã kết nối lại.");
                }
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
            catch (Exception ex)
            {
                if (!this) return;
                var error = ex as BackendException;
                string code = error?.Code ?? (ex is IOException or TimeoutException ? "NETWORK" : "CLIENT");
                string route = error?.HttpStatus >= 500 ? "OVL-RECONNECT" : Route(code);
                if (code == "CLIENT") Debug.LogException(ex);
                if (student == null) _ = AnonymousError(code);
                else pilot?.Error(ScreenId, code);
                if (route != "OVL-RECONNECT") finishing = false;
                if (ScreenId == "SCR-BOOT" && route != "update")
                {
                    if (error?.HttpStatus is 401 or 403 or 404) { ConfigurationError(); return; }
                    BootError(route == "OVL-RECONNECT"
                        ? "Không kết nối được máy chủ. Em kiểm tra mạng rồi thử lại nhé."
                        : Message(code));
                    Show(page, "btn-retry", true);
                    Bind(page, "btn-retry", () =>
                    {
                        Show(page, "btn-retry", false);
                        Show(page, "lbl-status", false);
                        Set(page, "lbl-status", "Đang kiểm tra kết nối máy chủ…");
                        Run(CheckServer);
                    });
                    return;
                }
                if (ScreenId == "SCR-LOGIN" && student == null && route == "OVL-TOAST" && error != null)
                {
                    LoginFailure(error);
                    return;
                }
                switch (route)
                {
                    case "OVL-RECONNECT":
                        if (ScreenId == "SCR-CONTEST") Set(page, "lbl-time-left", "Đang đồng bộ…");
                        var dialog = Tree(route);
                        if (ScreenId == "SCR-LOGIN")
                        {
                            Need<Button>(dialog, "btn-retry-now").Q<Label>().text = "THỬ LẠI";
                        }
                        Set(dialog, "lbl-reconnect-detail",
                            ScreenId == "SCR-LOGIN" ? "Không kết nối được máy chủ. Em kiểm tra mạng rồi thử lại nhé." :
                                $"Mất kết nối · Lần thử {++reconnectCount}. Bài em đã nộp vẫn được giữ.");
                        var previous = overlay;
                        overlay = dialog;
                        page.SetEnabled(false);
                        previous?.SetEnabled(false);
                        void Dismiss()
                        {
                            Close();
                            overlay = previous;
                            previous?.SetEnabled(true);
                            page.SetEnabled(!IsModal(previous?.name));
                        }
                        retry = () =>
                        {
                            retry = null;
                            Dismiss();
                            // A lost finish response may already have closed the attempt.
                            _ = Execute(finishing ? FinishMission : runner != null ? Resume : work, recovering: true);
                        };
                        Bind(dialog, "btn-retry-now", RetryConnection);
                        Bind(dialog, "btn-quit", () => { Dismiss(); Login(); });
                        break;
                    case "SCR-LOGIN":
                        Login();
                        Set(page, "lbl-error", vi["login.error.session_expired"]);
                        Show(page, "lbl-error", true);
                        break;
                    case "update":
                        BootError("Cần cập nhật. " + Message(code));
                        break;
                    case "reload":
                        root.schedule.Execute(() => { if (ScreenId == "SCR-PVE") Run(Resume); else Run(Island); });
                        break;
                    case "SCR-CONTEST":
                        root.schedule.Execute(() =>
                        {
                            if (ScreenId == "SCR-PVE" && start?.Mode == "contest") Run(RefreshClosedContest);
                            else Run(Contest);
                        });
                        break;
                    default:
                        if (runner?.State.IsFinished == true)
                        {
                            Pause(true);
                            Toast(Message(code));
                            break;
                        }
                        if (ScreenId == "SCR-PVE" && state?.Phase == "deploying")
                        {
                            Show(page, "panel-deploy-error", true);
                            Set(page, "lbl-deploy-error", Message(code));
                            Show(page, "overlay-deploy-pending", false);
                        }
                        else Toast(Message(code));
                        break;
                }
            }
            finally
            {
                Busy = false;
                pendingLabel = null;
                waiting.RemoveFromHierarchy();
                root.SetEnabled(true);
            }
        }
    }
}
