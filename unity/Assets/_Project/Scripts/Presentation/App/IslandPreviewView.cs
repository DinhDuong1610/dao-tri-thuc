using System.Collections;
using System.Linq;
using DaoTriThuc.Application.Ports;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        void BeginPlacement(string type, IslandBuilding moving = null, bool drag = false)
        {
            Close();
            ClearInteraction();
            dragging = drag;
            if (!drag) grabOffset = Vector3.zero;
            startedFrame = Time.frameCount;
            keyboardPlacement = false;
            lastPointer = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            placement = new IslandPlacement(rules, Snapshot(), home.Balance.Value, type, moving?.Id);
            if (moving != null && !moving.Stored)
            {
                original = Anchor(moving);
                original.gameObject.SetActive(false);
            }
            previewRoot = new GameObject("Placement");
            previewRoot.transform.SetParent(models.transform, false);
            ghost = BuildingModels.Spawn(Buildings, BuildingModels.Name(type, moving?.Level ?? 1),
                placement.Center, previewRoot.transform);
            ghostTint = Tint(new Color(.55f, .9f, 1, .29f));
            foreach (var mesh in ghost.GetComponentsInChildren<MeshRenderer>(true))
            {
                mesh.sharedMaterials = Enumerable.Repeat(ghostTint, mesh.sharedMaterials.Length).ToArray();
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            GameObject Tile(Material tint)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(tile.GetComponent<Collider>());
                tile.transform.SetParent(previewRoot.transform, false);
                tile.transform.rotation = Quaternion.Euler(90, 0, 0);
                var renderer = tile.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = tint;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return tile;
            }
            gridTint = Tint(new Color(.78f, .96f, 1, .55f));
            int cols = rules.Grid.Columns, rows = rules.Grid.Rows;
            gridTint.SetVector("_Grid", new Vector4(cols, rows, .35f, .035f));
            var grid = Tile(gridTint);
            grid.transform.localScale = new Vector3(cols * placement.Unit, rows * placement.Unit, 1);
            grid.transform.position = new Vector3(cols * placement.Unit / 2, .085f, rows * placement.Unit / 2);
            baseTint = Tint(Color.white);
            // Keep the placement border readable even over an occupied building.
            baseTint.SetFloat("_DepthTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            baseTint.renderQueue = 3100;
            footprint = Tile(baseTint);
            strip = Panel("placement-strip", false);
            var info = new VisualElement { pickingMode = PickingMode.Ignore };
            strip.Add(info);
            verdict = Caption(info, "", "building-title");
            Caption(info, vi["place.keys"], "building-keys");
            if (moving == null || moving.Stored) ActionButton(strip, vi["place.change"], BuildPanel);
            RefreshPreview();
        }

        void RefreshPreview()
        {
            ghost.transform.SetPositionAndRotation(placement.Center, Quaternion.Euler(0, placement.Rotation * 90, 0));
            footprint.transform.position = placement.Center + Vector3.up * .05f;
            footprint.transform.localScale = new Vector3(placement.Width * placement.Unit, placement.Height * placement.Unit, 1);
            var result = placement.Result;
            baseTint.color = result.Valid ? new Color(.05f, 1, .32f) : new Color(1, .045f, .04f);
            baseTint.SetVector("_Grid", new Vector4(placement.Width, placement.Height, 2, .16f));
            string reason = result.Valid ? vi["place.ready"] :
                result.Error == "MISSING_PREREQUISITE" ? string.Format(vi["build.adjacent"], Title(result.Reason)) :
                vi.TryGetValue("place." + result.Reason, out var hint) ? hint : Message(result.Error);
            if (result.Valid && result.Cost > 0)
                reason += " · " + string.Format(vi["place.cost"], result.Cost, home.Balance - result.Cost);
            verdict.text = Title(placement.Type.Type) + " · " + placement.Rotation * 90 + "° · " + reason;
            verdict.EnableInClassList("building-ok", result.Valid);
            verdict.EnableInClassList("building-error", !result.Valid);
        }

        void DropBuilding()
        {
            var command = placement?.Drop();
            if (command == null) return;
            Cue("SFX-UI-CLICK");
            ClearInteraction();
            SendIsland(command);
        }

        Material dustTint;

        void EmitDust(Transform anchor)
        {
            if (!dustTint)
            {
                dustTint = Tint(new Color(1, .83f, .55f, .65f));
                dustTint.SetVector("_Grid", new Vector4(-1, 0, 0, 0));
                dustTint.SetFloat("_Cull", 0);
            }
            var dust = new GameObject("Construction dust");
            dust.transform.SetParent(models.transform, false);
            dust.transform.position = anchor.position;
            var particles = dust.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var main = particles.main;
            main.loop = false;
            main.startLifetime = .52f;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = dustTint;
            particles.Play();
            for (int i = 0; i < 16; ++i)
            {
                var direction = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = direction * .85f, velocity = direction * 2.6f + Vector3.up * (1 + i % 3 * .35f),
                    startSize = .7f + i % 3 * .18f
                }, 1);
            }
            Destroy(dust, 1);
        }

        IEnumerator BuildFeedback(Transform anchor, int cost)
        {
            EmitDust(anchor);
            if (Sounds && Sounds.TryGet("FX-BUILD-DONE", out var cue) && cue.Prefab)
            {
                var fx = Instantiate(cue.Prefab, anchor.position, Quaternion.identity, models.transform);
                foreach (var emitter in fx.GetComponentsInChildren<ParticleSystem>())
                    if (!emitter.isPlaying) emitter.Play(false);
                Destroy(fx, 2);
            }
            var scale = anchor.localScale;
            var target = Need<Label>(page, "lbl-material");
            var amount = Caption(page, "−" + cost, "building-money");
            for (float t = 0; t < 1 && anchor && amount.panel != null; t += Time.unscaledDeltaTime / .72f)
            {
                anchor.localScale = scale * (1 + .18f * Mathf.Sin(t * Mathf.PI * 3) * (1 - t));
                var from = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, anchor.position + Vector3.up, WorldCamera);
                var pos = page.WorldToLocal(Vector2.Lerp(from, target.worldBound.center, t * t));
                amount.style.left = pos.x;
                amount.style.top = pos.y - Mathf.Sin(t * Mathf.PI) * 55;
                yield return null;
            }
            if (anchor) anchor.localScale = scale;
            amount.RemoveFromHierarchy();
        }
    }
}
