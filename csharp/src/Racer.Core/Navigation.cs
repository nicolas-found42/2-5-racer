using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>Road-graph GPS routing through San Diego's real MC3 street network.</summary>
public static class Navigation
{
    public static List<Pt> Route(Car car, Place target)
    {
        var route = SanDiegoMap.Current.FindRoute(car.X, car.Y, target.X, target.Y);
        if (route.Count < 2) return [new Pt(car.X, car.Y), new Pt(target.X, target.Y)];
        return route;
    }
}
