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
        readonly List<(VisualElement label, Transform anchor)> tags = new();
        Camera WorldCamera => Stage ? Stage.ViewCamera : Camera.main;
        public GetIslandResponse Home => home;

        string Title(string type) => vi.TryGetValue("build.name." + type, out var title) ? title : type;

        // Fit the whole build grid. Keep the right side free while a side panel is open.
        void FrameGrid(bool sidePanel = false)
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
            FrameGrid();
            foreach (var b in (data?.Buildings ?? start.Buildings).Where(x => !x.Stored))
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
                string caption = Title(b.Type) + " · " + b.Level +
                    (b.Status == "intact" ? "" : " · " + vi["repair.state." + b.Status]);
                VisualElement label;
                if (mine) label = Choice(page, caption, () => { if (overlay == null) UpgradePanel(b); });
                else
                {
                    label = new Label(caption) { pickingMode = PickingMode.Ignore };
                    label.style.backgroundColor = new Color(.04f, .27f, .38f, .96f);
                    label.style.color = Color.white;
                    label.style.paddingLeft = label.style.paddingRight = 8;
                    label.style.unityTextAlign = TextAnchor.MiddleCenter;
                    page.Add(label);
                }
                if (b.Type == "town_hall") label.name = "town-hall-tag";
                if (b.Status != "intact") label.style.backgroundColor = new Color(.67f, .23f, .09f);
                label.style.position = Position.Absolute;
                label.style.fontSize = 14;
                label.style.minHeight = 28;
                tags.Add((label, model.transform));
            }
        }

        void LateUpdate()
        {
            UpdateSigns();
            if (tags.Count == 0 || !WorldCamera) return;
            foreach (var (label, anchor) in tags)
            {
                var world = anchor.position + Vector3.up * 1.2f;
                var v = WorldCamera.WorldToViewportPoint(world);
                label.style.display = v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1
                    ? DisplayStyle.Flex : DisplayStyle.None;
                var point = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, WorldCamera);
                label.style.left = point.x - label.layout.width / 2;
                label.style.top = point.y;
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
            var items = await api.GetMissionsAsync(new(), Token);
            contestAvailable = items.Items.Any(i => i.Contest != null &&
                (i.Contest.State == "open" || i.Contest.MakeupAvailable || i.ActiveAttemptId != null));
            RenderHome();
        }

        bool contestAvailable;

        void RenderHome()
        {
            Page("SCR-ISLAND");
            Hud(home.Balance.Value, GoRegion);
            Set(page, "lbl-island-name", home.Name);
            Set(page, "lbl-island-level", $"Cấp {home.IslandLevel} · {home.BuildScore} điểm");
            Show(page, "bar-island-level", false);
            Show(page, "lbl-missions-badge", false);
            int count = home.Buildings.Count(b => b.Status != "intact");
            Show(page, "btn-menu-repair", count > 0);
            Set(page, "lbl-repair-badge", count.ToString());
            Bind(page, "btn-menu-repair", Repairs);
            Bind(page, "btn-menu-missions", GoMissions);
            Show(page, "btn-menu-contest", contestAvailable);
            Bind(page, "btn-menu-contest", () => Run(Contest));
            Bind(page, "btn-menu-build", () => BuildPanel(null));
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
                home = HomeAfterCommand(await api.IslandCommandAsync(request, Token));
                if (next != null) await next();
                else RenderHome();
            });
        }

        public static string BuildStatus(int owned, int limit, bool prerequisites, int balance, int price) =>
            owned >= limit ? "limit" : !prerequisites ? "locked" : balance < price ? "short" : "ready";

        static void AddBuildingIcon(Button card, string type)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("build-icon");
            icon.AddToClassList(BuildingModels.PortraitTypes.Contains(type)
                ? "pt-building-" + type.Replace('_', '-') : "ic-build");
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

        void BuildPanel(IslandBuilding moving, string initialType = "workshop")
        {
            var panel = Open("PNL-BUILD");
            FrameGrid(true);
            Bind(panel, "btn-close", Close);
            Bind(panel, "btn-cancel-build", Close);
            var list = Empty(panel, "list-catalog");
            var marker = new Label { pickingMode = PickingMode.Ignore };
            marker.style.position = Position.Absolute;
            marker.style.fontSize = 18;
            marker.style.color = Color.white;
            marker.style.paddingLeft = marker.style.paddingRight = 8;
            marker.style.paddingTop = marker.style.paddingBottom = 6;
            panel.Insert(0, marker);
            var snapshot = Snapshot();
            int x = moving?.Cell?[0] ?? 4, y = moving?.Cell?[1] ?? 1, rotation = moving?.Rotation ?? 0;
            string type = moving?.Type ?? initialType;
            Command command = null;
            var confirm = Bind(panel, "btn-confirm-build", () => SendIsland(command));
            var cards = new Dictionary<string, Button>();
            void PreviewCell()
            {
                var cell = new GridCell(x, y);
                var pair = new[] { x, y };
                DaoTriThuc.Domain.Island.IslandCommand preview;
                if (moving == null)
                {
                    preview = new Build("preview", type, cell, rotation);
                    command = new("build", type, pair, rotation);
                }
                else if (moving.Stored)
                {
                    preview = new PlaceStored(new Placement(moving.Id, cell, rotation));
                    command = new("place_stored", Cell: pair, Rotation: rotation, BuildingId: moving.Id);
                }
                else
                {
                    var placements = home.Buildings.Where(b => !b.Stored).Select(b => b.Id == moving.Id
                        ? new BuildingPlacement(b.Id, pair, rotation) : new BuildingPlacement(b.Id, b.Cell, b.Rotation)).ToArray();
                    preview = new SaveLayout(placements.Select(p => new Placement(p.BuildingId,
                        new GridCell(p.Cell[0], p.Cell[1]), p.Rotation)).ToArray());
                    command = new("save_layout", Placements: placements);
                }
                var result = rules.Preview(snapshot, new Wallet(home.Balance.Value), home.LayoutVersion, preview);
                var position = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel,
                    CombatView.Point(rules.Grid.Center(cell)), WorldCamera);
                marker.style.left = position.x - 50;
                marker.style.top = position.y - 16;
                marker.style.backgroundColor = result.Valid ? new Color(.02f, .45f, .25f) : new Color(.72f, .16f, .12f);
                marker.text = (result.Valid ? "Đặt được" : "Bị chặn") + $" · {rotation * 90}°";
                var hint = Need<Label>(panel, "lbl-preview-status");
                string error = result.Error == "MISSING_PREREQUISITE" && result.Reason == "dock"
                    ? string.Format(vi["build.adjacent"], Title("dock")) : null;
                hint.text = $"Xem trước · {Title(type)} ({x}, {y}) · {90 * rotation}°\n" +
                    (result.Valid ? "Có thể đặt" : error ?? Message(result.Error));
                hint.style.whiteSpace = WhiteSpace.Normal;
                hint.style.color = result.Valid ? new Color(.12f, .85f, .44f) : new Color(1, .38f, .28f);
                Set(panel, "lbl-cost", result.Valid ? $"Chi phí {result.Cost}" : "Chưa thể đặt");
                Set(panel, "lbl-balance-after", result.Valid ? $"Còn lại {home.Balance - result.Cost}" : "");
                confirm.SetEnabled(result.Valid);
                foreach (var card in cards)
                    card.Value.EnableInClassList("build-selected", card.Key == type);
            }
            void Move(int dx, int dy)
            {
                x = Mathf.Clamp(x + dx, 0, rules.Grid.Columns - 1);
                y = Mathf.Clamp(y + dy, 0, rules.Grid.Rows - 1);
                PreviewCell();
            }
            var arrows = new VisualElement();
            arrows.style.flexDirection = FlexDirection.Row;
            list.parent.Insert(list.parent.IndexOf(list), arrows);
            Choice(arrows, "←", () => Move(-1, 0));
            Choice(arrows, "→", () => Move(1, 0));
            Choice(arrows, "↑", () => Move(0, 1));
            Choice(arrows, "↓", () => Move(0, -1));
            Bind(panel, "btn-rotate", () => { rotation = (rotation + 1) % 4; PreviewCell(); });
            if (moving == null)
            {
                foreach (var b in home.Buildings.Where(b => b.Stored))
                {
                    var stored = Choice(list, "", () => BuildPanel(b));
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
                    foreach (var entry in group)
                    {
                        int owned = home.Buildings.Count(b => b.Type == entry.Type);
                        string detail = string.Format(vi["build.price"], entry.Costs[1], owned, entry.Max);
                        if (entry.RequiresAdjacentBuilding != null)
                            detail += "\n" + string.Format(vi["build.adjacent"], Title(entry.RequiresAdjacentBuilding));
                        if (entry.MinTownHallLevel > 1)
                            detail += "\n" + string.Format(vi["build.hall"], entry.MinTownHallLevel);
                        if (entry.EdgeOnly) detail += "\n" + vi["build.edge"];
                        var card = Choice(list, "", () => { type = entry.Type; PreviewCell(); });
                        cards.Add(entry.Type, card);
                        card.name = "build-" + entry.Type;
                        card.AddToClassList("build-card");
                        AddBuildingIcon(card, entry.Type);
                        bool unlocked = hall >= entry.MinTownHallLevel &&
                            (entry.RequiresAdjacentBuilding == null ||
                             home.Buildings.Any(b => !b.Stored && b.Type == entry.RequiresAdjacentBuilding));
                        int price = entry.Costs[1];
                        string status = BuildStatus(owned, entry.Max, unlocked, home.Balance.Value, price);
                        var info = new VisualElement { pickingMode = PickingMode.Ignore };
                        info.AddToClassList("build-info");
                        card.Add(info);
                        var label = new Label(Title(entry.Type) + "\n" + detail) { pickingMode = PickingMode.Ignore };
                        label.AddToClassList("build-detail");
                        info.Add(label);
                        var badge = new VisualElement { pickingMode = PickingMode.Ignore };
                        badge.AddToClassList("build-status");
                        badge.AddToClassList("build-status--" + status);
                        var symbol = new VisualElement { pickingMode = PickingMode.Ignore };
                        symbol.AddToClassList("c-icon");
                        symbol.AddToClassList(status switch
                        {
                            "ready" => "ic-check", "short" => "ic-warning", _ => "ic-lock"
                        });
                        badge.Add(symbol);
                        badge.Add(new Label(string.Format(vi["build." + status], price - home.Balance.Value))
                            { pickingMode = PickingMode.Ignore });
                        info.Add(badge);
                    }
                }
            }
            PreviewCell();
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
            var host = Need<VisualElement>(panel, "panel-upgrade");
            if (rules.Catalog[b.Type].Movable) Choice(host, "Di chuyển / Xoay", () => BuildPanel(b));
            if (rules.Catalog[b.Type].Storable) Choice(host, "Cất", () => SendIsland(new("store", BuildingId: b.Id)));
        }

        public void RepairOne(string id) => SendIsland(new("repair", BuildingId: id));
        public void Repairs()
        {
            var panel = Open("PNL-REPAIR");
            FrameGrid(true);
            Bind(panel, "btn-close", () => { Close(); FrameGrid(); });
            var list = Empty(panel, "list-repair-items");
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
            Set(panel, "lbl-repair-total-cost", $"Tổng phí {total} vật liệu");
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
