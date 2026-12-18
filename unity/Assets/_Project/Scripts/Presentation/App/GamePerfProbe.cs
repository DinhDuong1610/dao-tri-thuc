#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace DaoTriThuc.Presentation.App
{
    public sealed class GamePerfProbe : MonoBehaviour
    {
        readonly List<double> frames = new(4096);
        double previous;
        double end;
        string output;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-perfOut");
            output = index >= 0 && index + 1 < args.Length ? args[index + 1] : "perf.json";
            previous = Time.realtimeSinceStartupAsDouble + 3;
            end = previous + 30;
        }

        void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now <= previous) return;
            frames.Add((now - previous) * 1000);
            previous = now;
            if (now < end) return;
            enabled = false;
            frames.Sort();
            File.WriteAllText(output, JsonConvert.SerializeObject(new
            {
                frames = frames.Count, medianMs = frames[frames.Count / 2],
                p95Ms = frames[(int)Math.Ceiling(frames.Count * .95) - 1],
                width = Screen.width, height = Screen.height
            }));
            Debug.Log("Game performance sample saved.");
        }
    }
}
#endif
