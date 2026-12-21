using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    // Only the back of the carrier follows the recess. Re-sampling the bumper
    // for each layer can pull the face and registration behind the frame.
    private sealed class PlateMount
    {
        private readonly Builder _builder;
        private readonly CarFit _fit;
        private readonly double _mid, _slope, _origin;
        public int Body => _builder.Skin;

        public PlateMount(Builder builder, CarFit fit, double halfWidth, double mid, double halfHeight)
        {
            _builder = builder;
            _fit = fit;
            _mid = mid;
            double c = fit.Yc;
            _slope = Clamp((RearSurf(fit, c, mid + halfHeight) - RearSurf(fit, c, mid - halfHeight)) / (2 * halfHeight), -.35, .35);
            _origin = RearSurf(fit, c, mid);
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    double dz = j * halfHeight / 2;
                    _origin = Math.Min(_origin, RearSurf(fit, c + i * halfWidth / 2, mid + dz) - _slope * dz);
                }
        }

        public void Layer(double left, double right, double lo, double hi, double proud, double thick, int rgb, int gloss, bool carrier = false)
        {
            double X(double z) => _origin + _slope * (z - _mid) - proud;
            double Back(double y, double z) => carrier ? Math.Max(X(z) + thick, RearSurf(_fit, y, z) + 1.2) : X(z) + thick;
            var rings = new List<V3[]>();
            int steps = carrier ? 6 : 1;
            for (int i = 0; i <= steps; i++)
            {
                double y = left + (right - left) * i / steps;
                rings.Add([new(X(lo), y, lo), new(Back(y, lo), y, lo), new(Back(y, hi), y, hi), new(X(hi), y, hi)]);
            }
            _builder.With(rgb, () => _builder.Loft(rings), gloss, 0);
        }
    }
}
