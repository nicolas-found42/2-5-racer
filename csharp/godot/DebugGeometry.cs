using Godot;
using Racer.Core;

namespace RacerGodot;

internal static class DebugGeometry
{
    public static void Draw(Control canvas, Camera3D camera, Car car, Vector3 at, bool forces, bool collision)
    {
        const float u = (float)CityPlan.UnitsPerMetre;
        Vector3 forward = new((float)Math.Cos(car.A), 0, (float)Math.Sin(car.A));
        Vector3 side = forward.Cross(Vector3.Up);
        void Line(Vector3 a, Vector3 b, Color color, float width = 2)
        {
            if (camera.IsPositionBehind(a) || camera.IsPositionBehind(b)) return;
            canvas.DrawLine(camera.UnprojectPosition(a), camera.UnprojectPosition(b), color, width, true);
        }
        if (forces)
        {
            void Arrow(Vector3 v, Color color)
            {
                if (v.LengthSquared() < .001) return;
                var start = at + Vector3.Up * 1.6f;
                var tip = start + v;
                var back = tip - v.Normalized() * .45f;
                var wing = v.Normalized().Cross(Vector3.Up) * .24f;
                Line(start, tip, color, 3);
                Line(tip, back + wing, color, 3);
                Line(tip, back - wing, color, 3);
            }
            Arrow(new Vector3((float)car.Vx, 0, (float)car.Vy) * (.25f / u), Colors.Aquamarine);
            Arrow((forward * (float)car.Ax + side * (float)car.Ay) * .5f, Colors.Orange);
        }
        if (!collision) return;
        var (radius, reach) = Sim.CollisionShape(car);
        for (int i = -1; i <= 1; i++)
        {
            var center = at + Vector3.Up * .3f + forward * (float)(i * reach / u);
            Vector3 Point(int n) => center + Vector3.Right.Rotated(Vector3.Up, n * Mathf.Tau / 24) * (float)(radius / u);
            for (int j = 0; j < 24; j++) Line(Point(j), Point(j + 1), Colors.Cyan);
        }
        foreach (var b in SanDiegoMap.Current.Buildings)
        {
            if (Math.Abs(b.X - car.X) > 40 * u + b.HalfW || Math.Abs(b.Y - car.Y) > 40 * u + b.HalfD) continue;
            var center = City.Ground(b.X, b.Y, b.BaseZ) + Vector3.Up * .2f;
            Vector3 Corner(int n) => center + new Vector3((n is 0 or 3 ? -1 : 1) * b.HalfW, 0,
                (n < 2 ? -1 : 1) * b.HalfD).Rotated(Vector3.Up, -b.Rot) / u;
            for (int i = 0; i < 4; i++)
            {
                var a = Corner(i); var end = Corner((i + 1) % 4);
                Line(a, end, Colors.Coral);
                Line(a, a + Vector3.Up * 2, Colors.Coral);
            }
        }
    }
}
