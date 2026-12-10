using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoTriThuc.Sandbox.Perf
{
    public sealed class PerfStage : MonoBehaviour
    {
        public const float Fov = 32f;
        public const float Pitch = 52f;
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

        private PerfPath _path;

        internal float CameraDistance => Vector3.Distance(_camera.transform.position, _focus);
        internal int ActiveIslandLod { get; private set; }
        internal string PostProfileName => _post.sharedProfile.name;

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

        internal bool HasActiveGlobalPost()
        {
            var data = _camera.GetUniversalAdditionalCameraData();
            return _post.isActiveAndEnabled && _post.isGlobal && _post.sharedProfile != null &&
                _post.weight == 1f && data.renderPostProcessing &&
                (data.volumeLayerMask.value & (1 << _post.gameObject.layer)) != 0;
        }

        public void Configure(Camera camera, Light sun, Volume post, VolumeProfile highPost, VolumeProfile lowPost,
            LODGroup islandLods, GameObject extraScatter, Transform[] monsters, Vector3[] waypoints,
            Vector3 focus, Vector3[] frameCorners, Vector3[] orbitOffsets, float monsterSpeed)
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
            PoseCamera(0f);
        }

        internal void Prepare(bool high, int density)
        {
            _path = new PerfPath(_waypoints);
            _sun.shadows = high ? LightShadows.Soft : LightShadows.Hard;
            _post.sharedProfile = high ? _highPost : _lowPost;
            // A fixed island LOD per quality keeps the benchmark comparable throughout the orbit.
            ActiveIslandLod = high ? 0 : 1;
            _islandLods.ForceLOD(ActiveIslandLod);
            _extraScatter.SetActive(density == 2);
            PoseMonsters(0);
        }

        internal void PoseCamera(float orbit)
        {
            Quaternion rotation = Quaternion.Euler(Pitch, InitialYaw + 360f * orbit, 0f);
            float sample = Mathf.Repeat(orbit, 1f) * _orbitOffsets.Length;
            int lower = (int)sample;
            Vector3 offset = Vector3.Lerp(_orbitOffsets[lower], _orbitOffsets[(lower + 1) % _orbitOffsets.Length],
                sample - lower);
            _camera.transform.SetPositionAndRotation(_focus + rotation * offset, rotation);
        }

        internal void PoseMonsters(double elapsed)
        {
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
