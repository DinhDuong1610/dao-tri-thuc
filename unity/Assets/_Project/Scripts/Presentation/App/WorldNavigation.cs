using System;
using System.Collections.Generic;
using DaoTriThuc.Application.Ports;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        CameraRig rig;
        readonly List<Sign> signs = new();
        readonly List<Rect> occupied = new();
        Sign hover, pressedSign;
        Vector2 downPosition;

        sealed class Sign
        {
            public Transform Model;
            public Vector3 Point, Origin;
            public Button Plate;
            public Label Summary;
            public Action Visit;
            public VisualElement Flag;
        }

        void ConfigureCamera(Bounds bounds, float side, float bottom = 0)
        {
            rig = CameraRig.Attach(WorldCamera);
            rig.Focus(bounds, side, bottom);
            BindCamera();
        }

        void BindCamera()
        {
            rig.enabled = true;
            rig.Root = root;
            rig.Blocked = () => paused || IsModal(OverlayId) || Busy;
            rig.ReducedMotion = options.reducedMotion;
            rig.OverModel = OverWorldModel;
            if (ScreenId == "SCR-VISIT" || page.Q("btn-recenter") != null) return;
            var reset = new Button(rig.ResetView) { name = "btn-recenter", text = "Về giữa   F" };
            reset.AddToClassList("c-btn");
            reset.AddToClassList("c-btn--secondary");
            reset.style.position = Position.Absolute;
            if (ScreenId == "SCR-PVE") reset.style.right = 18;
            else reset.style.left = 18;
            reset.style.top = 105;
            reset.style.height = 38;
            reset.style.fontSize = 16;
            page[0].Add(reset);
        }

        void ClearCamera()
        {
            signs.Clear();
            hover = pressedSign = null;
            if (!rig) return;
            rig.ConsumePointer();
            rig.enabled = false;
            rig.OverModel = null;
        }

        void AddSign(VisualElement host, RegionIsland row, bool mine, Transform model, Vector3 point, Action visit)
        {
            var plate = new Button(visit)
            {
                name = mine ? "my-island" : "peer-" + row.Slot,
                text = Short(row.IslandName ?? "Chưa đặt tên", 17) + "\nHạng " + row.Rank + "  ·  Cấp " + row.IslandLevel
            };
            plate.AddToClassList("island-sign");
            VisualElement flag = null;
            if (mine)
            {
                plate.AddToClassList("island-sign--mine");
                flag = new VisualElement { pickingMode = PickingMode.Ignore };
                flag.AddToClassList("pt-building-class-flag");
                flag.AddToClassList("island-flag");
                host.Add(flag);
            }
            var summary = new Label(Short(row.DisplayName, 22) + (row.Online ? " · Đang chơi" : " · Ngoại tuyến") +
                "\n" + row.BuildScore + " điểm xây dựng  ·  " + row.MissionsCompleted + " nhiệm vụ")
                { pickingMode = PickingMode.Ignore };
            summary.AddToClassList("island-summary");
            host.Add(plate);
            host.Add(summary);
            var sign = new Sign { Model = model, Plate = plate, Summary = summary, Origin = model.position,
                Point = point, Visit = visit, Flag = flag };
            if (mine) signs.Insert(0, sign);
            else signs.Add(sign);
        }

        bool OverWorldModel(Ray ray)
        {
            if (signs.Count != 0) return HitIsland(ray) != null;
            // Check only on button down. T-430 can also claim a drag before LateUpdate.
            if (models && ScreenId == "SCR-ISLAND")
                foreach (var renderer in models.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.enabled && renderer.bounds.IntersectRay(ray)) return true;
            return false;
        }

        Sign HitIsland(Ray ray)
        {
            if (Mathf.Abs(ray.direction.y) < .001f) return null;
            var point = ray.GetPoint(-ray.origin.y / ray.direction.y);
            foreach (var sign in signs)
                if ((point - sign.Point).sqrMagnitude < 21) return sign;
            return null;
        }

        void UpdateSigns()
        {
            positionPads?.Invoke();
            if (signs.Count == 0 || !rig || root.panel == null) return;
            var mouse = Mouse.current;
            if (mouse != null && !captureHover)
            {
                var pixel = mouse.position.ReadValue();
                hover = null;
                if (!rig.Blocked() && !rig.IsDragging)
                {
                    if (!rig.OverUI(pixel)) hover = HitIsland(WorldCamera.ScreenPointToRay(pixel));
                    else foreach (var sign in signs)
                        if (sign.Plate.resolvedStyle.display == DisplayStyle.Flex && sign.Plate.worldBound.Contains(
                            RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(pixel.x, Screen.height - pixel.y)))) hover = sign;
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    pressedSign = rig.OverUI(pixel) ? null : hover;
                    downPosition = pixel;
                }
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    if (pressedSign != null && pressedSign == hover && (downPosition - pixel).sqrMagnitude < 25)
                    {
                        pressedSign.Visit();
                        return;
                    }
                    pressedSign = null;
                }
            }
            occupied.Clear();
            if (hover != null) PlaceSign(hover);
            foreach (var sign in signs)
                if (sign != hover) PlaceSign(sign);
        }

        bool captureHover = false;
        void PlaceSign(Sign sign)
        {
            bool active = hover == sign;
            var lift = active && !rig.ReducedMotion ? .55f : 0;
            sign.Model.position = Vector3.Lerp(sign.Model.position, sign.Origin + Vector3.up * lift,
                rig.ReducedMotion ? 1 : 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            var camera = WorldCamera;
            var point = sign.Point;
            var viewport = camera.WorldToViewportPoint(point);
            var pos = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, point, camera);
            var edge = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, point + camera.transform.right * 4.5f, camera);
            float radius = Mathf.Abs(edge.x - pos.x);
            float scale = Mathf.Clamp(radius / 77, .78f, 1.15f);
            var rect = new Rect(pos.x - 86 * scale, pos.y + radius * .75f, 172 * scale, 56 * scale);
            var card = new Rect(pos.x - 125, pos.y - radius * .8f - (sign.Flag == null ? 62 : 124), 250, 58);
            bool visible = viewport.z > 0 && (radius > 35 || active) && rect.xMin >= 0 &&
                rect.xMax < page.worldBound.xMax * .66f && rect.yMax < page.worldBound.yMax && rect.yMin > 0;
            foreach (var other in occupied) if (rect.Overlaps(other)) visible = false;
            sign.Plate.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            sign.Summary.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (active)
            {
                if (card.y < 82)
                    card.y = rect.yMax + 65 < page.worldBound.height ? rect.yMax + 6 : pos.y - 70;
                card.y = Mathf.Clamp(card.y, 82, page.worldBound.height - card.height);
                card.x = Mathf.Clamp(card.x, 0, page.worldBound.width * .66f - 250);
                if (card.Overlaps(rect))
                {
                    visible = false;
                    sign.Plate.style.display = DisplayStyle.None;
                }
                Place(sign.Summary, card);
                occupied.Add(card);
            }
            if (sign.Flag != null)
            {
                sign.Flag.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (visible) Place(sign.Flag, new Rect(pos.x - 43, pos.y - radius * .62f - 64, 86, 86));
            }
            if (!visible) return;
            occupied.Add(rect);
            sign.Plate.style.fontSize = 15 * scale;
            Place(sign.Plate, rect);
        }

        static void Place(VisualElement element, Rect rect)
        {
            var local = element.parent.WorldToLocal(rect.position);
            element.style.left = local.x;
            element.style.top = local.y;
            element.style.width = rect.width;
            element.style.height = rect.height;
        }
    }
}
