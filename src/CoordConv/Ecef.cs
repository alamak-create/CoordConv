using System;

namespace CoordConv
{
    /// <summary>
    /// 緯度経度（楕円体高つき）と ECEF の相互変換。
    /// </summary>
    public static class Ecef
    {
        private const int MaxIterations = 10;

        // ------------------------------------------------------------
        // 緯度経度 → ECEF
        // ------------------------------------------------------------

        /// <summary>緯度経度・楕円体高 → ECEF。</summary>
        /// <param name="geodetic">緯度経度・楕円体高</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）。GPS の値をそのまま扱うなら WGS84。</param>
        public static EcefCoordinate FromGeodetic(GeodeticCoordinate geodetic, Ellipsoid ellipsoid = null) =>
            FromGeodetic(geodetic.Latitude, geodetic.Longitude, geodetic.Height, ellipsoid);

        /// <summary>緯度 [度]・経度 [度]・楕円体高 [m] → ECEF。</summary>
        public static EcefCoordinate FromGeodetic(double latitude, double longitude, double height,
                                                  Ellipsoid ellipsoid = null)
        {
            if (latitude < -90 || latitude > 90 || double.IsNaN(latitude))
                throw new ArgumentOutOfRangeException(nameof(latitude), "緯度は-90～90度です。");
            var ell = ellipsoid ?? Ellipsoid.GRS80;

            double phi = latitude * MathUtil.DegToRad;
            double lam = longitude * MathUtil.DegToRad;
            double sinPhi = Math.Sin(phi), cosPhi = Math.Cos(phi);
            double n = ell.A / Math.Sqrt(1.0 - ell.E2 * sinPhi * sinPhi);  // 卯酉線曲率半径

            double r = (n + height) * cosPhi;
            return new EcefCoordinate(r * Math.Cos(lam),
                                      r * Math.Sin(lam),
                                      (n * (1.0 - ell.E2) + height) * sinPhi);
        }

        // ------------------------------------------------------------
        // ECEF → 緯度経度
        // ------------------------------------------------------------

        /// <summary>
        /// ECEF → 緯度経度・楕円体高。
        /// Bowring の初期値から反復（通常2回で 1e-12 度未満に収束）。地球中心付近を除き全域で有効。
        /// </summary>
        /// <param name="ecef">ECEF座標</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static GeodeticCoordinate ToGeodetic(EcefCoordinate ecef, Ellipsoid ellipsoid = null) =>
            ToGeodetic(ecef.X, ecef.Y, ecef.Z, ellipsoid);

        /// <summary>ECEF (X, Y, Z) [m] → 緯度経度・楕円体高。</summary>
        public static GeodeticCoordinate ToGeodetic(double x, double y, double z, Ellipsoid ellipsoid = null)
        {
            var ell = ellipsoid ?? Ellipsoid.GRS80;
            double a = ell.A, b = ell.B, e2 = ell.E2, ep2 = ell.Ep2;

            double p = Math.Sqrt(x * x + y * y);
            double lam = Math.Atan2(y, x);

            double phi;
            if (p == 0.0)
            {
                // Z軸上（極）。経度は不定なので 0 とする。
                phi = z >= 0 ? Math.PI / 2 : -Math.PI / 2;
                return GeodeticCoordinate.FromRadians(phi, 0.0, Math.Abs(z) - b);
            }

            // 化成緯度 β を介した Bowring の反復
            double beta = Math.Atan2(a * z, b * p);
            phi = 0.0;
            for (int i = 0; i < MaxIterations; i++)
            {
                double sb = Math.Sin(beta), cb = Math.Cos(beta);
                double newPhi = Math.Atan2(z + ep2 * b * sb * sb * sb, p - e2 * a * cb * cb * cb);
                double newBeta = Math.Atan2(b * Math.Sin(newPhi), a * Math.Cos(newPhi));
                bool converged = Math.Abs(newPhi - phi) < 1e-15;
                phi = newPhi;
                beta = newBeta;
                if (converged) break;
            }

            // 楕円体高：極付近でも数値的に安定な形
            double sinPhi = Math.Sin(phi), cosPhi = Math.Cos(phi);
            double h = p * cosPhi + z * sinPhi - a * Math.Sqrt(1.0 - e2 * sinPhi * sinPhi);

            return GeodeticCoordinate.FromRadians(phi, lam, h);
        }
    }
}
