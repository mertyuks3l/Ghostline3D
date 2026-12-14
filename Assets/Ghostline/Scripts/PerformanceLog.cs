#if UNITY_EDITOR || GHOSTLINE_BOT
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Ghostline
{
    /// Reads the Profiler's own counters while the playtest bot plays, and writes one line per floor to the log.
    /// Run a bot build with "-performance" to switch it on. Vsync is off, so this is the speed without a limit.
    public class PerformanceLog : MonoBehaviour
    {
        readonly List<float> frames = new();
        ProfilerRecorder garbage, draws, triangles, main;
        double garbageSum, drawSum, triangleSum, mainSum;
        int floor = -1;
        float settle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FromCommandLine()
        {
            if (!System.Environment.GetCommandLineArgs().Contains("-performance") || FindAnyObjectByType<PerformanceLog>()) return;
            DontDestroyOnLoad(new GameObject("Performance log").AddComponent<PerformanceLog>().gameObject);
        }

        void OnEnable()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        void OnDisable() { Report(); main.Dispose(); garbage.Dispose(); draws.Dispose(); triangles.Dispose(); }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || !gm.Live) { settle = 1; return; }
            if (gm.floor != floor) { Report(); floor = gm.floor; settle = 1; }
            if ((settle -= Time.unscaledDeltaTime) > 0) return;         // the first second after loading is not play
            frames.Add(Time.unscaledDeltaTime * 1000);
            mainSum += main.LastValue * 1e-6; garbageSum += garbage.LastValue; drawSum += draws.LastValue; triangleSum += triangles.LastValue;
        }

        void Report()
        {
            int n = frames.Count;
            if (n > 100)
            {
                frames.Sort();
                Debug.Log($"[PERF] floor {floor + 1}: {n} frames, average {1000 / frames.Average():0} fps, middle {frames[n / 2]:0.0} ms, slowest 1% {frames[n * 99 / 100]:0.0} ms, worst {frames[n - 1]:0.0} ms, " +
                          $"over 16.7 ms {100f * frames.Count(f => f > 16.7f) / n:0.00}%, main thread {mainSum / n:0.0} ms, {drawSum / n:0} draw calls, {triangleSum / n / 1000:0}k triangles, {garbageSum / n:0} B garbage per frame");
            }
            frames.Clear(); garbageSum = drawSum = triangleSum = mainSum = 0;
        }
    }
}
#endif
