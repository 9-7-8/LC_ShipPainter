using UnityEngine;

namespace ShipPainter
{
    /// <summary>The big surfaces of the ship that can be painted. The numbers may be stored in share codes: never renumber them.</summary>
    internal enum Surface : byte { Walls = 0, Floor = 1, Ceiling = 2, Outside = 3 }

    internal static class Surfaces
    {
        internal static readonly Surface[] All = { Surface.Walls, Surface.Floor, Surface.Ceiling, Surface.Outside };

        internal static string Label(Surface s) => s switch
        {
            Surface.Walls => "Inside walls",
            Surface.Floor => "Floor",
            Surface.Ceiling => "Ceiling",
            _ => "Outside",
        };

        /// <summary>Which surface a triangle belongs to (world space). Inside: its middle is in the ship's inner room (a little
        /// bigger, since the walls sit on its edge) and it faces into the room; then floor, ceiling or wall by which way it faces.
        /// Everything else is the outside.</summary>
        internal static Surface Classify(Vector3 mid, Vector3 normal, Bounds room, Bounds roomGrown)
        {
            bool inside = roomGrown.Contains(mid) && Vector3.Dot(normal, room.center - mid) > 0f;
            if (!inside) return Surface.Outside;
            if (normal.y > 0.7f) return Surface.Floor;
            if (normal.y < -0.7f) return Surface.Ceiling;
            return Surface.Walls;
        }
    }
}
