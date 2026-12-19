using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Presentation.Combat
{
    public sealed class CombatView : IDisposable
    {
        private readonly CombatPlayground scene;
        private readonly CombatRunner runner;
        private readonly Transform root;
        private readonly CrowdDrawBatch[] batches;
        private readonly CrowdHealthBars bars;
        private readonly Dictionary<int, CombatActor> actors = new();
        private readonly Dictionary<int, string> weapons = new();
        private readonly Dictionary<int, GameObject> structures = new();
        private readonly Dictionary<int, int> damage = new();
        private readonly Dictionary<int, Quaternion> facing = new();
        private readonly Dictionary<int, CombatEnemy> living = new();
        private readonly List<int> removed = new();
        private readonly List<(int batch, Vector3 point, Quaternion rotation, float start)> deaths = new();
        private readonly Dictionary<int, float> impacts = new();
        private readonly Dictionary<string, Landing> boats = new();
        private readonly Dictionary<int, (Vector3 from, Vector3 entry, float start)> arrivals = new();
        private readonly List<(int batch, Vector3 gate, float time)> approaches = new();
        private const float WalkIn = 2.4f;
        private float intro;
        private readonly List<Vector3> occupied = new();
        private readonly HashSet<GridCell> blocked = new();
        private readonly Dictionary<int, (Vector3 offset, float time)> offsets = new();

        public static Vector3 HallCenter(CombatLayout layout) =>
            Point(layout.Grid.Center(layout.TownHallCell)) + new Vector3(1, 0, 1) * (layout.Grid.CellMm * .0005f);

        public void Advance(double seconds)
        {
            if (intro > 0)
            {
                float speed = runner.DoubleSpeed ? 2 : 1;
                double used = Math.Min(seconds, intro / speed);
                intro = Mathf.Max(0, intro - (float)used * speed);
                seconds -= used;
            }
            runner.Advance(seconds, AfterTick);
        }

        private Vector3 Surface(Vector3 point)
        {
            if (scene.Beach && scene.Beach.Raycast(new Ray(point + Vector3.up * 10, Vector3.down), out var hit, 20))
                point.y = Mathf.Max(-2.94f, hit.point.y + .06f);
            return point;
        }

        private void Approach(float time)
        {
            foreach (var (batch, gate, due) in approaches)
            {
                float left = due - time;
                if (left <= 0 || left > WalkIn) continue;
                var point = Surface(gate + Vector3.left * (left * 4.4f));
                batches[batch].Add(point, Quaternion.LookRotation(Vector3.right),
                    scene.Models[batch].Clips[0].FrameAt(WalkIn - left));
            }
        }

        private sealed class Landing
        {
            public Transform Hull;
            public Vector3 Dock, Bow;
            public float Time;
            public long Tick;
            public int Passengers;
            public LineRenderer Foam;
        }

        private void PrepareBoats(CombatState state)
        {
            if (scene.Landings == null) return;
            var wave = state.Config.Waves.Single(w => w.Index == state.WaveIndex);
            var timeline = new BattleTimeline(wave, state.Config.TickMs);
            foreach (var (point, code, tick) in timeline.GateEntries)
            {
                int batch = Batch(state.Config.Enemies.Single(e => e.Code == code).Id);
                if (batch < 0) continue;
                var spawn = state.Layout.SpawnPoints.Single(s => s.Id == point);
                approaches.Add((batch, Point(state.Layout.Grid.Center(spawn.Cell)), tick * state.Config.TickMs * .001f));
                if (tick == 1) intro = WalkIn;
            }
            foreach (var (group, point, tick) in timeline.Landings)
            {
                var source = scene.Landings.Single(x => x.name == point);
                var hull = Object.Instantiate(source, root, true).transform;
                var foam = new GameObject("Bow wave").AddComponent<LineRenderer>();
                foam.transform.SetParent(hull, false);
                foam.sharedMaterial = scene.Bars;
                foam.useWorldSpace = false;
                foam.positionCount = 13;
                foam.startColor = foam.endColor = new Color(.74f, .98f, 1);
                for (int i = 0; i <= 12; i++)
                {
                    float x = (i - 6) / 6f;
                    foam.SetPosition(i, new Vector3(x * 2.1f, .16f, 2 - 4 * x * x));
                }
                boats[group] = new Landing
                {
                    Hull = hull, Dock = hull.position, Tick = tick, Foam = foam,
                    Bow = hull.GetComponentsInChildren<Transform>(true).Single(t => t.name == "ramp").position,
                    Time = tick * state.Config.TickMs * .001f
                };
            }
        }

        private void Sail(float time)
        {
            foreach (var boat in boats.Values)
            {
                float age = time - boat.Time;
                bool visible = age >= -4 && age <= 5;
                if (boat.Hull.gameObject.activeSelf != visible) boat.Hull.gameObject.SetActive(visible);
                if (!visible) continue;
                float distance = Mathf.SmoothStep(0, 14, age < 0 ? -age / 4 : (age - 1.5f) / 3.5f);
                boat.Hull.position = boat.Dock - boat.Hull.forward * distance;
                boat.Foam.enabled = !reducedMotion;
                boat.Foam.widthMultiplier = .12f + .32f * Mathf.Clamp01(1 - Mathf.Abs(age) * 2);
            }
        }
        private readonly List<(Transform arrow, Vector3 from, Vector3 to, float start)> arrows = new();
        private readonly Dictionary<int, Transform> shadows = new();
        private Mesh shadowMesh;
        private readonly AudioSource audio;
        private bool reducedMotion;
        public void ConfigureEffects(float volume, bool reduce)
        {
            audio.volume = volume;
            reducedMotion = reduce;
            if (reduce)
                foreach (var emitter in root.GetComponentsInChildren<ParticleSystem>())
                    emitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private int hallHp;
        private readonly Vector3 hall;
        private readonly Dictionary<string, GameObject> prefabs;

        private readonly IReadOnlyList<IslandBuilding> buildings;

        public CombatView(CombatPlayground scene, CombatRunner runner, IReadOnlyList<IslandBuilding> buildings = null)
        {
            this.buildings = buildings;
            this.scene = scene;
            this.runner = runner;
            prefabs = scene.Prefabs.Where(x => x).ToDictionary(x => x.name);
            root = new GameObject("Wave").transform;
            audio = root.gameObject.AddComponent<AudioSource>();
            bars = new CrowdHealthBars(scene.Bars, 256, scene.ViewCamera);
            batches = scene.Models.Select(model => new CrowdDrawBatch(model, 64, scene.ViewCamera)).ToArray();
            var state = runner.State;
            hall = HallCenter(state.Layout);
            foreach (var slot in state.Layout.Slots)
                if (state.Layout.Grid.TryGetCell(slot.Position, out var pad)) blocked.Add(pad);
            var anchor = state.Layout.TownHallCell;
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                    blocked.Add(new GridCell(anchor.Column + x, anchor.Row + y));
            hallHp = state.TownHallHp;
            PrepareBoats(state);
            Fit(BuildingModels.Spawn(prefabs.Values, BuildingModels.Name("town_hall",
                buildings?.FirstOrDefault(b => b.Type == "town_hall")?.Level ?? 2), hall, root), hall, 4, 4);
            foreach (var item in state.Structures) Building(item);
            foreach (var tower in state.Towers)
                Add(tower.EntityId, "Turret_" + Kind(tower.Type.Id) + "_Lv" + tower.Level,
                    scene.Feet[tower.Slot.Id - 1], tower.Type.Id);
            foreach (var squad in state.Squads)
                foreach (var robot in squad.Robots)
                    if (robot.Hp > 0)
                        Add(robot.EntityId, "Robot_" + Kind(squad.Type.Id) +
                            (squad.Type.Id == "guard_squad" ? "" : "_Lv1"), Point(robot.Position), squad.Type.Id);
        }

        private static string Kind(string id) => char.ToUpperInvariant(id[0]) + id.Split('_')[0].Substring(1);
        public static Vector3 Point(PositionMm p) => new(p.X * .001f, .06f, p.Y * .001f);
        public static Vector3 Interpolate(CombatRunner runner, CombatUnit unit) =>
            Vector3.Lerp(Point(runner.Previous(unit)), Point(unit.Position), runner.Alpha);

        private GameObject Spawn(string name, Vector3 point, float yaw = 0) =>
            Object.Instantiate(prefabs["PF_" + name], point, Quaternion.Euler(0, yaw, 0), root);

        private void Add(int id, string name, Vector3 point, string weapon)
        {
            actors.Add(id, CombatActor.Bind(Spawn(name, point)));
            weapons.Add(id, weapon);
        }

        private static void Fit(GameObject model, Vector3 center, float width, float depth)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = Mathf.Min(1, width / bounds.size.x, depth / bounds.size.z);
            model.transform.localScale *= scale;
            var offset = (center - bounds.center) * scale;
            offset.y = 0;
            model.transform.position += offset;
        }

        public static GameObject Perimeter(CombatPlayground scene, StructurePlacement placement,
            CombatGrid grid, Transform parent)
        {
            bool gate = placement.Type == "gate";
            var model = new GameObject(gate ? "Open gate" : "Wall");
            model.transform.SetParent(parent, false);
            bool vertical = placement.Cell.Column == 0 || placement.Cell.Column == grid.Columns - 1;
            model.transform.SetPositionAndRotation(Point(grid.Center(placement.Cell)),
                Quaternion.Euler(0, vertical ? 90 : 0, 0));
            if (vertical && (placement.Cell.Row == 0 || placement.Cell.Row == grid.Rows - 1))
                model.transform.localScale = new Vector3(1, 1, 2);
            model.AddComponent<MeshFilter>().sharedMesh = gate ? scene.OpenGate : scene.WallTile;
            model.AddComponent<MeshRenderer>().sharedMaterial = scene.Masonry;
            return model;
        }

        private void Building(CombatStructure item)
        {
            int stage = item.Hp == 0 ? 2 : item.Hp < item.MaxHp ? 1 : 0;
            int id = item.EntityId;
            if (damage.TryGetValue(id, out int old))
            {
                if (old == stage) return;
                if (stage == 2) Effect("SFX-GATE", Point(item.Position));
            }
            damage[id] = stage;
            string type = item.Placement.Type;
            bool wall = type == "wall";
            Vector3 p = Point(item.Position);
            if (structures.TryGetValue(id, out var previous)) Object.Destroy(previous);
            if (stage == 2)
            {
                for (int x = 0; x < item.Placement.Width; x++)
                    for (int y = 0; y < item.Placement.Height; y++)
                        blocked.Remove(new GridCell(item.Placement.Cell.Column + x, item.Placement.Cell.Row + y));
                foreach (var slot in runner.State.Layout.Slots)
                    if (runner.State.Layout.Grid.TryGetCell(slot.Position, out var pad)) blocked.Add(pad);
                bool debris = type is "tree" or "crate" or "gate" ||
                    BuildingModels.IsBuildingProp(BuildingModels.Name(type, item.Placement.Level) ?? "");
                string ruin = wall ? "Env_Wall_Ruined" : debris
                    ? "Ruin_Overlay_Debris" : "Bld_House_Ruined";
                structures[id] = BuildingModels.Spawn(prefabs.Values, "PF_" + ruin, p, root, wall && (p.x < 2 || p.x > 46) ? 90 : 0);
                var ruinModel = structures[id];
                Fit(ruinModel, p, item.Placement.Width * 2, item.Placement.Height * 2);
                var scale = ruinModel.transform.localScale;
                ruinModel.transform.localScale = new Vector3(scale.x, scale.y * .18f, scale.z);
                return;
            }
            if (type != "gate")
                for (int x = 0; x < item.Placement.Width; x++)
                    for (int y = 0; y < item.Placement.Height; y++)
                        blocked.Add(new GridCell(item.Placement.Cell.Column + x, item.Placement.Cell.Row + y));
            int rotation = buildings?.FirstOrDefault(b => b.Id == item.Placement.Id)?.Rotation ?? 0;
            var model = wall || type == "gate" ? Perimeter(scene, item.Placement, runner.State.Layout.Grid, root)
                : BuildingModels.Spawn(prefabs.Values, BuildingModels.Name(type, item.Placement.Level), p, root, rotation * 90);
            if (!wall && type != "gate") Fit(model, p, item.Placement.Width * 2, item.Placement.Height * 2);
            structures[id] = model;
            if (stage == 1)
            {
                BuildingModels.Spawn(prefabs.Values, "PF_Ruin_Overlay_Debris", p + Vector3.back * .8f, model.transform);
                BuildingModels.Spawn(prefabs.Values, "PF_Ruin_Overlay_Smoke", p + Vector3.up * 1.4f, model.transform);
            }
        }

        public void Effect(string key, Vector3 point)
        {
            if (!scene.Fx.TryGet(key, out var entry)) return;
            if (entry.Prefab && !reducedMotion)
            {
                var effect = Object.Instantiate(entry.Prefab, point, Quaternion.identity, root);
                foreach (var emitter in effect.GetComponentsInChildren<ParticleSystem>())
                    if (!emitter.isPlaying) emitter.Play(false);
                Object.Destroy(effect, 2);
            }
            if (entry.Clips.Length > 0) audio.PlayOneShot(entry.Clips[0], entry.Volume);
        }

        // PF_Monster_Flyer already has an elevated Model child. Keep its root on the grid.
        public static Vector3 AimPoint(Vector3 ground, string type) =>
            ground + Vector3.up * (type == "flyer" ? 2.5f : 1f);

        private void PrepareFlyer(int id)
        {
            var pivot = actors[id].Pivot;
            foreach (var collider in pivot.GetComponentsInChildren<Collider>()) collider.enabled = false;
            var model = pivot.Find("Model");
            if (model) model.localPosition = AimPoint(Vector3.zero, "flyer");

            // A ground marker remains visible even when real-time shadows are disabled.
            if (!shadowMesh)
            {
                shadowMesh = new Mesh { name = "Flyer shadow" };
                var vertices = new Vector3[17];
                var triangles = new int[48];
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8;
                    vertices[i + 1] = new Vector3(.8f * Mathf.Cos(angle), 0, .48f * Mathf.Sin(angle));
                    triangles[i * 3 + 1] = i + 1;
                    triangles[i * 3 + 2] = (i + 1) % 16 + 1;
                }
                shadowMesh.vertices = vertices;
                shadowMesh.colors32 = Enumerable.Repeat(new Color32(52, 69, 52, 255), vertices.Length).ToArray();
                shadowMesh.triangles = triangles;
            }
            var marker = new GameObject("Flyer shadow");
            marker.transform.SetParent(root, false);
            marker.AddComponent<MeshFilter>().sharedMesh = shadowMesh;
            marker.AddComponent<MeshRenderer>().sharedMaterial = scene.Bars;
            shadows.Add(id, marker.transform);
        }

        private void Fire(int id, CombatEnemy enemy)
        {
            if (!actors.TryGetValue(id, out var actor)) return;
            Vector3 target = AimPoint(Point(enemy.Position), enemy.Type.Id);
            actor.Face(target - actor.Pivot.position);
            actor.Strike();
            impacts[enemy.EntityId] = runner.State.TickCount * runner.State.Config.TickMs * .001f;
            string weapon = weapons[id];
            if (weapon == "guard_squad")
            {
                Effect("SFX-HIT", target);
                return;
            }
            bool cannon = weapon.StartsWith("cannon");
            bool frost = weapon.StartsWith("frost");
            Effect(cannon ? "FX-MUZZLE-CANNON" : "FX-MUZZLE-ARROW", actor.Muzzle.position);
            if ((weapon is "bolt_tower" or "archer_squad") && prefabs.ContainsKey("PF_Proj_Arrow"))
            {
                var from = actor.Muzzle.position;
                var arrow = Spawn("Proj_Arrow", from).transform;
                if ((target - from).sqrMagnitude > .0001f) arrow.rotation = Quaternion.LookRotation(target - from);
                arrows.Add((arrow, from, target, impacts[enemy.EntityId]));
            }
            Effect(cannon ? "FX-EXPLODE" : frost ? "FX-HIT-FROST" : "FX-HIT-ARROW", target);
        }

        private static int Batch(string id) => id switch { "normal" => 0, "fast" => 1, "tank" => 2, _ => -1 };

        public void AfterTick(CombatState state)
        {
            CombatContacts.Read(state, Fire);
            foreach (var boat in boats.Values)
                if (state.TickCount == boat.Tick) Effect("SFX-GATE", boat.Bow);
            if (state.TownHallHp != hallHp)
            {
                hallHp = state.TownHallHp;
                Effect("FX-BASE-HIT", hall);
            }
            foreach (var structure in state.Structures) Building(structure);
            foreach (var squad in state.Squads)
                foreach (var robot in squad.Robots)
                    if (robot.Hp == 0 && actors.TryGetValue(robot.EntityId, out var actor)) actor.Die();

            foreach (var enemy in state.Enemies)
            {
                int id = enemy.EntityId;
                if (!living.ContainsKey(id))
                {
                    living.Add(id, enemy);
                    facing[id] = Quaternion.LookRotation(hall - Point(enemy.Position));
                    if (Batch(enemy.Type.Id) < 0)
                        Add(id, "Monster_" + Kind(enemy.Type.Id), Point(enemy.Position), enemy.Type.Id);
                    if (enemy.Type.Id == "flyer") PrepareFlyer(id);
                    float born = state.TickCount * state.Config.TickMs * .001f;
                    if (enemy.Type.Id == "flyer")
                        arrivals[id] = (Point(enemy.Position) + Vector3.left * 9, Point(enemy.Position), born);
                    else if (enemy.BoatGroupId != null && boats.TryGetValue(enemy.BoatGroupId, out var boat))
                    {
                        // Two files on deck, then one at the breach. The delay is visual only.
                        int seat = boat.Passengers++;
                        var gap = state.Layout.SpawnPoints.Single(s => s.Id == enemy.SpawnPointId);
                        arrivals[id] = (boat.Bow + boat.Hull.right * (seat % 2 == 0 ? -.59f : .59f)
                            - boat.Hull.forward * (seat / 2) * 1.16f, Point(state.Layout.Grid.Center(gap.Cell)),
                            born + seat * .18f);
                    }
                }
                if (actors.TryGetValue(id, out var special) && CombatContacts.Fired(enemy, enemy.Type.CooldownMs, state))
                    special.Strike();
            }
            removed.Clear();
            foreach (var pair in living)
                if (pair.Value.Hp == 0)
                {
                    removed.Add(pair.Key);
                    arrivals.Remove(pair.Key);
                    var ground = Point(pair.Value.Position);
                    if (shadows.TryGetValue(pair.Key, out var shadow))
                    {
                        Object.Destroy(shadow.gameObject);
                        shadows.Remove(pair.Key);
                        ground = AimPoint(ground, "flyer");
                    }
                    Effect("FX-MONSTER-DIE", ground);
                    if (actors.TryGetValue(pair.Key, out var actor)) actor.Die();
                    else deaths.Add((Batch(pair.Value.Type.Id), Point(pair.Value.Position), facing[pair.Key],
                        state.TickCount * state.Config.TickMs * .001f));
                }
            foreach (int id in removed) living.Remove(id);
        }

        public void Render(bool submit = true)
        {
            var state = runner.State;
            float time = (state.TickCount + runner.Alpha) * state.Config.TickMs * .001f;
            if (state.TickCount == 0) time -= intro;
            Approach(time);
            Sail(time);
            occupied.Clear();
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                var shot = arrows[i];
                float progress = (time - shot.start) / .16f;
                if (progress >= 1)
                {
                    Object.Destroy(shot.arrow.gameObject);
                    arrows.RemoveAt(i);
                }
                else shot.arrow.position = Vector3.Lerp(shot.from, shot.to, .2f + .8f * progress);
            }
            foreach (var item in state.Structures)
                if (item.Hp > 0 && item.Hp < item.MaxHp && item.Placement.Type is "wall" or "gate")
                    bars.Add(Point(item.Position) + Vector3.up * 1.6f, (float)item.Hp / item.MaxHp, true);
            foreach (var tower in state.Towers)
            {
                var actor = actors[tower.EntityId];
                if (tower.Hp == 0) actor.Pivot.gameObject.SetActive(false);
                else bars.Add(actor.Pivot.position + Vector3.up * 2, (float)tower.Hp / tower.MaxHp, true);
            }
            foreach (var squad in state.Squads)
                foreach (var robot in squad.Robots)
                    if (robot.Hp > 0) Unit(robot, -1, true, time);
            foreach (var enemy in state.Enemies) Unit(enemy, Batch(enemy.Type.Id), false, time);
            for (int i = deaths.Count - 1; i >= 0; i--)
            {
                var death = deaths[i];
                float elapsed = time - death.start;
                var clip = scene.Models[death.batch].Clips[2];
                if (elapsed >= clip.Duration) deaths.RemoveAt(i);
                else batches[death.batch].Add(death.point, death.rotation, clip.FrameAt(elapsed));
            }
            foreach (var batch in batches) batch.Draw(submit);
            bars.Draw(submit);
        }

        private void Unit(CombatUnit unit, int batch, bool robot, float time)
        {
            int id = unit.EntityId;
            Vector3 point = Interpolate(runner, unit);
            Vector3 direction = Point(unit.Position) - Point(runner.Previous(unit));
            if (!robot && arrivals.TryGetValue(id, out var arrival))
            {
                bool flyer = shadows.ContainsKey(id);
                float progress = (time - arrival.start) / (flyer ? 1.2f : 2.8f);
                if (progress >= 1) arrivals.Remove(id);
                else
                {
                    if (flyer) point = Vector3.Lerp(arrival.from, point, progress);
                    else if (progress < .72f)
                    {
                        direction = arrival.entry - arrival.from;
                        point = Vector3.Lerp(arrival.from, arrival.entry, progress / .72f);
                        if (progress > 0) point = Surface(point);
                        else direction = Vector3.zero;
                    }
                    else
                    {
                        direction = point - arrival.entry;
                        point = Vector3.Lerp(arrival.entry, point, (progress - .72f) / .28f);
                    }
                    direction.y = 0;
                }
            }
            if (!shadows.ContainsKey(id)) point = Separate(id, point, time);
            bool moving = direction.sqrMagnitude > .0004f;
            float height = 2f;
            if (batch >= 0)
            {
                if (moving) facing[id] = Quaternion.LookRotation(direction);
                var model = scene.Models[batch];
                height = model.Height;
                int frame = impacts.TryGetValue(id, out float hit) && time - hit < model.Clips[1].Duration
                    ? model.Clips[1].FrameAt(time - hit) : model.Clips[0].FrameAt(time + id * .137f);
                batches[batch].Add(point, facing[id], frame);
            }
            else
            {
                var actor = actors[id];
                actor.Pivot.position = point;
                if (shadows.TryGetValue(id, out var shadow))
                {
                    shadow.position = point;
                    height = 4f;
                }
                if (moving) actor.Face(direction, robot);
                actor.Motion(moving, time, runner.DoubleSpeed ? 2 : 1);
            }
            bars.Add(point + Vector3.up * (height + .2f), (float)unit.Hp / unit.MaxHp, robot);
        }

        // Resolve coincident simulation positions only in the view. Prefer the last
        // free offset so a stationary formation does not shuffle every frame.
        private Vector3 Separate(int id, Vector3 center, float time)
        {
            float cell = runner.State.Layout.Grid.CellMm * .001f;
            bool Free(Vector3 p)
            {
                foreach (var other in occupied)
                    if ((other - p).sqrMagnitude < 1.21f) return false;
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        if (blocked.Contains(new GridCell(Mathf.FloorToInt((p.x + x * .46f) / cell),
                            Mathf.FloorToInt((p.z + z * .46f) / cell)))) return false;
                return true;
            }
            offsets.TryGetValue(id, out var previous);
            var offset = previous.offset;
            var closer = Vector3.MoveTowards(offset, Vector3.zero, 4 * Mathf.Max(0, time - previous.time));
            if (Free(center + closer)) offset = closer;
            else if (!Free(center + offset))
            {
                for (int i = 0; i < 48; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    var step = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.12f;
                    var candidate = step * (1 + i / 8);
                    if (!Free(center + candidate)) continue;
                    bool clear = true;
                    for (int j = 1; j <= i / 8; j++)
                        if (blocked.Contains(new GridCell(Mathf.FloorToInt((center.x + step.x * j) / cell),
                            Mathf.FloorToInt((center.z + step.z * j) / cell)))) clear = false;
                    if (!clear) continue;
                    offset = candidate;
                    break;
                }
            }
            offsets[id] = (offset, time);
            occupied.Add(center + offset);
            return center + offset;
        }

        public void Dispose()
        {
            bars.Dispose();
            if (shadowMesh)
            {
                if (UnityEngine.Application.isPlaying) Object.Destroy(shadowMesh);
                else Object.DestroyImmediate(shadowMesh);
            }
            root.gameObject.SetActive(false);
            if (UnityEngine.Application.isPlaying) Object.Destroy(root.gameObject);
            else Object.DestroyImmediate(root.gameObject);
        }
    }
}
