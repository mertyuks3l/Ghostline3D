#if UNITY_EDITOR || GHOSTLINE_BOT
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Ghostline
{
    /// Editor-only. Plays the game through GameInput exactly as a person would: walks, aims,
    /// runs exploits, solves breaches. Add it in play mode and pick a run.
    public class PlaytestBot : MonoBehaviour
    {
        public static bool Unseen;       // verify mission flow without stealth
        public bool careful;             // defend with exploits, the way a player would
        public bool rush;                // sprint everywhere and never hide: this is supposed to fail
        int defended;
        string heardWren = "", heardBark = "";
        public string step = "";
        public bool finished, failed;

        Player P => GameManager.I.player;
        GameManager G => GameManager.I;
        BreachView Breaching => Hud.I.GetComponent<BreachPanel>().View;

        void Log(string s) { step = s; Debug.Log("[BOT " + G.missionTime.ToString("0.0") + "s] " + s); }

        /// Headless playtests: start the run named on the command line, quit the editor when it ends.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FromCommandLine()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-ghostlineBot");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<PlaytestBot>()) return;
            var b = Launch(a[i + 1], a[i + 1] == "Cast");
            b.StartCoroutine(b.QuitWhenDone());
        }

        IEnumerator QuitWhenDone()
        {
            float end = Time.realtimeSinceStartup + 900;
            while (!finished && Time.realtimeSinceStartup < end) yield return null;
            if (!finished) Log("RUN TIMED OUT");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }

        public static PlaytestBot Launch(string run, bool unseen)
        {
            Application.runInBackground = true;
            GameInput.Simulated = true;
            var b = new GameObject("PlaytestBot").AddComponent<PlaytestBot>();
            DontDestroyOnLoad(b.gameObject);
            Unseen = unseen; b.careful = !unseen;
            b.StartCoroutine(run);
            return b;
        }

        void Update()
        {
            if (heardWren != Wren.Last) Log("WREN " + (heardWren = Wren.Last));
            if (heardBark != Barks.Last) Log("BARK " + (heardBark = Barks.Last));
            if (!(careful || rush) || !G || !G.Playing || HackSystem.I.UploadIndex >= 0) return;
            foreach (var h in Hackable.All)
            {
                bool threat = h is Enemy e ? e.SeesPlayer && e.suspicion > 0.12f && e.state != Enemy.State.Disabled : h is SecurityCam c && c.suspicion > 0.3f && !c.Looped;
                if (!threat || HackSystem.I.ram < h.options[0].cost) continue;
                HackSystem.I.Begin(h, 0); defended++;
                Log($"defended against {h.title}, ram left {HackSystem.I.ram:0.0}");
                return;
            }
        }

        // ------------------------------------------------------------- primitives

        IEnumerator Walk(Vector3 to, float close = 0.6f, bool sprint = false, float limit = 60)
        {
            if (careful) { sprint = false; limit *= 4; }
            if (rush) sprint = true;
            var path = new NavMeshPath();
            NavMesh.SamplePosition(to, out var goal, 3, NavMesh.AllAreas);
            float t = 0, stuck = 0; Vector3 last = P.transform.position;
            while (t < limit)
            {
                if (G.phase == GameManager.Phase.Dead) { Log("DIED while walking"); failed = true; Stop(); yield break; }
                NavMesh.SamplePosition(P.transform.position, out var here, 2, NavMesh.AllAreas);
                Vector3 left = goal.position - P.transform.position; left.y = 0;
                if (left.magnitude < close) { Stop(); yield break; }
                NavMesh.CalculatePath(here.position, goal.position, NavMesh.AllAreas, path);
                Vector3 next = path.corners.Length > 1 ? path.corners[1] : goal.position;
                if (path.corners.Length > 2 && Vector3.Distance(next, P.transform.position) < 0.35f) next = path.corners[2];
                Vector3 d = next - P.transform.position; d.y = 0;
                G.cam.Aim(G.cam.transform.position + Vector3.Slerp(Quaternion.Euler(0, G.cam.Yaw, 0) * Vector3.forward, d.normalized, 0.12f) * 5 + Vector3.down * 0.9f);
                Vector3 go = d.normalized; bool run = sprint;
                if (careful) Sneak(ref go, ref run);
                Vector3 local = Quaternion.Euler(0, -G.cam.Yaw, 0) * go;
                GameInput.SimMove = new Vector2(local.x, local.z);
                GameInput.SimSprint = run;
                if (careful && go == Vector3.zero) { t += Time.deltaTime; stuck = 0; yield return null; continue; }
                stuck = (P.transform.position - last).magnitude < 0.2f * Time.deltaTime ? stuck + Time.deltaTime : 0;
                last = P.transform.position;
                if (careful && stuck > 1.5f && stuck < 1.6f) trail.Clear();      // backed into a wall while hiding: stop retreating
                if (stuck > 5) { Log("STUCK at " + P.transform.position + " going to " + to); failed = true; Stop(); yield break; }
                t += Time.deltaTime;
                yield return null;
            }
            Log("TIMEOUT walking to " + to); failed = true; Stop();
        }

        readonly System.Collections.Generic.List<Vector3> trail = new();

        /// What a patient player does with the cones on screen: do not step into one, back out of
        /// one, wait for patrols to turn, and run the way you came when it all goes wrong.
        void Sneak(ref Vector3 go, ref bool run)
        {
            Vector3 me = P.transform.position;
            if (trail.Count == 0 || (trail[^1] - me).sqrMagnitude > 1) trail.Add(me);
            bool hunted = Alarm.I.level == Alarm.Level.Combat;
            bool near = Enemy.Active.Any(e => e.state != Enemy.State.Disabled && Vector3.Distance(e.transform.position, me) < 5);
            if (near != P.Crouched && !hunted) GameInput.Press(GameInput.Key.Crouch);
            if (!hunted && !Watched(me) && !Watched(me + go * 0.9f) && !Watched(me + go * 1.9f)) return;
            if (!hunted && !Watched(me)) { go = Vector3.zero; return; }
            if (!hunted && HackSystem.I.ram >= 3) return;        // Update() is about to blind whoever is looking
            while (trail.Count > 1 && (trail[^1] - me).magnitude < 1.2f) trail.RemoveAt(trail.Count - 1);
            Vector3 back = trail[^1] - me; back.y = 0;
            go = back.magnitude < 0.3f ? Vector3.zero : back.normalized; run = hunted;
        }

        static bool Watched(Vector3 at)
        {
            Vector3 chest = at + Vector3.up * 1.1f;
            foreach (var h in Hackable.All)
            {
                Vector3 eye, fwd; float range, half;
                if (h is Enemy e) { if (e.state == Enemy.State.Disabled) continue; eye = e.eye.position; fwd = e.transform.forward; range = e.Stats.viewDistance + 0.5f; half = e.Stats.viewAngle / 2 + 6; }
                else if (h is SecurityCam c) { if (c.Looped) continue; eye = c.head.position; fwd = c.head.forward; range = c.viewDistance + 0.5f; half = c.viewAngle / 2 + 5; }
                else continue;
                Vector3 to = chest - eye; to.y = 0; fwd.y = 0;
                if (to.magnitude < range && Vector3.Angle(fwd, to) < half && !Physics.Linecast(eye, chest, Layers.Sight)) return true;
            }
            return false;
        }

        static void Stop() { GameInput.SimMove = Vector2.zero; GameInput.SimSprint = false; }

        IEnumerator Hack(Hackable h, int option, float wait = 6)
        {
            float t = 0;
            GameInput.SimSprint = false;                     // running stops an upload, so the bot walks while it hacks
            if (careful) { wait *= 5; if (h is Door) { Vector3 spot = P.transform.position; yield return Quiet(h.transform.position, 7.5f, 70); if (Vector3.Distance(spot, P.transform.position) > 0.8f) yield return Walk(spot, 0.6f); if (failed) yield break; } }
            while (t < wait)
            {
                if (G.phase == GameManager.Phase.Dead) { failed = true; yield break; }
                if (HackSystem.I.Hijack) HackSystem.I.Hijack.AimAt(h.Anchor); else G.cam.Aim(h.Anchor);
                yield return null;
                if (HackSystem.I.Target == h && h.options[option].blocked() == null && HackSystem.I.ram >= h.options[option].cost)
                {
                    float before = HackSystem.I.ram;
                    GameInput.Press(GameInput.Key.Hack1 + option);
                    yield return null; yield return null;
                    if (HackSystem.I.Uploading > 0 || HackSystem.I.ram < before - 0.5f)
                    {
                        while (HackSystem.I.UploadIndex >= 0) { if (!HackSystem.I.Hijack) G.cam.Aim(h.Anchor); yield return null; }
                        Log("hacked " + h.title + ": " + h.options[option].label);
                        yield break;
                    }
                }
                t += Time.deltaTime;
            }
            Log($"HACK FAILED {h.title}/{h.options[option].label}: target={(HackSystem.I.Target ? HackSystem.I.Target.title : "none")} blocked={h.options[option].blocked()} ram={HackSystem.I.ram:0.0}");
            failed = true;
        }

        /// Wait, hidden, until nobody is around a spot.
        IEnumerator Quiet(Vector3 at, float radius, float limit)
        {
            float t = 0;
            while (t < limit && G.phase != GameManager.Phase.Dead)
            {
                bool busy = Enemy.Active.Any(e => e.state != Enemy.State.Disabled && Vector3.Distance(e.transform.position, at) < radius);
                if (!busy && Alarm.I.level != Alarm.Level.Combat && HackSystem.I.ram > 6.5f) break;
                Vector3 go = Vector3.zero; bool run = false;
                Sneak(ref go, ref run);
                Vector3 local = Quaternion.Euler(0, -G.cam.Yaw, 0) * go;
                GameInput.SimMove = new Vector2(local.x, local.z); GameInput.SimSprint = run;
                t += Time.deltaTime; yield return null;
            }
            Stop();
        }

        IEnumerator Breach(Terminal.Effect e)
        {
            var at = Terminal.Find(e); if (at == null) { Log("NO TERMINAL " + e); failed = true; yield break; }
            var term = FindObjectsByType<Terminal>(FindObjectsSortMode.None).First(x => x.effect == e);
            yield return Walk(term.transform.position + term.transform.forward * 1.0f, 0.5f);
            if (failed) yield break;
            while (P.Hands.Focus as Object != term && !failed && G.phase != GameManager.Phase.Dead) { Log("waiting for prompt, focus=" + P.Hands.Prompt); yield return new WaitForSeconds(0.5f); if (G.missionTime > 900) failed = true; }
            if (careful) yield return Quiet(term.transform.position, 7, 30);
            GameInput.Press(GameInput.Key.Interact);
            yield return null; yield return null; yield return null;
            Log($"opened with E: trace {Breaching.Trace * 100:0.0}% (a wrongly counted press would add 14%)");
            float t = 0;
            while (G.phase == GameManager.Phase.Breach && t < 40)
            {
                if (Mathf.Abs(Breaching.Offset) < Breaching.HalfGap * 0.5f) { GameInput.Press(GameInput.Key.Interact); yield return null; }
                t += Time.deltaTime;
                yield return null;
            }
            if (!term.done && (careful || rush) && G.Playing) { Log("interrupted, trying again"); yield return new WaitForSeconds(0.5f); yield return Breach(e); yield break; }
            Log($"breach {e}: {(term.done ? "success" : "FAILED")} in {t:0.0}s");
            if (!term.done) failed = true;
        }

        IEnumerator Ride()
        {
            int from = G.floor;
            yield return Walk(FindAnyObjectByType<Elevator>().Point, 0.7f, true);
            if (failed) yield break;
            float t = 0;
            while (G.floor == from && t < 90)
            {
                if (G.Playing && P.Hands.PromptOk && P.Hands.Focus is Elevator) GameInput.Press(GameInput.Key.Interact);
                if (G.phase == GameManager.Phase.Dead) break;
                if (careful && G.Playing && G.floor == from && Vector3.Distance(P.transform.position, FindAnyObjectByType<Elevator>().Point) > 1.2f) yield return Walk(FindAnyObjectByType<Elevator>().Point, 0.7f);
                t += Time.deltaTime; yield return null;
            }
            while (!G.Playing && G.phase != GameManager.Phase.Dead) yield return null;
            if (G.floor == from) { failed = true; yield break; }
            Log("arrived on floor " + (G.floor + 1) + " after waiting " + t.ToString("0") + "s; seen so far " + G.timesSeen);
            yield return new WaitForSeconds(0.5f);
        }

        Door DoorAt(int c, int z, bool north)
        {
            Vector3 p = G.Map.transform.position + (north ? new Vector3(c * 2 + 1, 0, z * 2 + 2) : new Vector3(c * 2 + 2, 0, z * 2 + 1));
            return FindObjectsByType<Door>(FindObjectsSortMode.None).OrderBy(d => (d.transform.position - p).sqrMagnitude).First();
        }

        static int job;                  // which mission to play
        void StartGame() { if (G.phase == GameManager.Phase.Title) { var args = System.Environment.GetCommandLineArgs(); int d = System.Array.IndexOf(args, "-difficulty"); if (d > 0) GameManager.hardness = int.Parse(args[d + 1]); G.Choose(job); G.Begin(true); Log($"difficulty {G.Difficulty.label}: health {P.Health.Max}, search {Alarm.I.SearchTime}s"); } }

        // ------------------------------------------------------------------- runs

        IEnumerator FloorOne()
        {
            yield return null; StartGame(); yield return null;
            var dock = DoorAt(3, 3, true);
            yield return Walk(dock.transform.position + Vector3.back * 3, 0.6f);
            yield return Hack(dock, 0);
            yield return Walk(DoorAt(3, 9, true).transform.position + Vector3.forward * 1.5f);
            var sec = DoorAt(9, 11, true);
            yield return Walk(sec.transform.position + Vector3.back * 1.8f);
            yield return Hack(sec, 0, 12);
            yield return Breach(Terminal.Effect.Clearance1);
            if (!failed) yield return Ride();
        }

        IEnumerator FloorTwo()
        {
            var mon = DoorAt(12, 5, true);
            yield return Walk(mon.transform.position + Vector3.forward * 2.2f, 0.6f, true);
            yield return Hack(mon, 0, 30);
            yield return Breach(Terminal.Effect.Lasers);
            if (failed) yield break;
            yield return new WaitForSeconds(0.3f);
            yield return Breach(Terminal.Effect.Clearance2);
            if (!failed) yield return Ride();
        }

        IEnumerator Backstage()
        {
            yield return null; StartGame(); yield return null;
            yield return Walk(DoorAt(21, 3, true).transform.position + Vector3.forward * 1.5f);
            var sec = DoorAt(9, 11, true);
            yield return Walk(sec.transform.position + Vector3.back * 1.8f);
            yield return Hack(sec, 0, 12);
            yield return Breach(Terminal.Effect.Clearance1);
            if (!failed) yield return Ride();
        }

        IEnumerator Arena(string how)
        {
            if (how != "spike")
            {
                var booth = DoorAt(8, 3, true);
                yield return Walk(booth.transform.position + Vector3.forward * 1.5f, 0.6f);
                yield return Hack(booth, 0, 30);
                yield return Breach(Terminal.Effect.Booth);
                if (failed) yield break;
            }
            else { G.clearance = 2; yield return null; }
            yield return Finish(how);
        }

        IEnumerator FloorThree(string how)
        {
            if (how != "spike")
            {
                var post = DoorAt(16, 3, true);
                yield return Walk(post.transform.position + Vector3.forward * 1.8f, 0.6f);
                yield return Hack(post, 0, 30);
                yield return Breach(Terminal.Effect.Interlocks);
                if (failed) yield break;
            }
            yield return Finish(how);
        }

        /// Where to hide while waiting for the target, in metres from the corner of the floor.
        static Vector3 Hide(string how) => how switch
        {
            "chair" => new(48, 0, 25.5f), "monument" => new(28, 0, 13.2f), "lights" => new(30, 0, 11.45f), _ => new(33.8f, 0, 25.2f)
        };

        IEnumerator Finish(string how)
        {
            if (how != "spike")
            {
                var dev = FindObjectsByType<KillDevice>(FindObjectsSortMode.None).First(k => k.Falls == how is "monument" or "lights");
                yield return Walk(G.Map.transform.position + Hide(how), 0.7f);
                if (failed) yield break;
                Log("waiting for the target at the " + how);
                float t = 0;
                while (!(dev.InPlace && HackSystem.I.ram >= 3) && t < 260 && G.phase != GameManager.Phase.Dead) { if ((int)(t / 15) != (int)((t + Time.deltaTime) / 15)) Log($"target {G.Target.Doing} at {G.Target.transform.position - G.Map.transform.position}"); t += Time.deltaTime; G.cam.Aim(dev.Anchor); yield return null; }
                Log($"in place={dev.InPlace} after {t:0}s, doing: {G.Target.Doing}");
                yield return Hack(dev, 0, 12);
                yield return new WaitForSeconds(1.2f);
            }
            else
            {
                float t = 0;
                while (!G.targetDown && t < 120 && !failed)
                {
                    yield return Walk(G.Target.transform.position, 1.2f, true, 4); if (G.phase == GameManager.Phase.Dead) yield break; failed = false;
                    if (P.Hands.Focus as Object == G.Target) GameInput.Press(GameInput.Key.Interact);
                    t += 1; yield return null;
                }
            }
            Log("target down=" + G.targetDown + " by " + G.method);
            if (!G.targetDown) { failed = true; yield break; }
            yield return Walk(Extraction.Find().Value, 3.9f, true);
            for (int i = 0; i < 200 && G.phase != GameManager.Phase.Won; i++) { if (P.Hands.PromptOk) GameInput.Press(GameInput.Key.Interact); yield return null; }
            Log($"END phase={G.phase} time={G.missionTime:0}s seen={G.timesSeen} rank={G.Rank(out _)} defended={defended}");
        }

        /// With guards live: play each floor until it is beaten, using the game's own checkpoint retry.
        IEnumerator Careful(string how)
        {
            yield return null; StartGame(); yield return null;
            int deaths = 0, floor = 0;
            while (deaths < 10 && G.phase != GameManager.Phase.Won)
            {
                failed = false; floor = G.floor; trail.Clear();
                yield return floor switch { 0 => FloorOne(), 1 => FloorTwo(), 2 => FloorThree(how), 3 => Backstage(), _ => Arena(how) };
                if (G.phase == GameManager.Phase.Won) break;
                if (G.Playing && G.floor > floor) continue;
                Log($"lost floor {floor + 1}: phase={G.phase} seen={G.timesSeen} room={(P.Room ? P.Room.label : "?")}");
                if (G.phase != GameManager.Phase.Dead) { P.Health.Hurt(999, P.transform.position); yield return null; }
                deaths++;
                yield return new WaitForSeconds(1);
                G.Retry(); yield return null; yield return null;
                while (!G || !G.Playing) yield return null;
                yield return new WaitForSeconds(1);
                Log($"retry put me on floor {G.floor + 1} with clearance {G.clearance}, health {P.Health.Now}/{P.Health.Max}");
            }
            finished = true;
            Log($"deaths={deaths} " + (G.phase == GameManager.Phase.Won ? "RUN PASSED" : "RUN FAILED"));
        }

        /// Crouch straight through a vent: start cell, end cell.
        IEnumerator Vent(float c, float z, float c2, float z2)
        {
            Vector3 o = G.Map.transform.position, to = o + new Vector3(c2 * 2, 0, z2 * 2);
            P.Teleport(o + new Vector3(c * 2, 0.05f, z * 2), 0);
            yield return null;
            bool standing = !P.Crouched;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1 && !P.Crouched) { GameInput.Press(GameInput.Key.Crouch); yield return new WaitForSeconds(0.5f); }
                for (float t = 0; t < 3.5f; t += Time.deltaTime)
                {
                    Vector3 d = to - P.transform.position; d.y = 0;
                    if (d.magnitude < 0.4f) break;
                    Vector3 l = Quaternion.Euler(0, -G.cam.Yaw, 0) * d.normalized;
                    GameInput.SimMove = new Vector2(l.x, l.z);
                    yield return null;
                }
                Stop();
                Vector3 left = to - P.transform.position; left.y = 0;
                Log($"vent {c},{z} {(pass == 0 ? "standing" : "crouched")}: {(left.magnitude < 0.5f ? "through" : "blocked")}");
            }
            GameInput.Press(GameInput.Key.Crouch); yield return null; yield return null;
        }

        IEnumerator Vents()
        {
            yield return null; StartGame(); yield return null;
            yield return Vent(5.4f, 13.5f, 6.6f, 13.5f);
            G.Travel(1); yield return new WaitForSeconds(2.5f);
            yield return Vent(8.4f, 2.5f, 9.6f, 2.5f);
            G.Travel(2); yield return new WaitForSeconds(2.5f);
            yield return Vent(24.5f, 5.4f, 24.5f, 6.4f);
            yield return Vent(12.4f, 1.5f, 13.6f, 1.5f);
            yield return Vent(1.5f, 11.4f, 1.5f, 12.6f);
            G.Choose(1); G.Travel(3); yield return new WaitForSeconds(2.5f);
            yield return Vent(5.4f, 13.5f, 6.6f, 13.5f);
            G.Travel(4); yield return new WaitForSeconds(2.5f);
            yield return Vent(5.4f, 1.5f, 6.6f, 1.5f);
            yield return Vent(25.5f, 8.4f, 25.5f, 9.6f);
            finished = true;
            Log("RUN vents done");
        }

        /// The debug menu through real keyboard events, not through GameInput's simulated keys.
        /// A held can has to stay in Ghost's hand while walking and running, and fly normally once thrown.
        IEnumerator HeldCan()
        {
            yield return null; StartGame(); yield return new WaitForSeconds(1);
            void Check(string what, bool ok) { if (!ok) failed = true; Log((ok ? "pass " : "FAIL ") + what); }
            var can = FindObjectsByType<Throwable>(FindObjectsSortMode.None).OrderBy(x => (x.transform.position - P.transform.position).sqrMagnitude).First();
            P.Teleport(can.transform.position + Vector3.back * 0.8f, 0); yield return new WaitForSeconds(0.3f);
            P.Hands.Take(can); Check("can picked up", P.Hands.Held == can);
            float worst = 0; int frames = 0; Vector3 from = P.transform.position;
            var grip = P.rig.hand;
            for (float w = 0; w < 3f; w += Time.deltaTime)
            {
                GameInput.SimMove = new Vector2(Mathf.Sin(w * 2) * 0.6f, 1); GameInput.SimSprint = w > 1.5f;
                yield return new WaitForEndOfFrame();
                worst = Mathf.Max(worst, Vector3.Distance(can.transform.position, grip.TransformPoint(new Vector3(0, -0.3f, 0.03f)))); frames++;
                if (frames == 60) { System.IO.Directory.CreateDirectory("Captures"); ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Captures/heldcan.png")); }
            }
            GameInput.SimMove = Vector2.zero; GameInput.SimSprint = false;
            Log($"walked {Vector3.Distance(from, P.transform.position):F1} m, worst gap between can and hand {worst * 100:F1} cm over {frames} frames");
            Check("can stays in the hand while walking and running", worst < 0.03f && Vector3.Distance(from, P.transform.position) > 3);
            yield return new WaitForSeconds(0.3f);
            GameInput.Press(GameInput.Key.Throw); yield return new WaitForSeconds(0.1f);
            var body = can.GetComponent<Rigidbody>();
            Check("thrown can flies with smoothing back on", !P.Hands.Held && body.linearVelocity.magnitude > 3 && body.interpolation == RigidbodyInterpolation.Interpolate && can.transform.parent != P.rig.hand);
            finished = true; Log(failed ? "RUN FAILED" : "RUN PASSED");
        }

        /// The two rules that keep hacking a stealth tool: running stops an upload, and a guard who watches you hack blames you.
        IEnumerator HackRules()
        {
            yield return null; StartGame(); yield return new WaitForSeconds(1);
            GameEvents.HackDenied += why => { if (why != null) Log("hack note: " + why); };
            void Check(string what, bool ok) { if (!ok) failed = true; Log((ok ? "pass " : "FAIL ") + what); }
            var hs = HackSystem.I; hs.ram = hs.maxRam;
            P.unseen = true;                                 // nobody interferes until the last test

            // a spot 7 m from something hackable, with a clear view of it
            Hackable h = null;
            foreach (var c in Hackable.All.Where(x => x is not Enemy && x.Targetable && x.options.Count > 0 && x.options[0].blocked() == null && x.options[0].cost <= 3)
                                          .OrderBy(x => (x.Anchor - P.transform.position).sqrMagnitude))
            {
                for (int a = 0; a < 8 && !h; a++)
                {
                    Vector3 dir = Quaternion.Euler(0, a * 45, 0) * Vector3.forward, p = c.Anchor + dir * 7;
                    if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - P.transform.position.y) > 1.5f) continue;
                    P.Teleport(hit.position, Quaternion.LookRotation(-dir).eulerAngles.y); yield return new WaitForSeconds(0.3f);
                    for (int f = 0; f < 10; f++) { G.cam.Aim(c.Anchor); yield return null; }
                    if (hs.Target == c) h = c;
                }
                if (h) break;
            }
            Check("found something to hack", h);
            if (!h) { finished = true; Log("RUN FAILED"); yield break; }
            Log("target: " + h.title + " / " + h.options[0].label);
            Vector3 spot = P.transform.position; float yaw = P.transform.eulerAngles.y;

            // 1. pressing a hack key while running does nothing and costs nothing
            float before = hs.ram;
            GameInput.SimMove = new Vector2(0, 1); GameInput.SimSprint = true;
            for (float w = 0; w < 0.7f; w += Time.deltaTime) { G.cam.Aim(h.Anchor); yield return null; }
            Log($"running={P.Running} speed={P.Speed:0.0}");
            GameInput.Press(GameInput.Key.Hack1); G.cam.Aim(h.Anchor); yield return null; yield return null;
            Check("no hack starts while running", hs.Target == h && P.Running && hs.UploadIndex < 0 && Mathf.Abs(hs.ram - before) < 0.5f);
            Stop();

            // 2. standing still it starts; running off cancels it and gives the chips back
            P.Teleport(spot, yaw); yield return new WaitForSeconds(0.6f);
            for (int f = 0; f < 10; f++) { G.cam.Aim(h.Anchor); yield return null; }
            hs.ram = hs.maxRam; before = hs.ram; float upload = hs.upload; hs.upload = 3;     // slow, so there is time to start running
            GameInput.Press(GameInput.Key.Hack1); G.cam.Aim(h.Anchor); yield return null; yield return null;
            Check("a hack starts while standing", hs.UploadIndex >= 0);
            GameInput.SimMove = new Vector2(0, 1); GameInput.SimSprint = true;
            for (float w = 0; w < 0.5f && hs.UploadIndex >= 0; w += Time.deltaTime) { G.cam.Aim(h.Anchor); yield return null; }
            Stop(); hs.upload = upload;
            Check("running off cancels the upload and refunds it", hs.UploadIndex < 0 && hs.ram > before - 0.5f);

            // 3. walking, it finishes
            P.Teleport(spot, yaw); yield return new WaitForSeconds(0.6f);
            for (int f = 0; f < 10; f++) { G.cam.Aim(h.Anchor); yield return null; }
            GameInput.Press(GameInput.Key.Hack1); G.cam.Aim(h.Anchor); yield return null; yield return null;
            bool started = hs.UploadIndex >= 0;
            GameInput.SimMove = new Vector2(0, 0.5f);
            for (float w = 0; w < 1.5f && hs.UploadIndex >= 0; w += Time.deltaTime) { G.cam.Aim(h.Anchor); yield return null; }
            Stop();
            Check("a hack finishes while walking", started && hs.UploadIndex < 0 && !P.Running);

            // 4. a guard who is watching when a hack lands starts towards you
            P.unseen = false;
            Enemy watcher = null;
            foreach (var e in Enemy.Active.Where(x => x.kind == Enemy.Kind.Guard && x.state == Enemy.State.Patrol))
            {
                Vector3 p = e.transform.position + e.transform.forward * 4;
                if (!NavMesh.SamplePosition(p, out var hit, 1, NavMesh.AllAreas) || Physics.Linecast(e.transform.position + Vector3.up * 1.5f, hit.position + Vector3.up * 1.5f, Layers.Sight)) continue;
                P.Teleport(hit.position, e.transform.eulerAngles.y + 180);
                for (float w = 0; w < 0.6f && !e.SeesPlayer; w += Time.deltaTime) yield return null;
                if (e.SeesPlayer) { watcher = e; break; }
            }
            Check("found a guard to watch", watcher);
            if (watcher)
            {
                float s = watcher.suspicion; hs.Blame(); yield return null;
                Log($"suspicion {s:0.00} -> {watcher.suspicion:0.00}, {watcher.state}");
                Check("a guard who sees the hack blames you", watcher.suspicion >= 0.5f && watcher.state is Enemy.State.Investigate or Enemy.State.Combat);
            }
            finished = true; Log(failed ? "RUN FAILED" : "RUN PASSED");
        }

        IEnumerator DebugKeys()
        {
            yield return null; StartGame(); yield return new WaitForSeconds(1);
            GameInput.Simulated = false;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            IEnumerator Hold(UnityEngine.InputSystem.Key k, float time)
            {
                InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(k)); yield return new WaitForSecondsRealtime(time);
                InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return new WaitForSecondsRealtime(0.2f);
            }
            void Check(string what, bool ok) { if (!ok) failed = true; Log((ok ? "pass " : "FAIL ") + what + $"  (open={DebugMenu.Open} phase={G.phase} time={Time.timeScale} cursor={Cursor.lockState})"); }
            Vector3 at = P.transform.position;
            yield return Hold(UnityEngine.InputSystem.Key.W, 0.6f); Check("W walks", Vector3.Distance(at, P.transform.position) > 0.5f);
            yield return Hold(UnityEngine.InputSystem.Key.F1, 0.1f); Check("F1 opens and freezes", DebugMenu.Open && Time.timeScale == 0);
            at = P.transform.position;
            yield return Hold(UnityEngine.InputSystem.Key.W, 0.6f); Check("W does nothing while open", at == P.transform.position);
            yield return Hold(UnityEngine.InputSystem.Key.C, 0.1f); Check("C does nothing while open", !P.Crouched);
            yield return Hold(UnityEngine.InputSystem.Key.F1, 0.1f); Check("F1 closes", !DebugMenu.Open && Time.timeScale == 1 && G.Playing);
            yield return Hold(UnityEngine.InputSystem.Key.F1, 0.1f); yield return Hold(UnityEngine.InputSystem.Key.Escape, 0.1f); Check("Esc closes it without pausing", !DebugMenu.Open && G.Playing);
            yield return Hold(UnityEngine.InputSystem.Key.Escape, 0.1f); Check("Esc pauses", G.phase == GameManager.Phase.Paused);
            yield return Hold(UnityEngine.InputSystem.Key.F1, 0.1f); Check("F1 opens over the pause page", DebugMenu.Open && G.phase == GameManager.Phase.Paused);
            yield return Hold(UnityEngine.InputSystem.Key.F1, 0.1f); yield return Hold(UnityEngine.InputSystem.Key.Escape, 0.1f); Check("Esc resumes", G.Playing && Time.timeScale == 1);
            float ground = P.transform.position.y;
            yield return Hold(UnityEngine.InputSystem.Key.Space, 0.1f); Check("Space jumps", P.Airborne && P.transform.position.y > ground + 0.2f);
            yield return new WaitForSeconds(1);
            var can = FindObjectsByType<Throwable>(FindObjectsSortMode.None).OrderBy(x => (x.transform.position - P.transform.position).sqrMagnitude).First();
            P.Teleport(can.transform.position + Vector3.back * 0.8f, 0); yield return new WaitForSeconds(0.3f);
            yield return Hold(UnityEngine.InputSystem.Key.E, 0.1f); Check("E picks the can up", P.Hands.Held == can);
            InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return new WaitForSeconds(0.1f);
            InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState()); Check("Left click throws it", !P.Hands.Held && can.GetComponent<Rigidbody>().linearVelocity.magnitude > 3);
            finished = true; Log(failed ? "RUN FAILED" : "RUN PASSED");
        }

        /// Portraits of everyone, posed by the game itself, for checking models and animation.
        IEnumerator Cast()
        {
            System.IO.Directory.CreateDirectory("Captures/cast");
            var cam = new GameObject("Portrait camera").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 38; cam.nearClipPlane = 0.05f;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            DontDestroyOnLoad(cam.gameObject);
            var rt = new RenderTexture(1000, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            void Shot(string file, Transform who, float yaw, float dist, float y)
            {
                Vector3 at = who.position + Vector3.up * y;
                cam.transform.position = at + Quaternion.Euler(0, who.eulerAngles.y + yaw, 0) * Vector3.forward * dist + Vector3.up * 0.25f;
                cam.transform.LookAt(at); cam.targetTexture = rt; cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = old; System.IO.File.WriteAllBytes("Captures/cast/" + file + ".png", tex.EncodeToPNG());
            }
            StartGame(); yield return new WaitForSeconds(2);
            Shot("player_front", P.transform, 25, 3.1f, 0.95f); Shot("player_back", P.transform, 200, 3.1f, 0.95f);
            for (int f = 0; f < 3; f++)
            {
                if (f > 0) { G.Travel(f); yield return new WaitForSeconds(2.5f); }
                yield return new WaitForSeconds(5);
                int n = 0;
                foreach (var e in Enemy.Active.ToArray()) Shot($"f{f + 1}_{n++}_{e.name.Split('(')[0]}", e.transform, 28, e.kind == Enemy.Kind.Guard ? 3.1f : 4.2f, e.kind == Enemy.Kind.Drone ? 2.1f : 0.95f);
                if (f == 2) Shot("ceo", G.Target.transform, 28, 3.1f, 0.95f);
                foreach (var e in Enemy.Active.ToArray()) e.Disable(8);
                yield return new WaitForSeconds(1.5f);
                if (f == 1) foreach (var e in Enemy.Active.ToArray()) if (e.kind == Enemy.Kind.Sentry) Shot("down_" + n++, e.transform, 28, 4.2f, 0.95f);
            }
            float t = 0;
            while (!G.Target.Seated && t < 120) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1); Shot("ceo_seated", G.Target.transform, 40, 3.4f, 0.9f);
            finished = true; Log("RUN cast done");
        }

        /// Sets off every moment Wren comments on, in both missions, and checks that she does.
        IEnumerator Voices()
        {
            Unseen = true;
            yield return null; StartGame(); yield return null;
            var h = HackSystem.I;
            IEnumerator Quiet() { Wren.DropStory(); float t = 0; while (Wren.I.Speaking && t < 14) { t += Time.unscaledDeltaTime; yield return null; } }
            IEnumerator Expect(string start, System.Action go, float wait = 1.5f)
            {
                yield return Quiet(); string before = Wren.Last; go();
                float t = 0; while (!(Wren.Last != before && Wren.Last.StartsWith(start)) && t < wait) { t += Time.deltaTime; yield return null; }
                bool ok = Wren.Last != before && Wren.Last.StartsWith(start); if (!ok) failed = true;
                Log((ok ? "pass " : "FAIL ") + start + " -> " + Wren.Last);
            }
            T One<T>() where T : Object => FindObjectsByType<T>(FindObjectsSortMode.None).First();
            void Run(Hackable x, int i) => x.options[i].run();
            Enemy Guard() => Enemy.Active.First(e => e.kind == Enemy.Kind.Guard && e.state != Enemy.State.Disabled && !e.escort);
            void To(Vector3 p) => P.Teleport(p, 0);
            IEnumerator Both()
            {
                yield return Expect("vision_1", () => { if (h.Vision) Log("vision was still on"); GameInput.Press(GameInput.Key.Vision); });
                yield return new WaitForSeconds(0.3f); GameInput.Press(GameInput.Key.Vision);
                yield return Expect("camera_1", () => h.EnterCamera(One<SecurityCam>())); h.ExitCamera();
                yield return Expect("camera_2", () => h.EnterCamera(One<SecurityCam>())); h.ExitCamera();
                yield return Expect("can_1", () => P.Hands.Take(One<Throwable>()));
                yield return Expect("throw_", () => { var g = Guard(); var can = FindObjectsByType<Throwable>(FindObjectsSortMode.None).First(c => c != P.Hands.Held); Log($"can at {g.title} {g.state}"); can.Launch(g.transform.position + g.transform.forward + Vector3.up * 1.5f, Vector3.down * 6, G.Map.transform); }, 4);
                GameInput.Press(GameInput.Key.Throw); yield return new WaitForSeconds(3);
                yield return Expect("dark_", () => Run(One<FuseBox>(), 0));
                yield return Expect("stun_1", () => Guard().Disable(1));
            }
            IEnumerator Accident(string cue, string spot, float miss)
            {
                var dev = FindObjectsByType<KillDevice>(FindObjectsSortMode.None).First(k => k.cue == cue);
                To(dev.transform.position + new Vector3(0, 0.1f, dev.Falls ? -5.5f : -3)); Alarm.I.Stand_Down(); G.interlocksOff = true;
                yield return Expect(cue, () => { }, 130);
                if (miss > 0) { while (dev.InPlace) yield return null; yield return Expect("miss_1", () => Run(dev, 0), 3); }
            }
            yield return Both();
            G.Travel(1); yield return new WaitForSeconds(3);
            yield return Expect("laser_1", () => One<LaserGate>().Trip(P));
            P.Health.Heal(); yield return Quiet(); Alarm.I.Sighted(P.transform.position);
            To(One<Terminal>().transform.position + One<Terminal>().transform.forward); Alarm.I.Sighted(P.transform.position);
            yield return new WaitUntil(() => Wren.Last == "lock_1" || Alarm.I.level == Alarm.Level.Calm); Log((Wren.Last == "lock_1" ? "pass" : "FAIL") + " lock_1");
            Alarm.I.Stand_Down(); G.Travel(2); yield return new WaitForSeconds(3);
            yield return Accident("chair", "", 0);
            yield return Accident("monument", "", 1);
            P.Health.Heal(); Alarm.I.Sighted(P.transform.position); yield return new WaitForSeconds(0.3f); yield return Expect("panic_1", () => Alarm.I.Sighted(P.transform.position), 6);

            G.Choose(1); Wren.NewJob(); G.interlocksOff = false; Alarm.I.Stand_Down(); G.Travel(3); yield return new WaitForSeconds(3);
            yield return Both();
            yield return Expect("encore_quiet", () => { }, 70); yield return Expect("encore_loud", () => { }, 70);
            G.Travel(4); yield return new WaitForSeconds(3);
            for (int i = 1; i <= 4; i++) { Alarm.I.Stand_Down(); int n = i; yield return Expect("encore_pull_" + n, () => { }, 90); Log($"trouble {Wren.I.Trouble:0.00}"); }
            yield return Accident("encore_holo", "", 0);
            yield return Accident("encore_lights", "", 1);
            P.Health.Heal(); Alarm.I.Sighted(P.transform.position); yield return new WaitForSeconds(0.3f); yield return Expect("encore_panic_1", () => Alarm.I.Sighted(P.transform.position), 6);
            finished = true; Log(failed ? "RUN FAILED" : "RUN PASSED");
        }

        /// What is said when the target is found dead, in each mission.
        IEnumerator BodyFound()
        {
            Unseen = true;
            yield return null; StartGame(); yield return null; P.unseen = true;
            foreach (int m in new[] { 0, 1 })
            {
                G.Choose(m); Wren.NewJob(); G.targetDown = false; Alarm.I.Stand_Down(); G.Travel(m == 0 ? 2 : 4); yield return new WaitForSeconds(3);
                Vector3 at = G.Target.transform.position; P.Teleport(at + Vector3.up * 0.1f, 0);
                G.Target.Die("Test"); yield return new WaitForSeconds(20);
                Log($"trouble after {Wren.I.Trouble:0.00}");
            }
            G.Win(); yield return new WaitForSecondsRealtime(1.5f);
            finished = true; Log("RUN PASSED");
        }

        /// Pictures of the menus and of the second mission, for checking how it all looks.
        IEnumerator EncoreTour()
        {
            string dir = System.IO.Path.GetFullPath("Captures/tour/"); System.IO.Directory.CreateDirectory(dir);
            int n = 0;
            IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(dir + (n++).ToString("00") + "_" + name + ".png"); yield return null; yield return null; }
            var root = Hud.I.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            void Click(System.Func<UnityEngine.UIElements.Button, bool> which)
            {
                UnityEngine.UIElements.Button hit = null;
                UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(root).ForEach(b => { if (hit == null && b.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None && which(b)) hit = b; });
                if (hit == null) { Log("NO BUTTON"); failed = true; return; }
                using var e = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled(); e.target = hit; hit.SendEvent(e);
            }
            yield return new WaitForSeconds(2.5f); yield return Shot("title");
            Click(b => b.text == "Infiltrate"); yield return new WaitForSeconds(1); yield return Shot("jobs");
            int picks = 0; Click(b => b.ClassListContains("pick") && picks++ == 1); yield return new WaitForSeconds(1); yield return Shot("briefing");
            Click(b => b.text == "Hard"); yield return new WaitForSeconds(0.5f); yield return Shot("briefing_hard");
            Click(b => b.text == "Normal"); Click(b => b.text == "Start the job");
            yield return new WaitForSeconds(3); yield return Shot("start");
            GameInput.Press(GameInput.Key.Missions); yield return new WaitForSecondsRealtime(1); yield return Shot("missions");
            GameInput.Press(GameInput.Key.Missions); yield return new WaitForSecondsRealtime(0.5f);

            P.unseen = true; root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var eye = new GameObject("Tour camera").AddComponent<Camera>(); eye.depth = 50; eye.nearClipPlane = 0.06f; eye.farClipPlane = 420; eye.fieldOfView = 65; eye.enabled = false;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(eye).renderPostProcessing = true;
            IEnumerator View(string name, float c, float z, float y, float yaw, float pitch)
            {
                eye.transform.SetPositionAndRotation(G.Map.transform.position + new Vector3(c * 2, y, z * 2), Quaternion.Euler(pitch, yaw, 0));
                eye.enabled = true; yield return new WaitForSeconds(0.6f); yield return Shot(name); eye.enabled = false;
            }
            yield return View("entrance", 25.5f, 0.6f, 2.6f, 290, 12); yield return View("loading", 0.4f, 4.3f, 3, 45, 14); yield return View("catering", 9.3f, 4.3f, 3, 45, 14);
            yield return View("corridor", 0.4f, 10.3f, 2.6f, 80, 10); yield return View("rehearsal", 25.6f, 4.3f, 3.2f, 300, 16); yield return View("security", 12.6f, 12.4f, 3, 300, 14); yield return View("dressing", 18.4f, 12.4f, 3, 45, 14); yield return View("lift", 17.6f, 12.4f, 3, 310, 10);
            yield return View("bus", 2.2f, 1.7f, 1.8f, 110, 4); yield return View("storage", 5.6f, 12.4f, 3, 310, 14); yield return View("mirrors", 21, 13, 1.7f, 10, 6);
            G.Travel(4); yield return new WaitForSeconds(3); yield return Shot("arena_start");
            yield return View("arena_high", 13, 1, 16, 0, 40); yield return View("crowd", 1, 4.4f, 3.4f, 60, 12); yield return View("stage_front", 13, 6.4f, 2, 0, -4); yield return View("stage_side", 20.4f, 9.4f, 3, 290, 10);
            yield return View("behind_stage", 5.6f, 11.6f, 2.4f, 90, 5); yield return View("left_wing", 0.4f, 9.3f, 3, 45, 14); yield return View("hologram", 15.6f, 12.3f, 3, 300, 14); yield return View("suite", 6.6f, 12.3f, 3, 310, 14);
            yield return View("roof", 25.6f, 12.4f, 3, 300, 10); yield return View("booth", 14.6f, 0.4f, 3, 310, 14); yield return View("bar", 25.5f, 0.5f, 3, 310, 14);
            yield return View("mirelle", 13, 8.2f, 1.9f, 0, 2); eye.fieldOfView = 25; yield return View("mirelle_close", 13, 8.2f, 1.9f, 0, -4);
            P.Teleport(G.Map.transform.position + new Vector3(26, 0.05f, 14.2f), 0); G.cam.Snap(0); yield return new WaitForSeconds(1.5f); yield return Shot("play_crowd");
            yield return View("in_crowd", 12.5f, 7.15f, 1.9f, 8, -6); yield return View("from_stage", 13, 10.6f, 2.4f, 180, 0); yield return View("stands", 13, 9.6f, 6, 180, -2); yield return View("suite_vanity", 1.2f, 13.2f, 1.7f, 30, 4);
            G.cam.Snap(0); float slow = 0, sum = 0; int count = 0; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            yield return new WaitForSeconds(1); while (count < 300) { float d = Time.unscaledDeltaTime; sum += d; slow = Mathf.Max(slow, d); count++; yield return null; }
            Log($"crowd view: {count / sum:0} fps, slowest frame {slow * 1000:0.0} ms at {Screen.width}x{Screen.height}");
            finished = true; Log("RUN tour done");
        }

        /// The shortcut stealth has to beat: sprint from goal to goal and stab him.
        IEnumerator Rush() { careful = false; rush = true; return Careful("spike"); }

        IEnumerator CarefulChair() => Careful("chair");
        IEnumerator CarefulMonument() => Careful("monument");

        IEnumerator Mission(string how)
        {
            if (job == 1) { yield return Backstage(); if (!failed) yield return Arena(how); goto done; }
            yield return FloorOne(); if (failed) goto done;
            yield return FloorTwo(); if (failed) goto done;
            yield return FloorThree(how);
            done:
            finished = true;
            Log(failed ? "RUN FAILED" : "RUN PASSED");
        }

        IEnumerator FullChair() => Mission("chair");
        IEnumerator FullMonument() => Mission("monument");
        IEnumerator FullSpike() => Mission("spike");

        static IEnumerator Encore(IEnumerator run) { job = 1; return run; }
        /// Only to prove that every route and every kill works: nobody notices the player.
        IEnumerator Route(string how) { careful = false; Unseen = true; return Encore(Mission(how)); }
        IEnumerator EncoreRush() { careful = false; rush = true; return Encore(Careful("spike")); }
        IEnumerator EncoreLights() => Encore(Careful("lights"));
        IEnumerator EncoreHologram() => Encore(Careful("hologram"));
        IEnumerator EncoreFullLights() => Route("lights");
        IEnumerator EncoreFullHologram() => Route("hologram");
        IEnumerator EncoreFullSpike() => Route("spike");
    }
}
#endif
