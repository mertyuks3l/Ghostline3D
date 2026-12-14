using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ghostline.EditorTools
{
    /// The look of Halo Arena: what each room style is made of, the things on its walls, and the whole concert.
    /// Walls you can bump into and routes belong to TowerData; nothing here changes how the mission plays.
    public static partial class TowerBuilder
    {
        struct Style { public string side, floor, ceil, lamp; }

        static Style Look(string side, string floor, string ceil, string lamp) => new() { side = "Side_" + side, floor = "Floor_" + floor, ceil = "Ceil_" + ceil, lamp = "Lamp_" + lamp };
        static readonly Style Tower = new() { floor = "FloorTile", ceil = "CeilTile", lamp = "CeilLamp" };

        static readonly Dictionary<string, Style> styles = new()
        {
            ["Crew"] = Look("Crew", "Screed", "Open", "Cage"), ["Dock"] = Look("Dock", "Screed", "Open", "Cage"), ["Guard"] = Look("Guard", "Screed", "Open", "Cage"),
            ["Cafe"] = Look("Cafe", "Check", "Fine", "Cage"), ["Sound"] = Look("Sound", "Plank", "Open", "Cage"), ["Lounge"] = Look("Lounge", "Carpet", "Fine", "Halo"),
            ["Arena"] = Look("Arena", "Arena", "Open", "Halo"), ["Bar"] = Look("Bar", "Walnut", "Fine", "Halo"), ["Roof"] = Look("Arena", "Screed", "Open", "Halo"),
        };

        /// "A:Dock K:Crew" for one room letter. Floors without styles get the parts of Mordane Tower.
        static Style StyleOf(FloorSpec spec, char room)
        {
            if (spec.style == null) return Tower;
            foreach (var s in spec.style.Split(' ')) if (s[0] == room) return styles[s[2..]];
            return Tower;
        }

        /// While a floor is being built, this swaps the colours of the shared models: "Wall:Plaster NCyan:NPink".
        static Dictionary<string, string> skin;
        static void Wear(string list) => skin = list?.Split(' ').Select(x => x.Split(':')).ToDictionary(x => x[0], x => x[1]);
        static Material Skinned(Material m) => skin != null && m && skin.TryGetValue(m.name, out var n) ? mats[n] : m;
        static void Reskin(GameObject g) { if (skin != null) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(Skinned).ToArray(); }

        /// Hang something on a wall: (c, z) is a point on the wall line, yaw is the way it faces.
        static void Hang(Transform floor, string model, float c, float z, float yaw, float y, float off = 0.16f) =>
            Static(model, floor, P(c, z, y) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * off, yaw);

        static void DressBackstage(FloorMap map)
        {
            var f = map.transform.Find("Statics");
            Wear(TowerData.Floors[3].skin);
            // posters of the tour, all the way along the entrance and the corridor
            int k = 0; void Poster(float c, float z, float yaw, float off = 0.16f) => Hang(f, "Poster" + "ABC"[k++ % 3], c, z, yaw, 1.95f, off);
            foreach (float c in new[] { 1.4f, 2.0f, 6.6f, 10.3f, 10.9f, 19.6f, 20.2f }) Poster(c, 4, 180);
            foreach (float c in new[] { 1.2f, 7.4f, 8.0f, 13.3f, 14.0f, 19.2f, 24.3f, 24.9f }) Poster(c, 12, 180);
            foreach (float c in new[] { 2.2f, 7.2f, 19.8f, 20.4f }) Poster(c, 10, 0);
            foreach (float z in new[] { 4.9f, 8.7f }) { Poster(17, z, 270); }
            Poster(26, 5.6f, 270, 0.2f); Poster(26, 13.0f, 270); Poster(15, 8.8f, 270);
            Hang(f, "Banner", 17, 9.2f, 90, 2.1f, 0.2f);
            Hang(f, "Sign_Halo", 14.5f, 0, 0, 3.0f, 0.2f); Hang(f, "Sign_Encore", 20.6f, 0, 0, 2.4f, 0.2f); Hang(f, "Sign_Encore", 12, 12, 180, 3.0f, 0.2f);
            foreach (var (c, z, yaw) in new[] { (6f, 11.0f, 4f), (7f, 11.06f, -3f), (19.5f, 10.7f, 0f), (20.5f, 10.7f, 5f), (21.4f, 5.2f, 70f), (23.6f, 8.3f, 20f), (15.9f, 8.2f, 88f), (10.5f, 2.6f, 10f) }) Static("Cable", f, P(c, z), yaw);
            // a yellow line to follow from the corridor to the stage lift
            Block("ShirtC", f, P(21, 10.95f, 0.004f), new Vector3(19, 0.008f, 0.09f)); Block("ShirtC", f, P(16.25f, 11.45f, 0.004f), new Vector3(0.09f, 0.008f, 2));
            Glimmer(map.transform, P(9, 2.4f, 2.4f), Hex("#ff8fc4"), 7, 7); Glimmer(map.transform, P(19.5f, 14.6f, 1.6f), Hex("#ffc98a"), 5, 5); Glimmer(map.transform, P(22.5f, 14.6f, 1.6f), Hex("#ffc98a"), 5, 5);
            Wear(null);
        }

        static void DressArena(GameManager gm)
        {
            FloorMap map = gm.floors[4]; var f = map.transform.Find("Statics");
            Wear(TowerData.Floors[4].skin);
            const float Mid = 13, Back = 10.9f;                     // the middle of the stage and the frame behind it

            // --- the stage
            for (int i = 0; i < 10; i++) Static("StageLip", f, new Vector3(26 - 10.5f + 1.05f + i * 2.1f, 0, 9.1f * Cell), 180);
            foreach (float c in new[] { 8.6f, 10.8f, 15.2f, 17.4f }) Block("NViolet", f, P(c, 10.05f, 0.602f), new Vector3(0.05f, 0.012f, 3.7f));
            foreach (float z in new[] { 9.5f, 10.5f }) Block("NPink", f, P(Mid, z, 0.602f), new Vector3(20.9f, 0.01f, 0.03f));
            Static("Drums", f, P(10.6f, 10.48f, 0.6f), 180); Static("Keys", f, P(14.9f, 10.62f, 0.6f), 180); Static("Amp", f, P(9.4f, 10.72f, 0.6f), 180); Static("Guitars", f, P(17.0f, 10.75f, 0.6f), 180);
            Static("StageHalo", f, P(Mid, 10.93f, 3.7f), 180);
            var led = New("LED wall", map.transform, P(Mid, 10.975f, 4.0f)); led.transform.localScale = new Vector3(20.4f, 6.2f, 1);
            led.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx"); led.AddComponent<MeshRenderer>().sharedMaterial = mats["LedWall"];
            Block("Soot", f, P(Mid, 11.05f, 5.8f), new Vector3(21, 2.8f, 0.2f));
            foreach (float c in new[] { 8.2f, 10, 12, 14, 16, 17.8f }) Block("Steel", f, P(c, 11.12f, 3.6f), new Vector3(0.12f, 7.2f, 0.12f));       // ribs, for whoever walks behind it
            foreach (float y in new[] { 1.4f, 3.2f, 5.2f }) Block("Steel", f, P(Mid, 11.11f, y), new Vector3(20.8f, 0.08f, 0.08f));
            Static("Sign_Mirelle", f, P(Mid, Back, 9.0f), 180);
            foreach (float c in new[] { 7.9f, 18.1f }) foreach (int k in new[] { 0, 1 }) Static("TrussMast", f, P(c, Back, k * 4), 0, new Vector3(0.7f, 1, 0.7f));
            for (int i = 0; i < 11; i++) Static("TrussBeam", f, new Vector3(26 - 10 + i * 2, 8.0f, Back * Cell));
            foreach (float c in new[] { 8.7f, 17.3f })
            {
                for (int i = 0; i < 2; i++) Static("TrussBeam", f, P(c, Back - 0.6f - i, 8.0f), 90);
                Static("LineArray", f, P(c, 9.25f, 7.5f), 180);
            }

            // --- the ring above the crowd, on two long beams between the roofs
            foreach (float c in new[] { 10f, 16f })
            {
                for (int i = 0; i < 12; i++) Static("TrussBeam", f, new Vector3(c * Cell, 10.6f, 1.6f + i * 2), 90);
                foreach (float z in new[] { 0.5f, 12.4f }) foreach (int k in new[] { 0, 1 }) Static("TrussMast", f, P(c, z, 4.1f + k * 3.2f), 0, new Vector3(0.7f, 0.8f, 0.7f));
            }
            Static("SkyHalo", f, P(Mid, 6.2f, 10.1f), 0);

            // --- the stands, on the roof south of the crowd
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 25; i++)
                {
                    if (i == 12 && row < 4) { Block("Soot", f, new Vector3(2 + i * 2, 4.15f + row * 0.35f, 6.9f - row * 1.9f), new Vector3(2, 0.7f * row + 0.1f, 1.9f)); continue; }      // the stairs
                    Static("Stand", f, new Vector3(2 + i * 2, 4.15f + row * 0.7f, 6.9f - row * 1.9f));
                    if (row > 0) Block("Soot", f, new Vector3(2 + i * 2, 4.15f + row * 0.35f, 6.9f - row * 1.9f), new Vector3(2, row * 0.7f, 1.88f));
                }
            Block("Rosegold", f, new Vector3(26, 4.7f, 8.02f), new Vector3(52, 0.06f, 0.06f)); Block("Glass", f, new Vector3(26, 4.4f, 8.02f), new Vector3(52, 0.6f, 0.02f));

            // --- walls
            foreach (float c in new[] { 1.2f, 5.0f, 7.6f, 12.4f, 14.2f, 17.4f, 22.2f, 24.6f }) Hang(f, "Banner", c, 4, 0, 1.95f, 0.2f);
            foreach (var (m, c, z, yaw) in new[] { ("PosterA", 1.6f, 4f, 180f), ("PosterB", 5.0f, 4f, 180f), ("PosterC", 3.8f, 9f, 0f), ("PosterA", 22.2f, 9f, 0f), ("PosterB", 25.2f, 12f, 180f), ("PosterC", 1.2f, 12f, 0f), ("PosterA", 4.4f, 12f, 0f), ("PosterB", 24.4f, 4f, 180f), ("PosterC", 17.2f, 4f, 180f) }) Hang(f, m, c, z, yaw, 1.95f, 0.2f);
            Hang(f, "Sign_HaloBar", 20, 4, 180, 3.3f, 0.2f); Hang(f, "Sign_HaloBar", 20, 4, 0, 3.3f, 0.2f); Hang(f, "Sign_Encore", 3, 4, 0, 3.4f, 0.2f);
            Glimmer(map.transform, P(2.4f, 14.6f, 1.6f), Hex("#ffc98a"), 5, 5); Glimmer(map.transform, P(20.5f, 1.2f, 2.2f), Hex("#ffb070"), 8, 7);

            // --- the people
            var crowd = New("Crowd", map.transform).AddComponent<Crowd>(); var rnd = new System.Random(5); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            crowd.looks = Enumerable.Range(1, 8).Select(i =>
            {
                var r = models["Fan_" + i].GetComponentInChildren<MeshRenderer>();
                return new Crowd.Look { mesh = r.GetComponent<MeshFilter>().sharedMesh, materials = r.sharedMaterials.Select(CastMaterial).ToArray(), fix = r.localToWorldMatrix };
            }).ToArray();
            foreach (var l in crowd.looks) foreach (var m in l.materials) m.enableInstancing = true;       // or a build leaves the shader for it out
            var people = new List<Crowd.Person>();
            void Add(Vector3 p) => people.Add(new Crowd.Person { pos = p, yaw = Mathf.Clamp((26 - p.x) * 1.6f, -38, 38) + R(-9, 9), size = R(0.94f, 1.07f), phase = R(0, 1), look = rnd.Next(8) });
            foreach (var s in TowerData.Floors[4].blocks.Where(b => b.StartsWith("Crowd")))
            {
                var a = s.Split(' '); Vector3 mid = P(F(a[1]), F(a[2])); float w = F(a[3]), d = F(a[4]);
                int across = Mathf.RoundToInt(w / 0.62f);
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < across; i++) Add(mid + new Vector3(-w / 2 + w * (i + 0.5f + (row == 0 ? 0.2f : -0.2f)) / across + R(-0.06f, 0.06f), 0, (row - 0.5f) * d * 0.52f + R(-0.08f, 0.08f)));
            }
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 50; i++) if (i / 2 != 12 && R(0, 1) < 0.62f) Add(new Vector3(1.5f + i, 4.85f + row * 0.7f, 7.35f - row * 1.9f));
            crowd.people = people.ToArray();

            // --- the lamps
            var show = New("Light show", map.transform).AddComponent<LightShow>();
            show.star = New("Star", show.transform, P(Mid, 9.9f, 0.6f)).transform;
            show.colours = new[] { Hex("#ffb38a"), Hex("#ff3f9f"), Hex("#7a45ff"), Hex("#36c8ff") };
            var lamps = new List<LightShow.Lamp>();
            void Lamp(Vector3 at, float length, bool real)
            {
                var head = Model("MovingHead", show.transform, at).transform;
                var beam = Model("LightBeam", head, new Vector3(0, -0.3f, 0)); beam.transform.localScale = new Vector3(length * 0.16f, length, length * 0.16f);
                var r = beam.GetComponentInChildren<MeshRenderer>(); r.sharedMaterial = mats["Beam"]; r.shadowCastingMode = ShadowCastingMode.Off;
                Light l = null;
                if (real)
                {
                    l = New("Spot", head, new Vector3(0, -0.35f, 0)).AddComponent<Light>(); l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    l.type = LightType.Spot; l.spotAngle = 26; l.innerSpotAngle = 12; l.range = 20; l.shadows = LightShadows.None;
                }
                lamps.Add(new LightShow.Lamp { head = head, beam = r, spot = l });
            }
            for (int i = 0; i < 8; i++) Lamp(new Vector3(26 + (i - 3.5f) * 2.4f, 7.65f, Back * Cell - 0.1f), 11, i % 3 == 1);
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) / 8 * Mathf.PI * 2; Lamp(P(Mid, 6.2f, 9.7f) + new Vector3(Mathf.Cos(a) * 8, 0, Mathf.Sin(a) * 8), 12, i % 2 == 0); }
            show.lamps = lamps.ToArray();
            Wear(null);
        }
    }
}
