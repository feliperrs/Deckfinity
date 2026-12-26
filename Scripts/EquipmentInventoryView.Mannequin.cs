using Godot;
using System.Linq;

public partial class EquipmentInventoryView
{
    private void AddLoadoutMannequin()
    {
        var figure = Place(new Control { Name = "ArmoredMannequin", MouseFilter = MouseFilterEnum.Ignore }, 108, 115, 86, 238);
        figure.Draw += () =>
        {
            var shadow = new Color("0a101b");
            var steel = new Color("627685");
            var light = new Color("9aabb5");
            var bevel = new Color("354858");
            var brass = new Color("d6ae72");
            var cloth = new Color("29414b");

            void Plate(Color color, params Vector2[] points)
            {
                figure.DrawColoredPolygon(points, color);
                figure.DrawPolyline(points.Append(points[0]).ToArray(), shadow, 1.4f, true);
            }

            void Line(Color color, Vector2 from, Vector2 to, float width = 1.4f) =>
                figure.DrawLine(from, to, color, width, true);

            figure.DrawArc(new Vector2(43, 46), 35, 0, Mathf.Tau, 64, new Color("4f453c"), 1.2f, true);
            figure.DrawLine(new Vector2(12, 228), new Vector2(74, 228), new Color("394856"), 2, true);
            Plate(cloth, new(19, 54), new(67, 54), new(78, 208), new(55, 221), new(26, 219), new(8, 207));
            Line(new Color("45616b"), new(17, 190), new(25, 83));
            Line(new Color("45616b"), new(69, 190), new(61, 83));

            for (int direction = -1; direction <= 1; direction += 2)
            {
                Vector2 Side(float x, float y) => new(43 + x * direction, y);
                Plate(bevel, Side(4, 126), Side(22, 124), Side(21, 161), Side(9, 169));
                Plate(steel, Side(7, 164), Side(21, 156), Side(23, 174), Side(16, 204), Side(8, 205));
                Plate(light, Side(6, 164), Side(16, 159), Side(21, 165), Side(16, 174), Side(9, 172));
                Plate(bevel, Side(8, 201), Side(19, 201), Side(23, 214), Side(29, 220), Side(12, 222), Side(6, 217));
                Line(light, Side(15, 175), Side(13, 197));
                Line(brass, Side(12, 216), Side(23, 216));

                Plate(bevel, Side(23, 65), Side(34, 74), Side(35, 108), Side(25, 111), Side(21, 91));
                Plate(steel, Side(22, 97), Side(33, 94), Side(37, 116), Side(32, 130), Side(24, 124));
                Plate(light, Side(17, 55), Side(28, 52), Side(37, 63), Side(33, 76), Side(21, 71));
                Line(brass, Side(22, 66), Side(33, 69));
                Plate(steel, Side(8, 118), Side(25, 114), Side(25, 133), Side(7, 145));
            }

            Plate(steel, new(22, 58), new(43, 49), new(64, 58), new(63, 78), new(57, 102), new(43, 113), new(29, 102), new(23, 78));
            Plate(light, new(25, 59), new(43, 53), new(42, 91), new(29, 84));
            Plate(bevel, new(43, 53), new(62, 60), new(57, 87), new(43, 99));
            Line(brass, new(26, 68), new(43, 77), 2);
            Line(brass, new(43, 77), new(60, 68), 2);
            Plate(brass, new(43, 76), new(48, 83), new(43, 91), new(38, 83));
            Plate(bevel, new(27, 101), new(43, 109), new(59, 101), new(61, 119), new(25, 119));
            Line(brass, new(26, 114), new(60, 114), 2);
            Plate(steel, new(31, 23), new(43, 15), new(55, 23), new(57, 39), new(51, 49), new(43, 53), new(35, 49), new(29, 39));
            Plate(light, new(31, 24), new(43, 17), new(42, 34), new(30, 33));
            Plate(shadow, new(31, 34), new(42, 37), new(55, 34), new(53, 40), new(44, 42), new(33, 39));
            Line(brass, new(43, 19), new(43, 33));
            Line(brass, new(43, 42), new(43, 49));
        };
    }
}
