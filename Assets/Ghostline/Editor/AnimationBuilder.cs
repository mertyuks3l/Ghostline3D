using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Stance = Ghostline.HumanRig.Stance;

namespace Ghostline.EditorTools
{
    /// Writes the animation clips for the jointed people and the Animator Controller that plays them.
    /// Every clip is a pose that changes over time, described as joint angles, and saved as ordinary keyframes,
    /// so it can be opened and edited in Unity's Animation window afterwards.
    public static class AnimationBuilder
    {
        /// Joint angles in degrees: x = pitch (negative swings a limb forward), y = yaw, z = roll.
        class Body
        {
            public Vector3 torso, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR;
            public float drop;           // how far the hips are below standing height
            public float fall;           // 0 = upright, 1 = flat on the back
            public Vector3[] Joints => new[] { torso, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR };
        }

        static readonly string[] names = { "Torso", "Head", "ArmL", "ArmR", "ForeL", "ForeR", "LegL", "LegR", "ShinL", "ShinR" };
        const float Tau = Mathf.PI * 2;

        static string folder;
        static Dictionary<string, string> paths;
        static float hipHeight;

        /// Made once and then left alone, so clips edited by hand survive a rebuild of the tower.
        /// Delete the Animation folder to have them written again.
        public static RuntimeAnimatorController Build(string dir, GameObject anyPerson)
        {
            var made = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dir + "People.controller");
            if (made) return made;
            folder = dir;
            hipHeight = anyPerson.GetComponentsInChildren<Transform>().First(t => t.name == "Hips").localPosition.y;
            // the skeleton TowerBuilder.Rigged puts together; the same for everyone
            paths = new Dictionary<string, string> { ["Hips"] = "Model/Hips", ["Torso"] = "Model/Hips/Torso", ["LegL"] = "Model/Hips/LegL", ["LegR"] = "Model/Hips/LegR" };
            paths["Head"] = paths["Torso"] + "/Head"; paths["ArmL"] = paths["Torso"] + "/ArmL"; paths["ArmR"] = paths["Torso"] + "/ArmR";
            paths["ForeL"] = paths["ArmL"] + "/ForeL"; paths["ForeR"] = paths["ArmR"] + "/ForeR"; paths["ShinL"] = paths["LegL"] + "/ShinL"; paths["ShinR"] = paths["LegR"] + "/ShinR";

            string file = dir + "People.controller";
            var c = AnimatorController.CreateAnimatorControllerAtPath(file);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Rise", AnimatorControllerParameterType.Float);
            c.AddParameter("Stance", AnimatorControllerParameterType.Int);
            c.AddParameter("Holding", AnimatorControllerParameterType.Bool);
            c.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Throw", AnimatorControllerParameterType.Trigger);

            // ---- whole body: one state per stance, reached from anywhere when "Stance" says so
            var body = c.layers[0].stateMachine;
            var states = new Dictionary<Stance, AnimatorState>
            {
                [Stance.Walk] = Tree(c, "Walk", "Speed", (0, Idle()), (1.5f, Step("Walk slow", 1.5f)), (3.3f, Step("Walk fast", 3.3f)), (5.6f, Step("Run", 5.6f))),
                [Stance.Crouch] = Tree(c, "Crouch", "Speed", (0, Sneak("Crouch still", 0, false)), (1.9f, Sneak("Crouch walk", 1.9f, false))),
                [Stance.Crawl] = Tree(c, "Crawl", "Speed", (0, Sneak("Crawl still", 0, true)), (1.9f, Sneak("Crawl move", 1.9f, true))),
                [Stance.Air] = Tree(c, "Air", "Rise", (-5, Hold("Fall", Falling)), (5, Hold("Jump", Rising))),
                [Stance.Sit] = State(body, "Sit", Loop("Sit", Tau / 0.6f, Sitting)),
                [Stance.Type] = State(body, "Type", Loop("Type", Tau, Typing)),
                [Stance.Admire] = State(body, "Admire", Loop("Admire", Tau / 0.7f, Admiring)),
                [Stance.Stunned] = State(body, "Stunned", Loop("Stunned", Tau, Stunned)),
                [Stance.Dead] = State(body, "Dead", Clip("Die", 0.7f, false, Dying)),
            };
            body.defaultState = states[Stance.Walk];
            foreach (var s in states)
            {
                var t = body.AddAnyStateTransition(s.Value);
                t.AddCondition(AnimatorConditionMode.Equals, (int)s.Key, "Stance");
                t.canTransitionToSelf = false; t.hasExitTime = false; t.hasFixedDuration = true;
                t.duration = s.Key is Stance.Air ? 0.08f : s.Key is Stance.Stunned or Stance.Dead ? 0.12f : 0.2f;
            }

            // ---- arms only, on top: aiming (its weight is how far the rifle is raised) and carrying
            var arms = new AvatarMask { name = "Arms" };
            foreach (var p in paths.Values) Enable(arms, p, p.Contains("/Arm"));
            AssetDatabase.AddObjectToAsset(arms, c);

            var aim = Layer(c, "Aim", arms, 0);
            var ready = State(aim, "Ready", Clip("Aim", 0.5f, true, _ => Aiming(0), true));
            var fire = State(aim, "Fire", Clip("Fire", 0.12f, false, t => Aiming(1 - t / 0.12f), true));
            aim.defaultState = ready;
            On(aim.AddAnyStateTransition(fire), "Fire", 0.02f);
            Then(fire.AddTransition(ready), 0.05f);

            var hands = Layer(c, "Hands", arms, 1);
            var empty = hands.AddState("Empty"); empty.writeDefaultValues = false;
            var hold = State(hands, "Hold", Clip("Hold", 0.5f, true, _ => Holding(), true));
            var fling = State(hands, "Throw", Clip("Throw", 0.38f, false, Throwing, true));
            hold.writeDefaultValues = fling.writeDefaultValues = false;
            hands.defaultState = empty;
            var take = empty.AddTransition(hold); take.AddCondition(AnimatorConditionMode.If, 0, "Holding"); take.hasExitTime = false; take.duration = 0.15f;
            On(hands.AddAnyStateTransition(fling), "Throw", 0.03f);
            Then(fling.AddTransition(empty), 0.15f);

            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }

        // ------------------------------------------------------------------ poses

        /// One full stride of walking or running at a speed, p = 0..Tau.
        static Body Stride(float p, float speed)
        {
            float run = Mathf.InverseLerp(2.5f, 5.5f, speed), swing = Mathf.Lerp(26, 48, run), s = Mathf.Sin(p), c = Mathf.Cos(p);
            return new Body
            {
                torso = new(Mathf.Lerp(1.5f, 14, run), s * swing * 0.12f, 0),
                armL = new(s * swing * 0.85f, 0, -5), armR = new(-s * swing * 0.85f, 0, 5),
                foreL = new(Mathf.Lerp(-12, -75, run), 0, 0), foreR = new(Mathf.Lerp(-12, -75, run), 0, 0),
                legL = new(-s * swing, 0, 0), legR = new(s * swing, 0, 0),
                shinL = new(Mathf.Max(0, c) * swing * 1.5f + 4, 0, 0), shinR = new(Mathf.Max(0, -c) * swing * 1.5f + 4, 0, 0),
                drop = Mathf.Abs(s) * 0.035f * (1 + run)
            };
        }

        static AnimationClip Idle() => Loop("Idle", Tau / 1.4f, t => new Body
        {
            torso = new(1.5f + Mathf.Sin(t * 1.4f) * 0.6f, 0, 0), armL = new(0, 0, -5), armR = new(0, 0, 5), foreL = new(-12, 0, 0), foreR = new(-12, 0, 0),
            shinL = new(2, 0, 0), shinR = new(2, 0, 0), drop = Mathf.Sin(t * 1.4f) * 0.004f
        });

        /// Feet keep pace with the ground: the faster the walk, the shorter the stride takes.
        static float Pace(float speed) => 3.2f + speed * 1.55f;
        static AnimationClip Step(string name, float speed) => Loop(name, Tau / Pace(speed), t => Stride(t * Pace(speed), speed));

        static AnimationClip Sneak(string name, float speed, bool low) => Loop(name, Tau / (speed > 0 ? Pace(speed) : 1.4f), t =>
        {
            float s = speed > 0 ? Mathf.Sin(t * Pace(speed)) * 26 : 0, breath = speed > 0 ? 0 : Mathf.Sin(t * 1.4f), k = low ? 1.35f : 1;
            return new Body
            {
                torso = new((low ? 66 : 34) + breath * 0.6f, s * 0.1f, 0), head = new(low ? -50 : -24, 0, 0),
                legL = new(-62 * k - s * 0.65f, 0, 0), legR = new(-62 * k + s * 0.65f, 0, 0), shinL = new(112 * k + s * 0.25f, 0, 0), shinR = new(112 * k - s * 0.25f, 0, 0),
                armL = new(-38 + s * 0.5f, 0, -8), armR = new(-38 - s * 0.5f, 0, 8), foreL = new(-58, 0, 0), foreR = new(-58, 0, 0),
                drop = low ? 0.56f : 0.38f
            };
        });

        static Body Rising() => new()
        {
            torso = new(10, 0, 0), head = new(-6, 0, 0), armL = new(-46, 0, -26), armR = new(-46, 0, 26), foreL = new(-50, 0, 0), foreR = new(-50, 0, 0),
            legL = new(-52, 0, 0), legR = new(6, 0, 0), shinL = new(70, 0, 0), shinR = new(36, 0, 0)
        };

        static Body Falling() => new()
        {
            torso = new(4, 0, 0), head = new(10, 0, 0), armL = new(-20, 0, -58), armR = new(-20, 0, 58), foreL = new(-28, 0, 0), foreR = new(-28, 0, 0),
            legL = new(-26, 0, 0), legR = new(-8, 0, 0), shinL = new(34, 0, 0), shinR = new(26, 0, 0)
        };

        static Body Sitting(float t) => new()
        {
            legL = new(-84, 0, -5), legR = new(-84, 0, 5), shinL = new(72, 0, 0), shinR = new(72, 0, 0), torso = new(-16, 0, 0), head = new(8, Mathf.Sin(t * 0.6f) * 8, 0),
            armL = new(-22, 0, -14), armR = new(-22, 0, 14), foreL = new(-62, 0, 0), foreR = new(-62, 0, 0), drop = 0.31f
        };

        static Body Typing(float t) => new()
        {
            armL = new(-42 + Mathf.Sin(t * 9) * 3, 0, -2), armR = new(-42 + Mathf.Cos(t * 11) * 3, 0, 2), foreL = new(-48, 0, 0), foreR = new(-48, 0, 0),
            torso = new(10, 0, 0), head = new(14, 0, 0), shinL = new(2, 0, 0), shinR = new(2, 0, 0)
        };

        static Body Admiring(float t) => new()
        {
            armL = new(26, 0, 12), armR = new(26, 0, -12), foreL = new(-28, 0, 30), foreR = new(-28, 0, -30), torso = new(1.5f, 0, 0),
            head = new(-22, Mathf.Sin(t * 0.7f) * 10, 0), shinL = new(2, 0, 0), shinR = new(2, 0, 0)
        };

        static Body Stunned(float t)
        {
            float j = Mathf.Sin(t * 13) * 4 + Mathf.Sin(t * 21 + 1) * 4;         // whole numbers, so the loop has no seam
            return new Body
            {
                torso = new(24 + j, j, 0), head = new(26, j * 2, j), drop = 0.08f, shinL = new(14, 0, 0), shinR = new(14, 0, 0), legL = new(-8, 0, 0), legR = new(-8, 0, 0),
                armL = new(-115 + j, 0, 24), armR = new(-115 - j, 0, -24), foreL = new(-100, 0, 0), foreR = new(-100, 0, 0)
            };
        }

        static Body Dying(float t)
        {
            float f = Mathf.Clamp01(t / 0.45f);
            return new Body
            {
                armL = new(-30, 0, -70), armR = new(10, 0, 55), foreL = new(-30, 0, 0), foreR = new(-12, 0, 0), legL = new(-22, 0, -10), legR = new(4, 0, 9),
                shinL = new(34, 0, 0), shinR = new(8, 0, 0), torso = new(-4, 10, 0), head = new(-12, 34, 0), fall = f * f
            };
        }

        static Body Aiming(float kick) => new() { armR = new(-84 - kick * 9, -6, 0), foreR = new(-6, 0, 0), armL = new(-74 - kick * 6, 34, 0), foreL = new(-22, 0, 0) };
        static Body Holding() => new() { armR = new(-28, 0, 6), foreR = new(-62, 0, 0), armL = new(4, 0, -6), foreL = new(-14, 0, 0) };

        /// Wind up behind the head, whip forward, follow through.
        static Body Throwing(float t)
        {
            float back = Mathf.Clamp01(t / 0.12f), forward = Mathf.SmoothStep(0, 1, (t - 0.12f) / 0.14f);
            return new Body
            {
                armR = Vector3.Lerp(Vector3.Lerp(new(-28, 0, 6), new(-150, 0, 24), back), new(-58, -14, 0), forward),
                foreR = Vector3.Lerp(Vector3.Lerp(new(-62, 0, 0), new(-95, 0, 0), back), new(-8, 0, 0), forward),
                armL = new(-30 * back, 0, -18), foreL = new(-24, 0, 0)
            };
        }

        // ------------------------------------------------------------------ clips

        static AnimationClip Loop(string name, float length, Func<float, Body> at) => Clip(name, length, true, at);
        static AnimationClip Hold(string name, Func<Body> pose) => Clip(name, 0.5f, true, _ => pose());

        /// Sample a pose function into a clip: rotations for every joint, plus the hips' height and tilt.
        static AnimationClip Clip(string name, float length, bool loop, Func<float, Body> at, bool armsOnly = false)
        {
            var clip = new AnimationClip { name = name, frameRate = 60 };
            int keys = Mathf.Max(2, Mathf.CeilToInt(length * 30));
            var samples = Enumerable.Range(0, keys + 1).Select(i => (t: length * i / keys, pose: at(length * i / keys))).ToArray();

            for (int j = 0; j < names.Length; j++)
            {
                if (armsOnly && !names[j].StartsWith("Arm") && !names[j].StartsWith("Fore")) continue;
                int k = j;
                Turn(clip, paths[names[j]], samples.Select(s => (s.t, Quaternion.Euler(s.pose.Joints[k]))).ToArray());
            }
            if (!armsOnly)
            {
                Turn(clip, paths["Hips"], samples.Select(s => (s.t, Quaternion.Euler(-88 * s.pose.fall, 0, 0))).ToArray());
                Curve(clip, paths["Hips"], "m_LocalPosition.y", samples.Select(s => (s.t, hipHeight - s.pose.drop - s.pose.fall * (hipHeight - 0.16f))).ToArray());
            }
            clip.EnsureQuaternionContinuity();
            var set = AnimationUtility.GetAnimationClipSettings(clip); set.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, set);

            string file = folder + name + ".anim";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(clip, file);
            return clip;
        }

        static void Turn(AnimationClip clip, string path, (float t, Quaternion q)[] keys)
        {
            for (int a = 0; a < 4; a++)
            {
                int axis = a;
                Curve(clip, path, "m_LocalRotation." + "xyzw"[axis], keys.Select(k => (k.t, k.q[axis])).ToArray());
            }
        }

        static void Curve(AnimationClip clip, string path, string property, (float t, float v)[] keys)
        {
            // a joint that never moves needs two keys, not a hundred
            if (keys.All(k => Mathf.Abs(k.v - keys[0].v) < 1e-5f)) keys = new[] { keys[0], keys[^1] };
            var c = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Auto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Auto); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), c);
        }

        // ------------------------------------------------------------- controller

        static AnimatorState Tree(AnimatorController c, string name, string parameter, params (float at, AnimationClip clip)[] clips)
        {
            var state = c.CreateBlendTreeInController(name, out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = parameter; tree.useAutomaticThresholds = false;
            foreach (var (at, clip) in clips) tree.AddChild(clip, at);
            return state;
        }

        static AnimatorState State(AnimatorStateMachine m, string name, AnimationClip clip) { var s = m.AddState(name); s.motion = clip; return s; }

        static AnimatorStateMachine Layer(AnimatorController c, string name, AvatarMask mask, float weight)
        {
            var m = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(m, c);
            c.AddLayer(new AnimatorControllerLayer { name = name, stateMachine = m, avatarMask = mask, defaultWeight = weight, blendingMode = AnimatorLayerBlendingMode.Override });
            return m;
        }

        static void On(AnimatorStateTransition t, string trigger, float duration) { t.AddCondition(AnimatorConditionMode.If, 0, trigger); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = duration; }
        static void Then(AnimatorStateTransition t, float duration) { t.hasExitTime = true; t.exitTime = 0.9f; t.hasFixedDuration = true; t.duration = duration; }

        static void Enable(AvatarMask m, string path, bool on)
        {
            int i = m.transformCount++;
            m.SetTransformPath(i, path); m.SetTransformActive(i, on);
        }
    }
}
