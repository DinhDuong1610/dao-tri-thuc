using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        Camera view;
        Bounds area;
        Vector3 center, target;
        float distance, desiredDistance, yaw, desiredYaw, fit, side, bottom, aspect;
        int button = -1, consumed = -1, groundClickFrame = -1;
        Vector2 previous, pressed, lastClick;
        float clickTime = -1;
        public VisualElement Root;
        public Func<bool> Blocked, Placing;
        public Func<Ray, bool> OverModel;
        public bool ReducedMotion;
        public bool IsDragging { get; private set; }
        public bool GroundClicked => groundClickFrame == Time.frameCount;
        public float Distance => distance;
        public float Overview => fit;
        public Vector3 Center => center;
        const float Pitch = 54;
        static readonly float Tangent = Mathf.Tan(17.5f * Mathf.Deg2Rad);

        public static CameraRig Attach(Camera camera)
        {
            var rig = camera.GetComponent<CameraRig>();
            return rig ? rig : camera.gameObject.AddComponent<CameraRig>();
        }

        public void Focus(Bounds bounds, float sidePanelFraction = 0, float bottomFraction = 0)
        {
            view = GetComponent<Camera>();
            enabled = true;
            view.orthographic = false;
            view.fieldOfView = 35;
            area = bounds;
            side = sidePanelFraction;
            bottom = bottomFraction;
            aspect = view.aspect;
            // Fit all eight corners inside the usable viewport, including perspective depth.
            fit = 1;
            var inverse = Quaternion.Inverse(Quaternion.Euler(Pitch, 0, 0));
            for (int i = 0; i < 8; i++)
            {
                var p = inverse * Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                fit = Mathf.Max(fit, Mathf.Abs(p.x) / (Tangent * aspect * (.92f - side)) - p.z,
                    Mathf.Abs(p.y) / (Tangent * (.76f - bottom)) - p.z);
            }
            view.farClipPlane = Mathf.Max(view.farClipPlane, fit * 1.4f + bounds.extents.magnitude);
            ConsumePointer();
            ResetView();
        }

        public void ResetView() => SetView(area.center, fit, 0);
        public void SetView(Vector3 point, float range, float angle)
        {
            target = center = Clamp(point);
            desiredDistance = distance = Limit(range);
            desiredYaw = yaw = angle;
            Apply();
        }

        Vector3 Clamp(Vector3 point)
        {
            point.y = area.center.y;
            return area.ClosestPoint(point);
        }

        float Limit(float value) => Mathf.Clamp(value, Mathf.Max(2, fit * .16f), fit * 1.35f);

        void Apply()
        {
            var rotation = Quaternion.Euler(Pitch, yaw, 0);
            var offset = new Vector3(side * aspect * Tangent, -bottom * Tangent, -1);
            view.transform.SetPositionAndRotation(center + rotation * offset * distance, rotation);
        }

        Vector3 Ground(Vector2 pixel)
        {
            var ray = view.ScreenPointToRay(pixel);
            return ray.GetPoint((area.center.y - ray.origin.y) / ray.direction.y);
        }

        public void Zoom(Vector2 pixel, float factor)
        {
            desiredDistance = Limit(desiredDistance * factor);
            target = Clamp(Vector3.LerpUnclamped(Ground(pixel), center, desiredDistance / distance));
        }

        public void Scroll(Vector2 pixel, float delta)
        {
            float ticks = Mathf.Abs(delta) >= 20 ? delta / 120f : delta;
            Zoom(pixel, Mathf.Pow(.87f, Mathf.Clamp(ticks, -4f, 4f)));
        }

        public void Rotate(float degrees) => desiredYaw += degrees;
        public void Pan(Vector3 delta, bool overUi) { if (!overUi) target = Clamp(target + delta); }

        public void ConsumePointer()
        {
            consumed = Time.frameCount;
            button = -1;
            IsDragging = false;
        }

        public bool OverUI(Vector2 pixel)
        {
            if (Root?.panel == null) return false;
            var pos = RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(pixel.x, Screen.height - pixel.y));
            var hit = Root.panel.Pick(pos);
            return hit != null && hit != Root && Root.Contains(hit);
        }

        void Pointer(Mouse mouse, Vector2 pixel)
        {
            bool ui = OverUI(pixel);
            if (ui) { ConsumePointer(); return; }
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0) Scroll(pixel, wheel);
            if (mouse.middleButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                mouse.leftButton.wasPressedThisFrame)
            {
                BeginDrag(pixel, mouse.middleButton.isPressed ? 2 : mouse.rightButton.isPressed ? 1 : 0);
            }
            if (button < 0) return;
            if (!(button == 2 ? mouse.middleButton : button == 1 ? mouse.rightButton : mouse.leftButton).isPressed)
            {
                if (button == 0 && !IsDragging)
                {
                    groundClickFrame = Time.frameCount;
                    if (Time.unscaledTime - clickTime < .32f && (pixel - lastClick).sqrMagnitude < 36)
                        ResetView();
                    clickTime = Time.unscaledTime;
                    lastClick = pixel;
                }
                ConsumePointer();
                return;
            }
            DragTo(pixel);
        }

        public void BeginDrag(Vector2 pixel, int mouseButton)
        {
            if ((mouseButton != 2 && Placing?.Invoke() == true) ||
                (mouseButton == 0 && OverModel?.Invoke(view.ScreenPointToRay(pixel)) == true))
            {
                ConsumePointer();
                return;
            }
            button = mouseButton;
            pressed = previous = pixel;
            IsDragging = false;
        }

        public void DragTo(Vector2 pixel)
        {
            if (button < 0) return;
            IsDragging |= (pixel - pressed).sqrMagnitude > 16;
            if (!IsDragging) return;
            if (button == 1) Rotate((pixel.x - previous.x) * .28f);
            else Pan(Ground(previous) - Ground(pixel), false);
            previous = pixel;
        }

        void LateUpdate()
        {
            if (!view) return;
            if (!Mathf.Approximately(aspect, view.aspect)) Focus(area, side, bottom);
            if (Blocked?.Invoke() == true || Root?.panel?.focusController.focusedElement is TextField)
            {
                ConsumePointer();
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null && consumed != Time.frameCount) Pointer(mouse, mouse.position.ReadValue());
            var k = Keyboard.current;
            float dt = Time.unscaledDeltaTime;
            if (k != null)
            {
                if (k.fKey.wasPressedThisFrame) ResetView();
                Rotate(((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0)) * 90 * dt);
                bool arrows = Placing?.Invoke() != true;
                var move = new Vector3((k.dKey.isPressed || arrows && k.rightArrowKey.isPressed ? 1 : 0) -
                    (k.aKey.isPressed || arrows && k.leftArrowKey.isPressed ? 1 : 0), 0,
                    (k.wKey.isPressed || arrows && k.upArrowKey.isPressed ? 1 : 0) -
                    (k.sKey.isPressed || arrows && k.downArrowKey.isPressed ? 1 : 0));
                if (move != Vector3.zero)
                    Pan(Quaternion.Euler(0, yaw, 0) * move.normalized * (distance * dt * .55f),
                        mouse != null && OverUI(mouse.position.ReadValue()));
            }
            Step(dt);
        }

        public void Step(float dt)
        {
            float t = ReducedMotion ? 1 : 1 - Mathf.Exp(-19 * dt);
            center = Vector3.Lerp(center, target, t);
            distance = Mathf.Lerp(distance, desiredDistance, t);
            yaw = Mathf.Lerp(yaw, desiredYaw, t);
            Apply();
        }
    }
}
