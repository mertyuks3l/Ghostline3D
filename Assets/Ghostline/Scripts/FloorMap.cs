using System;
using UnityEngine;

namespace Ghostline
{
    /// The letter grid a floor was built from. Kept at runtime for room lookups and the minimap.
    public class FloorMap : MonoBehaviour
    {
        public const float Cell = 2f;

        public enum Edge { Door, Open, Vent, Laser }
        [Serializable] public struct Opening { public int c, z; public bool north; public Edge type; }

        public string title;
        public string[] rows;          // rows[0] is the far (north) row
        public Opening[] openings;
        public Room[] rooms;
        public Color[] ambient;        // the light that is everywhere: from above, from the sides, from below

        public int Width => rows[0].Length;
        public int Depth => rows.Length;

        public char At(int c, int z) => c < 0 || z < 0 || c >= Width || z >= Depth ? '.' : rows[Depth - 1 - z][c];

        public Room RoomAt(Vector3 world)
        {
            var p = world - transform.position;
            char id = At(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
            foreach (var r in rooms) if (r.id == id) return r;
            return null;
        }

        public bool IsOpening(int c, int z, bool north)
        {
            foreach (var o in openings) if (o.c == c && o.z == z && o.north == north) return true;
            return false;
        }
    }
}
