using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoTriThuc.Sandbox.Perf
{
    public sealed class PerfStage : MonoBehaviour
    {
        public const float Fov = 32f;
        public const float Pitch = 52f;
        public const float FrameAspect = 16f / 9f;
        private static readonly ProfilerMarker CameraMarker = new ProfilerMarker("PerfStage.Camera");
        private static readonly ProfilerMarker MonstersMarker = new ProfilerMarker("PerfStage.Monsters");
        // The T-121b camera looks from +X/-Z, toward the horned face of the gate.
        public const float InitialYaw = 315f;

        [SerializeField] private Camera _camera;
        [SerializeField] private Light _sun;
        [SerializeField] private GameObject _extraScatter;
        [SerializeField] private Volume _post;
        [SerializeField] private VolumeProfile _highPost;
        [SerializeField] private VolumeProfile _lowPost;
        [SerializeField] private LODGroup _islandLods;
        [SerializeField] private Transform[] _monsters;
        [SerializeField] private Vector3[] _waypoints;
        [SerializeField] private Vector3 _focus;
        [SerializeField] private Vector3[] _frameCorners;
        [SerializeField] private Vector3[] _orbitOffsets;
        [SerializeField] private float _monsterSpeed;
        [SerializeField] private Vector3 _battleFocus;
        [SerializeField] private Vector3 _battleOffset;
        [SerializeField] private float _battleShadows;
        [SerializeField] private float _overviewShadows;
        [SerializeField] private Renderer[] _robots;
        [SerializeField] private MeshFilter _lowIslandFilter;
        [SerializeField] private Mesh _lowIslandMesh;
        private bool _battle;

        private PerfPath _path;

        internal float CameraDistance => Vector3.Distance(_camera.transform.position, _battle ? _battleFocus : _focus);
        internal float ShadowDistance => _battle ? _battleShadows : _overviewShadows;
        internal float FrameWidth => PerfMath.FrameWidth(-(_battle ? _battleOffset : _orbitOffsets[0]).z);
        internal int ActiveIslandLod { get; private set; }
        internal string PostProfileName => _post.sharedProfile.name;
        public LODGroup IslandLods => _islandLods;
        public Vector3 PathStart => _waypoints[0];
        public Vector3 PathEnd => _waypoints[_waypoints.Length - 1];

        internal float IslandScreenFill()
        {
            float left = float.PositiveInfinity;
            float right = float.NegativeInfinity;
            foreach (var corner in _frameCorners)
            {
                float x = _camera.WorldToViewportPoint(corner).x;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
            }
            return Mathf.Clamp01(right) - Mathf.Clamp01(left);
        }

        internal float[] RobotScreenHeights()
        {
            var heights = new float[_robots.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                Bounds bounds = _robots[i].bounds;
                Vector3 top = _camera.WorldToViewportPoint(bounds.center + Vector3.up * bounds.extents.y);
                Vector3 bottom = _camera.WorldToViewportPoint(bounds.center - Vector3.up * bounds.extents.y);
                heights[i] = Mathf.Clamp01(top.y) - Mathf.Clamp01(bottom.y);
            }
            return heights;
        }

        internal bool HasActiveGlobalPost()
        {
            var data = _camera.GetUniversalAdditionalCameraData();
            return _post.isActiveAndEnabled && _post.isGlobal && _post.sharedProfile != null &&
                _post.weight == 1f && data.renderPostProcessing &&
                (data.volumeLayerMask.value & (1 << _post.gameObject.layer)) != 0;
        }

        public void Configure(Camera camera, Light sun, Volume post, VolumeProfile highPost, VolumeProfile lowPost,
            LODGroup islandLods, GameObject extraScatter, Transform[] monsters, Vector3[] waypoints,
            Vector3 focus, Vector3[] frameCorners, Vector3[] orbitOffsets, float monsterSpeed,
            Vector3 battleFocus, Vector3 battleOffset, float battleShadows, float overviewShadows, Renderer[] robots,
            MeshFilter lowIslandFilter, Mesh lowIslandMesh)
        {
            _camera = camera;
            _sun = sun;
            _post = post;
            _highPost = highPost;
            _lowPost = lowPost;
            _islandLods = islandLods;
            _extraScatter = extraScatter;
            _monsters = monsters;
            _waypoints = waypoints;
            _focus = focus;
            _frameCorners = frameCorners;
            _orbitOffsets = orbitOffsets;
            _monsterSpeed = monsterSpeed;
            _battleFocus = battleFocus;
            _battleOffset = battleOffset;
            _battleShadows = battleShadows;
            _overviewShadows = overviewShadows;
            _robots = robots;
            _lowIslandFilter = lowIslandFilter;
            _lowIslandMesh = lowIslandMesh;
            _battle = true;
            PoseCamera(0f);
        }

        internal void Prepare(bool high, int density, bool battle, string variant, bool crowd)
        {
            _battle = battle;
            PoseCamera(0f);
            _sun.shadows = (variant == "no-shadows" || variant == "original-low-uv-no-shadows") ? LightShadows.None :
                high ? LightShadows.Soft : LightShadows.Hard;
            if (variant == "always-animate")
            {
                foreach (var animator in GetComponentsInChildren<Animator>())
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            _post.sharedProfile = high ? _highPost : _lowPost;
            // A fixed island LOD per quality keeps the benchmark comparable throughout the orbit.
            ActiveIslandLod = high ? 0 : 1;
            if (!high && !variant.StartsWith("original-low-uv", System.StringComparison.Ordinal))
                _lowIslandFilter.sharedMesh = _lowIslandMesh;
            _islandLods.ForceLOD(ActiveIslandLod);
            _extraScatter.SetActive(density == 2);
            if (crowd)
            {
                foreach (var monster in _monsters)
                    monster.gameObject.SetActive(false);
                foreach (var robot in _robots)
                {
                    var anchor = robot.transform;
                    while (anchor.parent != transform)
                        anchor = anchor.parent;
                    anchor.gameObject.SetActive(false);
                }
            }
            else
            {
                _path = new PerfPath(_waypoints);
                PoseMonsters(0);
            }
        }

        internal CrowdBattle BeginCrowd(int monsters, int robots, bool baked, bool bars)
        {
            if (!TryGetComponent(out CrowdBattle crowd))
                throw new System.InvalidOperationException("Build PerfCrowd with build-perf.ps1 -Crowd first.");
            crowd.Begin(_camera, monsters, robots, baked, bars);
            return crowd;
        }

        internal void PoseCamera(float orbit)
        {
            using var marker = CameraMarker.Auto();
            Quaternion rotation = Quaternion.Euler(Pitch, InitialYaw + 360f * orbit, 0f);
            if (_battle)
            {
                _camera.transform.SetPositionAndRotation(_battleFocus + rotation * _battleOffset, rotation);
                return;
            }
            float sample = Mathf.Repeat(orbit, 1f) * _orbitOffsets.Length;
            int lower = (int)sample;
            Vector3 offset = Vector3.Lerp(_orbitOffsets[lower], _orbitOffsets[(lower + 1) % _orbitOffsets.Length],
                sample - lower);
            _camera.transform.SetPositionAndRotation(_focus + rotation * offset, rotation);
        }

        internal void PoseMonsters(double elapsed)
        {
            using var marker = MonstersMarker.Auto();
            float travel = (float)((elapsed * _monsterSpeed) % _path.Length);
            for (int i = 0; i < _monsters.Length; i++)
            {
                float distance = (travel + _path.Length * i / _monsters.Length) % _path.Length;
                Vector3 position = _path.AtDistance(distance, out Vector3 forward);
                _monsters[i].SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            }
        }
    }
}
