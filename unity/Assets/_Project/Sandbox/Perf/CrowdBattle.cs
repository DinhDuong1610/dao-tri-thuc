using System;
using Unity.Profiling;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Perf
{
    public sealed class CrowdBattle : MonoBehaviour
    {
        public const int MaxPerSide = 120;
        private const int Families = 6;
        private const int MovePose = 0, AttackPose = 1, DiePose = 2;
        private const float Step = 1f / 60f;
        private const float ContactRange = 2.6f;
        private const float RespawnGap = 0.12f;
        private static readonly ProfilerMarker UpdateMarker = new ProfilerMarker("PerfCrowd.StepAndRender");

        [SerializeField] private int _columns, _rows, _goal, _gate, _beach;
        [SerializeField] private float _cellSize;
        [SerializeField] private float[] _heights;
        [SerializeField] private bool[] _walkable;
        [SerializeField] private CrowdModel[] _models;
        [SerializeField] private Material _barMaterial;
        private CrowdFlowField _flow;
        private Actor[] _actors;
        private CrowdDrawBatch[] _batches;
        private CrowdHealthBars _bars;
        private int _monsters;
        private float _accumulator;
        internal int MonsterRespawns { get; private set; }
        internal int RobotAttackStarts { get; private set; }

        public void Configure(int columns, int rows, float cellSize, float[] heights, bool[] walkable,
            int goal, int gate, int beach, CrowdModel[] models, Material bars)
        {
            _columns = columns;
            _rows = rows;
            _cellSize = cellSize;
            _heights = heights;
            _walkable = walkable;
            _goal = goal;
            _gate = gate;
            _beach = beach;
            _models = models;
            _barMaterial = bars;
        }

        public static int MonsterFamily(int index) => (index % 10) switch
        {
            1 or 4 or 7 => 1,
            8 => 2,
            _ => 0
        };

        internal void Begin(Camera camera, int monsters, int robots, bool baked, bool bars)
        {
            if (baked && (!SystemInfo.supportsInstancing || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf)))
                throw new InvalidOperationException("Baked crowd needs GPU instancing and RGBAHalf textures.");
            _monsters = monsters;
            _flow = new CrowdFlowField(_columns, _rows, _cellSize, _heights, _walkable, _goal);
            _actors = new Actor[monsters + robots];
            _batches = new CrowdDrawBatch[Families];
            var familyCounts = new int[Families];
            for (int i = 0; i < _actors.Length; i++)
            {
                bool monster = i < monsters;
                int family = monster ? MonsterFamily(i) : 3 + (i - monsters) % 3;
                var actor = new Actor
                {
                    Family = family,
                    Source = (i & 1) == 0 ? _gate : _beach,
                    Facing = Quaternion.identity,
                    LastVisualRevision = -1
                };
                if (monster)
                {
                    // Prime both streams so the scene is busy during warmup.
                    int cell = actor.Source;
                    int steps = (i * 17 / 2) % Mathf.Max(1, _flow.Distance(cell));
                    for (int step = 0; step < steps; step++)
                        cell = _flow.Downhill(cell, i);
                    Spawn(ref actor, i, cell);
                }
                else
                {
                    Spawn(ref actor, i, _goal);
                    actor.Facing = Quaternion.Euler(0f, 270f, 0f);
                }

                if (!baked)
                {
                    var instance = Instantiate(_models[family].Prefab, actor.Position, actor.Facing, transform);
                    actor.Animator = instance.GetComponentInChildren<Animator>();
                    actor.Animator.cullingMode = AnimatorCullingMode.CullCompletely;
                    actor.Animator.applyRootMotion = false;
                    actor.Visual = instance.transform;
                    // The sandbox supplies its own contacts.
                    foreach (var collider in instance.GetComponentsInChildren<Collider>())
                        collider.enabled = false;
                    foreach (var lod in instance.GetComponentsInChildren<LODGroup>())
                        lod.ForceLOD(0);
                }
                _actors[i] = actor;
                familyCounts[family]++;
            }

            if (baked)
                for (int family = 0; family < Families; family++)
                    _batches[family] = new CrowdDrawBatch(_models[family], familyCounts[family], camera);
            if (bars)
                _bars = new CrowdHealthBars(_barMaterial, _actors.Length, camera);
        }

        internal void Tick(float delta)
        {
            using var marker = UpdateMarker.Auto();
            _accumulator += Mathf.Min(delta, 0.2f);
            while (_accumulator >= Step)
            {
                Simulate();
                _accumulator -= Step;
            }
            Draw();
        }

        private void Simulate()
        {
            for (int i = 0; i < _actors.Length; i++)
            {
                ref var actor = ref _actors[i];
                actor.Age += Step;
                if (i >= _monsters)
                {
                    AdvanceRobot(i);
                    continue;
                }

                if (actor.Pose == DiePose)
                {
                    if (actor.Age >= _models[actor.Family].Clips[DiePose].Duration + RespawnGap)
                    {
                        Spawn(ref actor, i, actor.Source);
                        MonsterRespawns++;
                    }
                    continue;
                }

                int cell = _flow.Cell(actor.Position);
                int next = _flow.Downhill(cell, i);
                if (cell == _goal)
                    actor.Health -= Step * 0.8f;
                else if (actor.TakingDamage)
                    actor.Health -= Step / 2.5f;
                if (actor.Health <= 0f)
                {
                    ChangePose(ref actor, DiePose);
                    continue;
                }
                if (actor.Pose == AttackPose && actor.Age >= _models[actor.Family].Clips[AttackPose].Duration)
                    ChangePose(ref actor, MovePose);
                Vector3 direction = Flat(_flow.Center(next) - actor.Position);
                Move(i, direction, _models[actor.Family].Speed);
            }
        }

        private void AdvanceRobot(int index)
        {
            ref var actor = ref _actors[index];
            int target = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < _monsters; i++)
            {
                if (_actors[i].Pose == DiePose)
                    continue;
                float distance = Flat(_actors[i].Position - actor.Position).sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    target = i;
                }
            }
            if (target < 0)
            {
                if (actor.Pose != MovePose)
                    ChangePose(ref actor, MovePose);
                return;
            }

            Vector3 direction = Flat(_actors[target].Position - actor.Position);
            if (nearest <= ContactRange * ContactRange)
            {
                Face(ref actor, direction);
                float length = _models[actor.Family].Clips[AttackPose].Duration;
                if (actor.Pose != AttackPose || actor.Age >= length)
                {
                    ChangePose(ref actor, AttackPose);
                    RobotAttackStarts++;
                }
                ref var monster = ref _actors[target];
                if (!monster.TakingDamage)
                {
                    monster.TakingDamage = true;
                    ChangePose(ref monster, AttackPose);
                }
                return;
            }

            if (actor.Pose != MovePose)
                ChangePose(ref actor, MovePose);
            Move(index, direction, _models[actor.Family].Speed);
        }

        private void Move(int index, Vector3 direction, float speed)
        {
            ref var actor = ref _actors[index];
            Vector3 repel = Vector3.zero;
            const float radius = 0.85f;
            for (int j = 0; j < _actors.Length; j++)
            {
                if (j == index || _actors[j].Pose == DiePose)
                    continue;
                Vector3 away = Flat(actor.Position - _actors[j].Position);
                float distanceSquared = away.sqrMagnitude;
                if (distanceSquared < radius * radius)
                    repel += away * (1f - Mathf.Sqrt(distanceSquared) / radius);
            }

            Vector3 velocity = Vector3.ClampMagnitude(direction * 3f, speed) +
                Vector3.ClampMagnitude(repel * 2.6f, 0.75f);
            Vector3 candidate = actor.Position + velocity * Step;
            int cell = _flow.Cell(candidate);
            if (_flow.Distance(cell) < 0)
            {
                velocity = Vector3.ClampMagnitude(direction * 3f, speed);
                candidate = actor.Position + velocity * Step;
                cell = _flow.Cell(candidate);
                if (_flow.Distance(cell) < 0)
                {
                    // Slide along an open edge when a robot's direct chase meets blocked ground.
                    candidate.z = actor.Position.z;
                    cell = _flow.Cell(candidate);
                    if (_flow.Distance(cell) < 0)
                    {
                        candidate = actor.Position + Vector3.forward * (velocity.z * Step);
                        cell = _flow.Cell(candidate);
                    }
                    if (_flow.Distance(cell) < 0)
                        return;
                }
            }
            Face(ref actor, Flat(candidate - actor.Position));
            actor.Position = _flow.ConformHeight(candidate, cell);
        }

        private void Spawn(ref Actor actor, int index, int cell)
        {
            Vector3 center = _flow.Center(cell);
            float angle = index * 2.399963f;
            var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (_cellSize * 0.36f);
            actor.Position = _flow.ConformHeight(center + offset, cell);
            actor.Health = 1f;
            actor.TakingDamage = false;
            ChangePose(ref actor, MovePose);
            Face(ref actor, Flat(_flow.Center(_flow.Downhill(cell, index)) - center));
        }

        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0;
            return direction;
        }

        private static void Face(ref Actor actor, Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.000001f)
                actor.Facing = Quaternion.LookRotation(direction);
        }

        private static void ChangePose(ref Actor actor, int pose)
        {
            actor.Pose = pose;
            actor.Age = 0;
            actor.Revision++;
        }

        internal void Draw()
        {
            for (int i = 0; i < _actors.Length; i++)
            {
                ref var actor = ref _actors[i];
                CrowdModel model = _models[actor.Family];
                CrowdClip clip = model.Clips[actor.Pose];
                bool visible = actor.Pose != DiePose || actor.Age < clip.Duration;
                if (actor.Visual != null)
                {
                    if (actor.Visual.gameObject.activeSelf != visible)
                        actor.Visual.gameObject.SetActive(visible);
                    if (visible)
                    {
                        actor.Visual.SetPositionAndRotation(actor.Position, actor.Facing);
                        if (actor.Revision != actor.LastVisualRevision)
                        {
                            actor.Animator.Play(clip.StateHash, 0, Mathf.Clamp01(actor.Age / clip.Duration));
                            actor.LastVisualRevision = actor.Revision;
                        }
                    }
                }
                else if (visible)
                {
                    _batches[actor.Family].Add(actor.Position, actor.Facing, clip.FrameAt(actor.Age));
                }

                if (visible && actor.Pose != DiePose)
                    _bars?.Add(actor.Position + Vector3.up * (model.Height + 0.2f), actor.Health, i >= _monsters);
            }

            foreach (var batch in _batches)
                batch?.Draw();
            _bars?.Draw();
        }

        private void OnDestroy() => _bars?.Dispose();

        private struct Actor
        {
            public int Family, Source, Pose, Revision, LastVisualRevision;
            public float Age, Health;
            public bool TakingDamage;
            public Vector3 Position;
            public Quaternion Facing;
            public Transform Visual;
            public Animator Animator;
        }
    }
}
