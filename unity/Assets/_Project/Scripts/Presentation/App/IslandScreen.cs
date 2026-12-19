using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Presentation.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using Command = DaoTriThuc.Application.Ports.IslandCommand;
namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        GameObject models;
        readonly List<(IslandBuilding building, Transform anchor)> tags = new();
        Camera WorldCamera => Stage ? Stage.ViewCamera : Camera.main;
        public GetIslandResponse Home => home;

        string Title(string type) => vi.TryGetValue("build.name." + type, out var title) ? title : type;

        // Fit the whole build grid. Keep the right side free while a side panel is open.
        void FocusGrid(bool sidePanel = false)
        {
            var camera = WorldCamera;
            if (!camera) return;
            float width = rules.Grid.WidthMm * .001f;
            float depth = rules.Grid.HeightMm * .001f;
            var size = new Vector3(width, 0, depth);
            var bounds = new Bounds(size / 2, size + new Vector3(5, 0, 4));
            if (ScreenId == "SCR-PVE")
            {
                foreach (var spawn in config.StandardLayout.SpawnPoints)
                    bounds.Encapsulate(CombatView.Point(config.StandardLayout.Grid.Center(spawn.Cell)));
                bounds.Expand(new Vector3(2, 0, 3));
            }
            ConfigureCamera(bounds, sidePanel ? .37f : 0,
                ScreenId == "SCR-PVE" && state.Phase == "deploying" ? .25f : 0);
        }

        Vector3 BuildingPoint(IslandBuilding b)
        {
            var point = CombatView.Point(rules.Grid.Center(new GridCell(b.Cell[0], b.Cell[1])));
            if (rules.Catalog.TryGetValue(b.Type, out var size))
            {
                var offset = new Vector3(size.Width - 1, 0, size.Height - 1) * (rules.Grid.CellMm * .0005f);
                point += b.Rotation % 2 == 0 ? offset : new Vector3(offset.z, 0, offset.x);
            }
            return point;
        }

        void DrawIsland(GetIslandResponse data, bool mine)
        {
            models = new GameObject("Island buildings");
            FocusGrid();
            var placed = (data?.Buildings ?? start.Buildings).Where(x => !x.Stored).ToArray();
            if (Stage && Stage.WallTile)
            {
                // Keep the same gaps in deployment and battle. Legacy starting buildings
                // replace any perimeter tiles under their footprint.
                var occupied = new HashSet<GridCell>();
                foreach (var b in placed)
                {
                    if (!rules.Catalog.TryGetValue(b.Type, out var size)) continue;
                    for (int x = 0; x < size.Width; x++)
                        for (int y = 0; y < size.Height; y++)
                            occupied.Add(new GridCell(b.Cell[0] + (b.Rotation % 2 == 0 ? x : y),
                                b.Cell[1] + (b.Rotation % 2 == 0 ? y : x)));
                }
                foreach (var tile in config.StandardLayout.Structures)
                    if (tile.Type is "wall" or "gate" && !occupied.Contains(tile.Cell))
                        CombatView.Perimeter(Stage, tile, rules.Grid, models.transform);
            }
            foreach (var b in placed)
            {
                var point = BuildingPoint(b);
                var model = BuildingModels.Spawn(Buildings, BuildingModels.Name(b.Type, b.Level),
                    point, models.transform, 90 * b.Rotation);
                if (b.Status is "damaged" or "ruined")
                {
                    void Overlay(string name, Vector3 offsetWorld) =>
                        BuildingModels.Spawn(Buildings, "PF_Ruin_Overlay_" + name,
                            point + offsetWorld, model.transform);
                    Overlay("Debris", Vector3.back * 1.2f);
                    Overlay("Smoke", Vector3.up * (b.Status == "ruined" ? 2.5f : 1.4f));
                }
                if (data == null) continue;
                tags.Add((b, model.transform));
                if (mine && b.Type == "town_hall")
                {
                    hallTarget = new VisualElement { name = "town-hall-tag", pickingMode = PickingMode.Ignore };
                    hallTarget.style.position = Position.Absolute;
                    hallTarget.style.width = hallTarget.style.height = 96;
                    page.Add(hallTarget);
                }
            }
        }

        async Task<bool> ReadHome(Action retryLoad)
        {
            pendingLabel.text = "Đang tải đảo…";
            var island = await api.GetIslandAsync(new(student.Id), Token);
            if (island?.Balance == null || island.Buildings == null || !island.Buildings.Any(b => b.Type == "town_hall"))
            {
                Confirm(vi["island.missing"], retryLoad, ScreenId == "SCR-LOGIN" ? Login : null);
                Need<Button>(overlay, "btn-confirm").Q<Label>().text = "THỬ LẠI";
                return false;
            }
            home = island;
            return true;
        }

        async Task Island()
        {
            if (!await ReadHome(GoHome)) return;
            await ReadGuide();
            RenderHome();
        }

        async Task ReadGuide()
        {
            var items = await api.GetMissionsAsync(new(), Token);
            pendingMissions = PendingMissions(items.Items);
            contestAvailable = items.Items.Any(i => i.Contest != null &&
                (i.Contest.State == "open" || i.Contest.MakeupAvailable || i.ActiveAttemptId != null));
        }

        bool contestAvailable;
        int pendingMissions;

        public static int PendingMissions(IEnumerable<MissionItem> items) =>
            items.Count(i => i.Kind == "mission" && !i.LearningRewardClaimed);

        public static (string type, int cost, int level) NextGoal(IslandRules rules, IslandState island)
        {
            // Check eligibility independently of the current balance so we can show the shortfall.
            var funds = new Wallet(int.MaxValue);
            var candidates = new List<(string type, int cost, int level)>();
            foreach (var b in island.Buildings.Where(b => !b.Stored))
            {
                var preview = rules.Preview(island, funds, island.Version, new Upgrade(b.Id));
                if (preview.Valid) candidates.Add((b.Type, preview.Cost, b.Level + 1));
            }
            int hall = island.Buildings.Single(b => b.Type == "town_hall").Level;
            foreach (var t in rules.Catalog.Values)
                if (t.Category != "essential" && hall >= t.MinTownHallLevel &&
                    !island.Buildings.Any(b => b.Type == t.Type) &&
                    (t.RequiresAdjacentBuilding == null ||
                     island.Buildings.Any(b => !b.Stored && b.Type == t.RequiresAdjacentBuilding)))
                    candidates.Add((t.Type, t.Costs[1], 1));

            foreach (var goal in candidates.OrderBy(g => g.cost).ThenBy(g => g.type, StringComparer.Ordinal))
            {
                if (goal.level > 1) return goal;
                var type = rules.Catalog[goal.type];
                for (int r = 0; r < (type.Width == type.Height ? 1 : 2); r++)
                for (int y = 0; y < rules.Grid.Rows; y++)
                for (int x = 0; x < rules.Grid.Columns; x++)
                    if (rules.Preview(island, funds, island.Version,
                        new Build("preview", goal.type, new GridCell(x, y), r)).Valid) return goal;
            }
            return default;
        }

        void Guide()
        {
            var badge = Need<Label>(page, "lbl-missions-badge");
            badge.text = pendingMissions.ToString();
            Show(page, badge.name, pendingMissions > 0);
            if (pendingMissions > 0)
                badge.schedule.Execute(() => badge.style.opacity = options.reducedMotion ? 1 :
                    .86f + .14f * Mathf.Cos(Time.unscaledTime * 3)).Every(60);

            var goal = NextGoal(rules, Snapshot());
            int balance = home.Balance.Value;
            string target = goal.type == null ? "Đảo đã đủ công trình" :
                goal.level == 1 ? "Xây " + Title(goal.type) : $"Nâng {Title(goal.type)} lên cấp {goal.level}";
            Set(page, "lbl-goal", "Mục tiêu · " + target);
            Set(page, "lbl-goal-hint", balance == 0 ? "Làm nhiệm vụ để nhận vật liệu" :
                goal.type == null ? "Tiếp tục ôn tập nhé!" :
                balance < goal.cost ? $"Còn thiếu {goal.cost - balance} vật liệu" :
                goal.level == 1 ? "Đủ vật liệu — bấm Xây dựng!" : "Đủ vật liệu — chọn công trình để nâng!");
        }

        void RenderHome()
        {
            Page("SCR-ISLAND");
            Hud(home.Balance.Value, GoRegion);
            Set(page, "lbl-island-name", home.Name);
            Set(page, "lbl-island-level", $"Cấp {home.IslandLevel} · {home.BuildScore} điểm");
            Show(page, "bar-island-level", false);
            Guide();
            int count = home.Buildings.Count(b => b.Status != "intact");
            Show(page, "btn-menu-repair", count > 0);
            Set(page, "lbl-repair-badge", count.ToString());
            Bind(page, "btn-menu-repair", Repairs);
            Bind(page, "btn-menu-missions", GoMissions);
            Show(page, "btn-menu-contest", contestAvailable);
            Bind(page, "btn-menu-contest", () => Run(Contest));
            Bind(page, "btn-menu-build", () => BuildPanel());
            DrawIsland(home, true);
        }

        IslandState Snapshot() => new(home.LayoutVersion, home.Buildings.Select(b => new Building(
            b.Id, b.Type, b.Level, b.Stored ? null : new GridCell(b.Cell[0], b.Cell[1]), b.Rotation, 0,
            Enum.Parse<StructureRepairStatus>(b.Status, true), b.RepairCost)));

        public static GetIslandResponse HomeAfterCommand(IslandCommandResponse response) =>
            response.Island with { Balance = response.Balance };

        void SendIsland(Command command, Func<Task> next = null)
        {
            var request = new IslandCommandRequest(Key(), home.LayoutVersion, command);
            Run(async () =>
            {
                var before = home;
                home = HomeAfterCommand(await api.IslandCommandAsync(request, Token));
                if (next != null) await next();
                else
                {
                    RenderHome();
                    if (command.Kind is "upgrade" or "build")
                    {
                        var changed = tags.FirstOrDefault(t => command.Kind == "upgrade"
                            ? t.building.Id == command.BuildingId
                            : !before.Buildings.Any(old => old.Id == t.building.Id));
                        if (changed.anchor && !options.reducedMotion)
                            StartCoroutine(BuildFeedback(changed.anchor, before.Balance.Value - home.Balance.Value));
                    }
                }
            });
        }

        public static string BuildStatus(int owned, int limit, bool prerequisites, int balance, int price) =>
            owned >= limit ? "limit" : !prerequisites ? "locked" : balance < price ? "short" : "ready";

        static void AddBuildingIcon(VisualElement card, string type)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("build-icon");
            icon.AddToClassList("pt-building-" + type.Replace('_', '-'));
            icon.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                var image = icon.resolvedStyle.backgroundImage;
                if (image.texture == null && image.sprite == null)
                {
                    icon.RemoveFromClassList("pt-building-" + type.Replace('_', '-'));
                    icon.AddToClassList("ic-build");
                }
            });
            card.Add(icon);
        }

        void BuildPanel()
        {
            ClearInteraction();
            var panel = Open("PNL-BUILD");
            FocusGrid(true);
            Bind(panel, "btn-close", Close);
            Bind(panel, "btn-cancel-build", Close);
            Set(panel, "lbl-preview-status", vi["place.catalog"]);
            panel.Q(className: "pnl-build__cost-box").style.display = DisplayStyle.None;
            Show(panel, "btn-rotate", false);
            Show(panel, "btn-confirm-build", false);
            Need<Button>(panel, "btn-confirm-build").SetEnabled(false);
            var list = Empty(panel, "list-catalog");
            VisualElement Grid()
            {
                var grid = new VisualElement();
                grid.AddToClassList("pnl-build__grid");
                list.Add(grid);
                return grid;
            }
            var storedGrid = Grid();
            foreach (var b in home.Buildings.Where(b => b.Stored))
            {
                var stored = Choice(storedGrid, "", () => BeginPlacement(b.Type, b));
                stored.AddToClassList("build-card");
                AddBuildingIcon(stored, b.Type);
                stored.Add(new Label("Đặt lại · " + Title(b.Type)) { pickingMode = PickingMode.Ignore });
            }
            int hall = home.Buildings.Single(b => b.Type == "town_hall").Level;
            foreach (var group in rules.Catalog.Values.Where(t => t.Category != "essential").GroupBy(t => t.Category))
            {
                var heading = new Label(vi["build.category." + group.Key]);
                heading.AddToClassList("build-heading");
                list.Add(heading);
                var grid = Grid();
                foreach (var entry in group)
                {
                    int owned = home.Buildings.Count(b => b.Type == entry.Type);
                    int price = entry.Costs[1];
                    string adjacent = entry.RequiresAdjacentBuilding;
                    bool unlocked = hall >= entry.MinTownHallLevel &&
                        (adjacent == null || home.Buildings.Any(b => !b.Stored && b.Type == adjacent));
                    string status = BuildStatus(owned, entry.Max, unlocked, home.Balance.Value, price);
                    var card = Choice(grid, "", () => BeginPlacement(entry.Type));
                    card.name = "build-" + entry.Type;
                    card.AddToClassList("build-card");
                    AddBuildingIcon(card, entry.Type);
                    void Line(string text, string style)
                    {
                        var label = new Label(text) { pickingMode = PickingMode.Ignore };
                        label.AddToClassList(style);
                        card.Add(label);
                    }
                    Line(Title(entry.Type), "build-detail");
                    Line($"{price} vật liệu", price > home.Balance ? "building-error" : "build-price");
                    string note = status == "limit" ? vi["build.limit"] :
                        hall < entry.MinTownHallLevel ? $"Nhà chính cấp {entry.MinTownHallLevel}" :
                        adjacent != null ? "Cạnh " + Title(adjacent) :
                        entry.EdgeOnly ? vi["build.edge"] : $"Đã xây {owned}/{entry.Max}";
                    Line(note, "build-status");
                    if (status is "locked" or "limit")
                    {
                        card.AddToClassList("build-locked");
                        card.SetEnabled(false);
                    }
                }
            }
        }

        void UpgradePanel(IslandBuilding b)
        {
            var panel = Open("PNL-UPGRADE");
            Bind(panel, "btn-close", Close);
            var result = rules.Preview(Snapshot(), new Wallet(home.Balance.Value), home.LayoutVersion, new Upgrade(b.Id));
            Set(panel, "lbl-building-name", Title(b.Type));
            Set(panel, "lbl-level-current", "Cấp " + b.Level);
            Set(panel, "lbl-level-next", result.Valid ? "Cấp " + (b.Level + 1) : "—");
            Set(panel, "lbl-effect", $"Ô ({b.Cell[0]}, {b.Cell[1]}) · {90 * b.Rotation}°");
            Set(panel, "lbl-cost", result.Valid ? $"Phí nâng {result.Cost}" : "");
            Set(panel, "lbl-balance-after", result.Valid ? $"Còn {home.Balance - result.Cost}" : "");
            Show(panel, "lbl-blocked-reason", !result.Valid);
            if (!result.Valid) Set(panel, "lbl-blocked-reason", Message(result.Error));
            Show(panel, "badge-damage-state", b.Status != "intact");
            Show(panel, "btn-repair-building", b.Status != "intact");
            Set(panel, "lbl-damage-state", vi["repair.state." + b.Status]);
            Set(panel, "lbl-repair-btn", "Sửa · " + b.RepairCost);
            Bind(panel, "btn-repair-building", () => RepairOne(b.Id));
            Bind(panel, "btn-upgrade", () => SendIsland(new("upgrade", BuildingId: b.Id))).SetEnabled(result.Valid);
        }

        public void RepairOne(string id) => SendIsland(new("repair", BuildingId: id));
        public void Repairs()
        {
            var panel = Open("PNL-REPAIR");
            FocusGrid(true);
            Bind(panel, "btn-close", Close);
            var list = Empty(panel, "list-repair-items");
            var scroll = (ScrollView)list;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            var damaged = home.Buildings.Where(b => b.Status != "intact").ToArray();
            int total = damaged.Sum(b => b.RepairCost);
            foreach (var b in damaged)
            {
                var row = Component(list, "RepairRow");
                Set(row, "lbl-building-name", $"{Title(b.Type)} · Cấp {b.Level}");
                Set(row, "lbl-damage-state", vi["repair.state." + b.Status]);
                Set(row, "lbl-repair-effect", "Khôi phục công trình cho trận sau");
                Set(row, "lbl-repair-cost", b.RepairCost + " vật liệu");
                Bind(row, "btn-repair-one", () => RepairOne(b.Id)).SetEnabled(b.RepairCost <= home.Balance);
            }
            Show(panel, "lbl-repair-empty", damaged.Length == 0);
            Set(panel, "lbl-repair-summary", $"{damaged.Length} công trình cần sửa");
            Set(panel, "lbl-repair-cap-note", $"Trần mỗi lượt trận {config.Repair.MaxPerAttempt} vật liệu");
            Set(panel, "lbl-repair-total-cost", $"Tổng phí sửa · {total} vật liệu");
            Set(panel, "lbl-repair-balance-after", total <= home.Balance ? $"Còn lại {home.Balance - total}" : Message("INSUFFICIENT_MATERIALS"));
            int index = 0;
            var keys = damaged.Select(_ => Key()).ToArray();
            Bind(panel, "btn-repair-all", () => Run(async () =>
            {
                while (index < damaged.Length)
                {
                    var req = new IslandCommandRequest(keys[index], home.LayoutVersion, new("repair", BuildingId: damaged[index].Id));
                    home = HomeAfterCommand(await api.IslandCommandAsync(req, Token));
                    index++;
                }
                RenderHome();
            })).SetEnabled(damaged.Length > 0 && total <= home.Balance);
        }
    }
}
