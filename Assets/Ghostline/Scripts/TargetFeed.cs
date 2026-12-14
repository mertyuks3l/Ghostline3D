using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Ghostline
{
    /// A live picture of a target for the briefing, the mission screen and the HUD: a copy of the very
    /// model the player will meet, on a small lit stage far below the tower. It only renders while it is on screen.
    public class TargetFeed : MonoBehaviour
    {
        public enum Shot { Off, Body, Face }

        public RenderTexture Picture { get; private set; }

        Camera cam;
        Transform model, head;
        float due;
        Shot shot;

        public static TargetFeed Make(Target target, int slot)
        {
            var stage = new GameObject("Target portrait");
            stage.transform.position = new Vector3(60 + slot * 20, -300, 0);
            stage.SetActive(false);                                     // so the copy never wakes up as a second target
            var copy = Instantiate(target.gameObject, stage.transform);
            copy.name = target.name + " copy";
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            DestroyImmediate(copy.GetComponent<Target>());
            DestroyImmediate(copy.GetComponent<NavMeshAgent>());
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var l in copy.GetComponentsInChildren<Light>(true)) DestroyImmediate(l.gameObject);
            copy.SetActive(true);

            var f = stage.AddComponent<TargetFeed>();
            f.model = copy.transform;
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) if (t.name == "Head") f.head = t;
            f.Lamp(new Vector3(0.9f, 2.2f, 1.9f), new Color(1, 0.96f, 0.9f), 2.6f);
            f.Lamp(new Vector3(-1.3f, 1.9f, -0.9f), new Color(1, 0.72f, 0.25f), 3.2f);
            f.Lamp(new Vector3(1.4f, 1.2f, -1.0f), new Color(0.35f, 0.85f, 1), 2.4f);

            f.Picture = new RenderTexture(768, 1024, 24) { name = "Target portrait", antiAliasing = 4 };
            f.cam = new GameObject("Camera").AddComponent<Camera>();
            f.cam.transform.SetParent(stage.transform, false);
            f.cam.nearClipPlane = 0.1f; f.cam.farClipPlane = 12; f.cam.depth = -6;
            f.cam.clearFlags = CameraClearFlags.SolidColor; f.cam.backgroundColor = new Color(0.16f, 0.11f, 0.2f);
            f.cam.targetTexture = f.Picture; f.cam.enabled = false;
            var data = f.cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true; data.renderShadows = false;
            stage.SetActive(true);
            return f;
        }

        void Lamp(Vector3 at, Color c, float strength)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = at;
            l.type = LightType.Point; l.color = c; l.intensity = strength; l.range = 5; l.shadows = LightShadows.None;
        }

        void OnDestroy() { if (Picture) Picture.Release(); }

        public void Show(Shot s)
        {
            if (s == shot) return;
            shot = s; due = 0;
            if (s == Shot.Off) cam.enabled = false;
        }

        void LateUpdate()
        {
            if (shot == Shot.Off) return;
            due -= Time.unscaledDeltaTime;
            cam.enabled = due <= 0;                                     // thirty pictures a second is plenty
            if (due > 0) return;
            due = Mathf.Max(due + 1 / 30f, 0);

            bool face = shot == Shot.Face;
            model.localRotation = Quaternion.Euler(0, (face ? 14 : 34) * Mathf.Sin(Time.unscaledTime * 0.45f) + 12, 0);
            Vector3 at = face ? head.position + Vector3.up * 0.07f : transform.position + Vector3.up * 0.93f;
            cam.fieldOfView = face ? 13 : 25.5f;
            cam.transform.position = at + new Vector3(0, face ? 0.02f : 0.12f, face ? 3 : 4.4f);
            cam.transform.LookAt(at);
        }
    }
}
