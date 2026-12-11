using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoTriThuc.Sandbox.Perf
{
    [RequireComponent(typeof(PerfStage))]
    public sealed class PerfProbe : MonoBehaviour
    {
        private static readonly ProfilerMarker SampleMarker = new ProfilerMarker("PerfProbe.Sample");
        private const double BytesPerMiB = 1024d * 1024d;
        private readonly List<double> _frameTimes = new List<double>(32768);
        private readonly Counter[] _counters =
        {
            new Counter("Triangles Count"), new Counter("Batches Count"), new Counter("SetPass Calls Count"),
            new Counter("Gfx Used Memory"), new Counter("System Used Memory"),
            new Counter("CPU Main Thread Frame Time"), new Counter("CPU Render Thread Frame Time")
        };

        private PerfStage _stage;
        private CrowdBattle _crowd;
        private string _crowdMode;
        private int _crowdMonsters, _crowdRobots, _crowdBars;
        private string _quality;
        private string _cameraPreset;
        private string _variant;
        private string _profile;
        private bool _recordingProfile;
        private bool _finished;
        private float[] _robotScreenHeights;
        private int _density;
        private string _output;
        private bool _overlay;
        private double _duration;
        private double _warmup;
        private double _launch;
        private double _begin;
        private double _previous;
        private bool _measuring;
        private int _width;
        private int _height;
        private int _renderers;
        private int _skinned;
        private float _displayMs;
        private string _shots;
        private float _cameraDistance;
        private float _shadowDistance;
        private float _shadowDepthBias;
        private float _islandScreenFill;
        private int _islandLod;
        private string _postProfile;
        private List<string> _postOverrides;
        private static readonly double[] ShotTimes = { 5d, 20d };

        private void Start()
        {
            try
            {
                if (Application.isEditor || !Debug.isDebugBuild ||
                    SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    throw new InvalidOperationException("Use a graphical Development player to measure PerfIsland.");

                var args = ReadArguments(Environment.GetCommandLineArgs());
                _quality = Value(args, "-perfQuality", "High");
                if (_quality != "High" && _quality != "Low")
                    throw new ArgumentException("-perfQuality must be High or Low.");
                _cameraPreset = Value(args, "-perfCamera", "battle");
                if (_cameraPreset != "battle" && _cameraPreset != "overview")
                    throw new ArgumentException("-perfCamera must be battle or overview.");
                _variant = Value(args, "-perfVariant", "default");
                switch (_variant)
                {
                    case "default":
                    case "always-animate":
                    case "no-shadows":
                    case "vsync":
                        break;
                    case "original-low-uv" when _quality == "Low":
                    case "original-low-uv-no-shadows" when _quality == "Low":
                        break;
                    default:
                        throw new ArgumentException($"Invalid diagnostic variant for {_quality}: {_variant}");
                }
                string density = Value(args, "-perfDensity", "1");
                if (density != "1" && density != "2")
                    throw new ArgumentException("-perfDensity must be 1 or 2.");
                _density = int.Parse(density, CultureInfo.InvariantCulture);
                bool crowd = args.ContainsKey("-perfCrowd");
                if (crowd)
                {
                    if (_cameraPreset != "battle")
                        throw new ArgumentException("-perfCrowd requires the battle camera.");
                    _crowdMode = Value(args, "-crowdMode", "animator");
                    if (_crowdMode != "animator" && _crowdMode != "baked")
                        throw new ArgumentException("-crowdMode must be animator or baked.");
                    _crowdMonsters = ReadCount(args, "-crowdMonsters", 20, CrowdBattle.MaxPerSide);
                    _crowdRobots = ReadCount(args, "-crowdRobots", 10, CrowdBattle.MaxPerSide);
                    _crowdBars = ReadCount(args, "-crowdBars", 1, 1);
                }
                else if (args.ContainsKey("-crowdMode") || args.ContainsKey("-crowdMonsters") ||
                    args.ContainsKey("-crowdRobots") || args.ContainsKey("-crowdBars"))
                    throw new ArgumentException("Crowd options require -perfCrowd.");
                _duration = ReadSeconds(args, "-perfSeconds", 30, false);
                _warmup = ReadSeconds(args, "-perfWarmup", 5, true);
                _overlay = args.ContainsKey("-perfOverlay");
                _output = Path.GetFullPath(Value(args, "-perfOut", "perf.json"));
                string shots = Value(args, "-perfShots", null);
                if (!string.IsNullOrEmpty(shots))
                {
                    _shots = Path.GetFullPath(shots);
                    Directory.CreateDirectory(_shots);
                }

                int level = Array.IndexOf(QualitySettings.names, _quality);
                var pipeline = level >= 0 ? QualitySettings.GetRenderPipelineAssetAt(level) : null;
                if (!(pipeline is UniversalRenderPipelineAsset urp) || urp.name != $"URP_{_quality}")
                    throw new InvalidOperationException($"Missing generated URP quality level: {_quality}.");
                QualitySettings.SetQualityLevel(level, true);
                QualitySettings.vSyncCount = _variant == "vsync" ? 1 : 0;
                Application.targetFrameRate = -1;
                Application.runInBackground = true;

                _stage = GetComponent<PerfStage>();
                _stage.Prepare(_quality == "High", _density, _cameraPreset == "battle", _variant, crowd);
                if (crowd)
                    _crowd = _stage.BeginCrowd(_crowdMonsters, _crowdRobots, _crowdMode == "baked", _crowdBars == 1);
                urp.shadowDistance = _stage.ShadowDistance;
                foreach (var renderer in _stage.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled)
                    {
                        _renderers++;
                        if (renderer is SkinnedMeshRenderer)
                            _skinned++;
                    }
                }

                var handles = new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(handles);
                foreach (var counter in _counters)
                    counter.Open(handles);
                string profile = Value(args, "-perfProfile", null);
                if (profile != null)
                {
                    _profile = Path.GetFullPath(profile);
                    if (!string.Equals(Path.GetExtension(_profile), ".raw", StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("-perfProfile needs a .raw output path.");
                    Directory.CreateDirectory(Path.GetDirectoryName(_profile));
                    Profiler.logFile = _profile;
                    Profiler.enableBinaryLog = true;
                    Profiler.enabled = true;
                    _recordingProfile = true;
                }
                _launch = Time.unscaledTimeAsDouble;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void Update()
        {
            try
            {
                if (_finished)
                    return;

                double now = Time.unscaledTimeAsDouble;
                _displayMs = Time.unscaledDeltaTime * 1000f;
                if (_measuring)
                {
                    if (Screen.width != _width || Screen.height != _height)
                        throw new InvalidOperationException("Player resolution changed during measurement.");

                    double frameMs = (now - _previous) * 1000d;
                    if (frameMs > 0)
                    {
                        using var marker = SampleMarker.Auto();
                        _frameTimes.Add(frameMs);
                        foreach (var counter in _counters)
                            counter.Sample();
                    }
                    _previous = now;

                    if (now - _begin >= _duration)
                    {
                        _finished = true;
                        StopProfile();
                        WriteResult(now - _begin);
                        if (_shots == null)
                            Application.Quit(0);
                        else
                            StartCoroutine(CaptureShots());
                        return;
                    }

                    if (_cameraPreset == "overview")
                        _stage.PoseCamera(OrbitForElapsed(now - _begin));
                }
                else if (now - _launch >= _warmup)
                {
                    if (_postOverrides == null)
                    {
                        SampleScene();
                    }
                    else
                    {
                        _begin = _previous = now;
                        _measuring = true;
                        _width = Screen.width;
                        _height = Screen.height;
                    }
                }

                if (_crowd != null)
                    _crowd.Tick(Time.unscaledDeltaTime);
                else
                    _stage.PoseMonsters(now - _launch);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void SampleScene()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
                pipeline == null || pipeline.rendererDataList.Length != 1 ||
                !(pipeline.rendererDataList[0] is UniversalRendererData renderer) ||
                renderer == null || renderer.postProcessData == null || !_stage.HasActiveGlobalPost())
                throw new InvalidOperationException("PerfIsland post-processing is not configured on the active renderer and camera.");

            _cameraDistance = _stage.CameraDistance;
            _shadowDistance = pipeline.shadowDistance;
            _shadowDepthBias = pipeline.shadowDepthBias;
            _robotScreenHeights = _crowd == null ? _stage.RobotScreenHeights() : Array.Empty<float>();
            _islandScreenFill = _stage.IslandScreenFill();
            _islandLod = _stage.ActiveIslandLod;
            _postProfile = _stage.PostProfileName;

            // The sole camera has already rendered with this global Volume during warmup.
            var stack = VolumeManager.instance.stack;
            var components = new VolumeComponent[]
            {
                stack.GetComponent<Tonemapping>(), stack.GetComponent<ColorAdjustments>(),
                stack.GetComponent<Bloom>(), stack.GetComponent<Vignette>()
            };
            _postOverrides = new List<string>(components.Length);
            foreach (var component in components)
            {
                if (component != null && component.active && component is IPostProcessComponent effect && effect.IsActive())
                    _postOverrides.Add(component.GetType().Name);
            }

            bool high = _quality == "High";
            if (_postProfile != (high ? "PerfPostHigh" : "PerfPost") ||
                _postOverrides.Count != (high ? 4 : 2) ||
                !_postOverrides.Contains(nameof(Tonemapping)) || !_postOverrides.Contains(nameof(ColorAdjustments)))
                throw new InvalidOperationException($"Unexpected {_quality} post overrides: {string.Join(", ", _postOverrides)}.");
        }

        private void WriteResult(double elapsed)
        {
            var stats = PerfMath.FrameStats(_frameTimes);
            var unavailable = new Dictionary<string, string>();
            foreach (var counter in _counters)
            {
                if (counter.MissingReason != null)
                    unavailable.Add(counter.Name, counter.MissingReason);
            }

            var result = new
            {
                quality = _quality, density = _density, camera = _cameraPreset, variant = _variant,
                crowdMode = _crowdMode, crowdMonsters = _crowdMonsters, crowdRobots = _crowdRobots, crowdBars = _crowdBars,
                crowdRespawns = _crowd?.MonsterRespawns, crowdAttacks = _crowd?.RobotAttackStarts,
                profile = _profile, vSyncCount = QualitySettings.vSyncCount, resolution = new { width = _width, height = _height },
                gpu = SystemInfo.graphicsDeviceName, cpu = SystemInfo.processorType, ram = SystemInfo.systemMemorySize,
                seconds = elapsed, frames = _frameTimes.Count,
                fpsAvg = 1000d / stats.Average, fps1Low = 1000d / stats.P99,
                frameMsAvg = stats.Average, frameMsP50 = stats.P50, frameMsP95 = stats.P95, frameMsP99 = stats.P99,
                trisAvg = _counters[0].Average, trisMax = _counters[0].Max,
                batchesAvg = _counters[1].Average, batchesMax = _counters[1].Max,
                setPassAvg = _counters[2].Average, setPassMax = _counters[2].Max,
                gfxMemMB = _counters[3].Average / BytesPerMiB, systemMemMB = _counters[4].Average / BytesPerMiB,
                cpuMainMsAvg = _counters[5].Average / 1_000_000d,
                cpuRenderMsAvg = _counters[6].Average / 1_000_000d,
                cameraDistanceM = _cameraDistance, shadowDistanceM = _shadowDistance, shadowDepthBias = _shadowDepthBias,
                frameWidthAtFocusM = _stage.FrameWidth, robotScreenHeights = _robotScreenHeights,
                islandScreenFill = _islandScreenFill, postProfile = _postProfile, activePostOverrides = _postOverrides,
                activeLodIsland = _islandLod,
                skinnedRenderers = _skinned, renderers = _renderers, unavailableCounters = unavailable
            };
            Directory.CreateDirectory(Path.GetDirectoryName(_output));
            string temp = _output + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(result, Formatting.Indented));
            if (File.Exists(_output))
                File.Replace(temp, _output, null);
            else
                File.Move(temp, _output);
            Debug.Log($"PerfIsland wrote {_output}.");
        }

        private void OnGUI()
        {
            if (_overlay && _displayMs > 0)
                GUI.Box(new Rect(8f, 8f, 145f, 26f), $"{1000f / _displayMs:F1} FPS  {_displayMs:F2} ms");
        }

        private void StopProfile()
        {
            if (!_recordingProfile)
                return;
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = string.Empty;
            _recordingProfile = false;
        }

        private void OnDisable()
        {
            StopProfile();
            foreach (var counter in _counters)
                counter.Dispose();
        }

        private void Fail(Exception error)
        {
            Debug.LogException(error);
            enabled = false;
            Application.Quit(1);
        }

        private static Dictionary<string, string> ReadArguments(string[] commandLine)
        {
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < commandLine.Length; i++)
            {
                string key = commandLine[i];
                switch (key)
                {
                    case "-perfOverlay":
                    case "-perfCrowd":
                        args.Add(key, null);
                        break;
                    case "-perfQuality":
                    case "-perfDensity":
                    case "-perfSeconds":
                    case "-perfWarmup":
                    case "-perfOut":
                    case "-perfShots":
                    case "-perfCamera":
                    case "-perfProfile":
                    case "-perfVariant":
                    case "-crowdMonsters":
                    case "-crowdRobots":
                    case "-crowdMode":
                    case "-crowdBars":
                        if (i + 1 == commandLine.Length || commandLine[i + 1].StartsWith("-", StringComparison.Ordinal)
                            || string.IsNullOrWhiteSpace(commandLine[i + 1]))
                            throw new ArgumentException($"Missing value for {key}.");
                        args.Add(key, commandLine[++i]);
                        break;
                    default:
                        if (key.StartsWith("-perf", StringComparison.OrdinalIgnoreCase) ||
                            key.StartsWith("-crowd", StringComparison.OrdinalIgnoreCase))
                            throw new ArgumentException($"Unknown argument: {key}.");
                        break;
                }
            }

            return args;
        }

        private float OrbitForElapsed(double elapsed) =>
            Mathf.Clamp01((float)((elapsed / _duration - 1d / 3d) * 1.5d));

        private System.Collections.IEnumerator CaptureShots()
        {
            for (int i = 0; i < ShotTimes.Length; i++)
            {
                double elapsed = ShotTimes[i];
                if (elapsed >= _duration)
                    break;

                if (_cameraPreset == "overview")
                    _stage.PoseCamera(OrbitForElapsed(elapsed));
                if (_crowd != null)
                    _crowd.Draw();
                else
                    _stage.PoseMonsters(_warmup + elapsed);
                yield return new WaitForEndOfFrame();

                try
                {
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    CaptureBmp(Path.Combine(_shots,
                        $"shot-{_quality.ToLowerInvariant()}-{_width}x{_height}-d{_density}-{i + 1}.bmp"));
                    Debug.Log($"PerfProbe BMP {i + 1}: {timer.Elapsed.TotalMilliseconds:F2} ms outside measurement.");
                }
                catch (Exception error)
                {
                    Fail(error);
                    yield break;
                }

                if (_crowd != null)
                    break;
                yield return null;
            }
            Application.Quit(0);
        }

        // ScreenCapture/ImageConversion modules are not enabled in this project, so read the back buffer
        // at end of frame and write an uncompressed 24-bit BMP with core APIs only.
        private static void CaptureBmp(string path)
        {
            int w = Screen.width, h = Screen.height;
            var texture = new Texture2D(w, h, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            Color32[] pixels = texture.GetPixels32();
            Destroy(texture);
            int stride = (w * 3 + 3) & ~3;
            int size = 54 + stride * h;
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write((byte)'B'); writer.Write((byte)'M'); writer.Write(size); writer.Write(0); writer.Write(54);
                writer.Write(40); writer.Write(w); writer.Write(h); writer.Write((short)1); writer.Write((short)24);
                writer.Write(0); writer.Write(stride * h); writer.Write(2835); writer.Write(2835); writer.Write(0); writer.Write(0);
                var row = new byte[stride];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = pixels[y * w + x];
                        row[x * 3] = c.b; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.r;
                    }
                    writer.Write(row);
                }
            }
        }

        private static string Value(Dictionary<string, string> args, string name, string fallback)
        {
            return args.TryGetValue(name, out string value) ? value : fallback;
        }

        private static double ReadSeconds(Dictionary<string, string> args, string name, double fallback, bool allowZero)
        {
            if (!args.TryGetValue(name, out string text))
                return fallback;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)
                || double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || (!allowZero && seconds == 0))
                throw new ArgumentException($"Invalid duration for {name}: {text}.");
            return seconds;
        }

        private static int ReadCount(Dictionary<string, string> args, string name, int fallback, int max)
        {
            if (!args.TryGetValue(name, out string text))
                return fallback;
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count > max)
                throw new ArgumentException($"{name} must be an integer from 0 to {max}.");
            return count;
        }

        private sealed class Counter : IDisposable
        {
            private ProfilerRecorder _recorder;
            private string _openFailure;
            private long _count;
            private double _total;
            private long _max;

            public string Name { get; }
            public double? Average => _max == 0 ? (double?)null : _total / _count;
            public long? Max => _max == 0 ? (long?)null : _max;
            public string MissingReason => _openFailure ?? (_count == 0
                ? "No samples during measurement."
                : _max == 0 ? "Counter returned only zero values." : null);

            public Counter(string name) => Name = name;

            public void Open(List<ProfilerRecorderHandle> handles)
            {
                foreach (var handle in handles)
                {
                    if (ProfilerRecorderHandle.GetDescription(handle).Name != Name)
                        continue;
                    try
                    {
                        _recorder = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
                        if (_recorder.Valid)
                            _recorder.Start();
                        if (_recorder.Valid && _recorder.IsRunning)
                            return;
                        _openFailure = "Counter recorder could not be started.";
                    }
                    catch (Exception error)
                    {
                        _openFailure = error.Message;
                    }
                    return;
                }
                _openFailure = "Counter unavailable on this player or graphics backend.";
            }

            public void Sample()
            {
                if (_openFailure != null || !_recorder.Valid || _recorder.Count == 0)
                    return;

                long value = _recorder.LastValue;
                if (value < 0)
                    return;
                _total += value;
                _max = Math.Max(_max, value);
                _count++;
            }

            public void Dispose()
            {
                if (_recorder.Valid)
                    _recorder.Dispose();
            }
        }
    }
}
