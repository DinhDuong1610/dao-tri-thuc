using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Map;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        IslandBuilding selected, highlighted, pressed;
        VisualElement card, hallTarget, strip;
        Label verdict;
        Texture2D hand;
        GameObject rim, previewRoot, ghost, footprint;
        Material rimTint, baseTint, gridTint, ghostTint;
        Transform original;
        IslandPlacement placement;
        Vector2 pressPoint, lastPointer;
        Vector3 grabOffset;
        float pressTime;
        bool dragging, keyboardPlacement, handActive;
        int startedFrame;
        readonly Dictionary<Transform, MeshRenderer[]> parts = new();

        public bool IsPlacingBuilding => placement != null;
        public bool IsDraggingBuilding => dragging || pressed != null;

        // Camera input can query this before starting a pan on pointer down.
        public bool ConsumesIslandPointer(Vector2 screenPoint) =>
            IsPlacingBuilding || IsDraggingBuilding ||
            (ScreenId == "SCR-ISLAND" && WorldCamera && Hit(WorldCamera.ScreenPointToRay(screenPoint)) != null);

        Transform Anchor(IslandBuilding b) => tags.First(t => t.building == b).anchor;

        MeshRenderer[] Parts(Transform anchor)
        {
            if (!parts.TryGetValue(anchor, out var meshes))
                parts[anchor] = meshes = anchor.GetComponentsInChildren<MeshRenderer>();
            return meshes;
        }

        IslandBuilding Hit(Ray ray)
        {
            float nearest = float.PositiveInfinity;
            IslandBuilding hit = null;
            foreach (var (building, anchor) in tags)
                foreach (var mesh in Parts(anchor))
                    if (mesh.enabled && mesh.gameObject.activeInHierarchy &&
                        mesh.bounds.IntersectRay(ray, out float distance) && distance < nearest)
                    {
                        nearest = distance;
                        hit = building;
                    }
            return hit;
        }

        void SetHand(bool on)
        {
            if (on == handActive) return;
            handActive = on;
            if (on && !hand)
            {
                string[] rows = {
                    "   ##           ", "  #..#          ", "  #..#          ", "  #..#          ",
                    "  #..###        ", "  #..#..###     ", "  #..#..#..###  ", "  #..#..#..#..# ",
                    "###..#..#..#..# ", "#..#..........# ", "#.............# ", " #............# ",
                    "  #..........#  ", "   #.........#  ", "    #.......#   ", "    #########   "
                };
                hand = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                        hand.SetPixel(x, 31 - y, rows[y / 2][x / 2] switch
                        {
                            '#' => new Color(.04f, .1f, .22f), '.' => Color.white, _ => Color.clear
                        });
                hand.Apply();
            }
            UnityEngine.Cursor.SetCursor(on ? hand : null, on ? new Vector2(8, 1) : Vector2.zero, CursorMode.Auto);
        }

        static Material Tint(Color color) => new(Resources.Load<Shader>("IslandTint")) { color = color };

        void Highlight(IslandBuilding b, bool actions)
        {
            if (highlighted == b && (card == null || card.pickingMode == (actions ? PickingMode.Position : PickingMode.Ignore))) return;
            highlighted = b;
            card?.RemoveFromHierarchy();
            card = null;
            if (rim) Destroy(rim);
            if (rimTint) Destroy(rimTint);
            if (b == null) return;
            var anchor = Anchor(b);
            rim = new GameObject("Building outline");
            rim.transform.SetParent(anchor, false);
            rimTint = Tint(actions ? new Color(1, .78f, .15f) : new Color(.25f, .95f, 1));
            rimTint.SetFloat("_Cull", 1);
            rimTint.SetFloat("_DepthOffset", .22f);
            foreach (var mesh in Parts(anchor))
            {
                var filter = mesh.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || !mesh.enabled || !mesh.gameObject.activeInHierarchy) continue;
                var shell = new GameObject("Rim");
                shell.transform.SetParent(rim.transform, false);
                shell.transform.SetPositionAndRotation(mesh.transform.position, mesh.transform.rotation);
                shell.transform.localScale = mesh.transform.lossyScale;
                shell.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = shell.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(rimTint, filter.sharedMesh.subMeshCount).ToArray();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            rim.transform.localScale = Vector3.one * 1.065f;
            rim.transform.localPosition = Vector3.down * .06f;
            card = Panel("building-card", actions);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("building-row");
            card.Add(row);
            AddBuildingIcon(row, b.Type);
            var info = new VisualElement { pickingMode = PickingMode.Ignore };
            row.Add(info);
            Caption(info, string.Format(vi["place.info"], Title(b.Type), b.Level), "building-title");
            Caption(info, vi["repair.state." + b.Status], b.Status == "intact" ? "building-ok" : "building-error");
            if (!actions) return;
            var type = rules.Catalog[b.Type];
            bool up = type.Costs.TryGetValue(b.Level + 1, out int price);
            if (b.Status != "intact")
                ActionButton(card, string.Format(vi["place.repair"], b.RepairCost), () => RepairOne(b.Id), true);
            ActionButton(card, up ? string.Format(vi["place.upgrade"], price) : vi["place.max"],
                () => UpgradePanel(b), b.Status == "intact").SetEnabled(up);
            if (type.Movable)
            {
                var moves = new VisualElement();
                moves.AddToClassList("building-row");
                card.Add(moves);
                ActionButton(moves, vi["place.move"], () => BeginPlacement(b.Type, b));
                ActionButton(moves, vi["place.rotate"], () =>
                {
                    BeginPlacement(b.Type, b);
                    placement.Preview(placement.Cell, (b.Rotation + 1) % 4);
                    RefreshPreview();
                    keyboardPlacement = true;
                    DropBuilding();
                });
            }
            if (type.Storable) ActionButton(card, vi["place.store"], () => SendIsland(new("store", BuildingId: b.Id)));
        }

        VisualElement Panel(string style, bool interactive)
        {
            var host = new VisualElement { pickingMode = interactive ? PickingMode.Position : PickingMode.Ignore };
            host.AddToClassList("c-panel--hud");
            host.AddToClassList(style);
            page.Add(host);
            return host;
        }

        static Label Caption(VisualElement host, string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            host.Add(label);
            return label;
        }

        static Button ActionButton(VisualElement host, string text, System.Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("c-btn");
            button.AddToClassList(primary ? "c-btn--primary" : "c-btn--secondary");
            button.AddToClassList("building-action");
            host.Add(button);
            return button;
        }

        void Follow(VisualElement element, Vector3 world, bool centered = false)
        {
            var v = WorldCamera.WorldToViewportPoint(world);
            bool visible = v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1;
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible || float.IsNaN(element.layout.width)) return;
            var p = page.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, WorldCamera));
            float w = element.layout.width, h = element.layout.height;
            float x = centered ? p.x - w / 2 : p.x + 64 + w < page.layout.width ? p.x + 64 : p.x - 64 - w;
            element.style.left = Mathf.Clamp(x, 8, page.layout.width - w - 8);
            element.style.top = Mathf.Clamp(p.y - h / 2, 8, page.layout.height - h - 8);
        }

        void LateUpdate()
        {
            UpdateSigns();
            if (tags.Count == 0 || !WorldCamera || root.panel == null) return;
            if (hallTarget != null)
                Follow(hallTarget, Anchor(tags.First(t => t.building.Type == "town_hall").building).position + Vector3.up, true);
            if (Busy || overlay != null)
            {
                if (highlighted != null || placement != null || handActive) ClearInteraction();
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (capturePath == null)
#endif
                HandleIslandInput();
            if (card != null) Follow(card, Anchor(highlighted).position + Vector3.up);
        }

        bool IslandUiBlocks(Vector2 pointer)
        {
            var point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(pointer.x, Screen.height - pointer.y));
            var pick = root.panel.Pick(point);
            return pick != null && pick != root && pick != page;
        }

        void HandleIslandInput()
        {
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            if (keys?.escapeKey.wasPressedThisFrame == true || !UnityEngine.Application.isFocused)
            {
                ClearInteraction();
                return;
            }
            if (mouse == null) return;
            Vector2 pointer = mouse.position.ReadValue();
            bool blocked = IslandUiBlocks(pointer);
            var ray = WorldCamera.ScreenPointToRay(pointer);
            bool ground = IslandPlacement.Ground(ray, out var point);
            if (placement == null)
            {
                var hit = blocked || (rig && rig.IsDragging) ? null : Hit(ray);
                SetHand(hit != null);
                bool mine = ScreenId == "SCR-ISLAND";
                if (mouse.leftButton.wasPressedThisFrame && !blocked)
                {
                    if (hit != null) Cue("SFX-UI-CLICK");
                    if (mine && hit != null && hit == selected && rules.Catalog[hit.Type].Movable && ground)
                    {
                        pressed = hit;
                        pressPoint = pointer;
                        pressTime = Time.unscaledTime;
                        grabOffset = Anchor(hit).position - point;
                    }
                    if (mine && hit != null) selected = hit;
                }
                if (rig && rig.GroundClicked) selected = null;
                Highlight(selected ?? hit, selected != null);
                if (pressed != null && mouse.leftButton.isPressed &&
                    ((pointer - pressPoint).sqrMagnitude > 16 || Time.unscaledTime - pressTime > .2f))
                    BeginPlacement(pressed.Type, pressed, true);
                if (!mouse.leftButton.isPressed) pressed = null;
                if (placement == null) return;
            }
            if (pointer != lastPointer) keyboardPlacement = false;
            lastPointer = pointer;
            int dx = (keys?.rightArrowKey.wasPressedThisFrame == true ? 1 : 0) - (keys?.leftArrowKey.wasPressedThisFrame == true ? 1 : 0);
            int dy = (keys?.upArrowKey.wasPressedThisFrame == true ? 1 : 0) - (keys?.downArrowKey.wasPressedThisFrame == true ? 1 : 0);
            bool rotate = keys?.rKey.wasPressedThisFrame == true || (!blocked && mouse.rightButton.wasPressedThisFrame);
            var previous = placement.Result;
            if (rotate) placement.Preview(placement.Cell, (placement.Rotation + 1) % 4);
            if (dx != 0 || dy != 0)
            {
                keyboardPlacement = true;
                placement.Preview(new GridCell(placement.Cell.Column + dx, placement.Cell.Row + dy), placement.Rotation);
            }
            if (!keyboardPlacement && ground && !blocked)
                placement.Preview(placement.Snap(point + grabOffset), placement.Rotation);
            if (!ReferenceEquals(previous, placement.Result)) RefreshPreview();
            if (Time.frameCount == startedFrame) return;
            if (dragging && !mouse.leftButton.isPressed)
            {
                dragging = false;
                if (!blocked && ground)
                {
                    DropBuilding();
                    grabOffset = Vector3.zero;
                    keyboardPlacement = true;
                }
                else ClearInteraction();
            }
            else if ((!blocked && ground && mouse.leftButton.wasPressedThisFrame) ||
                keys?.enterKey.wasPressedThisFrame == true) DropBuilding();
        }

        void ClearInteraction()
        {
            SetHand(false);
            Highlight(null, false);
            selected = pressed = null;
            dragging = false;
            placement?.Cancel();
            placement = null;
            if (original) original.gameObject.SetActive(true);
            original = null;
            if (previewRoot) Destroy(previewRoot);
            if (gridTint) Destroy(gridTint);
            if (baseTint) Destroy(baseTint);
            if (ghostTint) Destroy(ghostTint);
            strip?.RemoveFromHierarchy();
            strip = null;
        }
    }
}
