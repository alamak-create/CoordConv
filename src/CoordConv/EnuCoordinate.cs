using System;
using System.Globalization;

namespace CoordConv
{
    /// <summary>
    /// 局所直交座標（ENU: East-North-Up）[m]。
    /// 基準点の楕円体面の接平面上で、E = 東、N = 北、U = 楕円体法線方向の上。
    /// </summary>
    public readonly struct EnuCoordinate : IEquatable<EnuCoordinate>
    {
        /// <summary>東向き [m]</summary>
        public double E { get; }

        /// <summary>北向き [m]</summary>
        public double N { get; }

        /// <summary>上向き [m]</summary>
        public double U { get; }

        /// <summary>ENU座標を作る。</summary>
        public EnuCoordinate(double e, double n, double u)
        {
            E = e;
            N = n;
            U = u;
        }

        /// <summary>水平距離 √(E²+N²) [m]</summary>
        public double HorizontalDistance => Math.Sqrt(E * E + N * N);

        /// <summary>斜距離 √(E²+N²+U²) [m]</summary>
        public double SlantRange => Math.Sqrt(E * E + N * N + U * U);

        /// <summary>方位角 [度]。北=0、時計回り（東=90）で 0～360。</summary>
        public double Azimuth
        {
            get
            {
                double az = Math.Atan2(E, N) * MathUtil.RadToDeg;
                return az < 0 ? az + 360.0 : az;
            }
        }

        /// <summary>仰角 [度]。水平=0、天頂=90。</summary>
        public double Elevation => Math.Atan2(U, HorizontalDistance) * MathUtil.RadToDeg;

        /// <summary>方位角・仰角・斜距離から作る。</summary>
        /// <param name="azimuth">方位角 [度]（北=0、時計回り）</param>
        /// <param name="elevation">仰角 [度]</param>
        /// <param name="range">斜距離 [m]</param>
        public static EnuCoordinate FromAzimuthElevation(double azimuth, double elevation, double range)
        {
            double az = azimuth * MathUtil.DegToRad, el = elevation * MathUtil.DegToRad;
            double h = range * Math.Cos(el);
            return new EnuCoordinate(h * Math.Sin(az), h * Math.Cos(az), range * Math.Sin(el));
        }

        /// <summary>指定した ENU 座標系の座標として ECEF に変換する。</summary>
        public EcefCoordinate ToEcef(EnuFrame frame) =>
            (frame ?? throw new ArgumentNullException(nameof(frame))).ToEcef(this);

        /// <summary>指定した ENU 座標系の座標として緯度経度・楕円体高に変換する。</summary>
        public GeodeticCoordinate ToGeodetic(EnuFrame frame) =>
            (frame ?? throw new ArgumentNullException(nameof(frame))).ToGeodetic(this);

        /// <summary>分解（タプル受け取り用）</summary>
        public void Deconstruct(out double e, out double n, out double u)
        {
            e = E;
            n = N;
            u = U;
        }

        /// <inheritdoc/>
        public bool Equals(EnuCoordinate other) => E.Equals(other.E) && N.Equals(other.N) && U.Equals(other.U);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is EnuCoordinate other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                int h = E.GetHashCode();
                h = h * 397 ^ N.GetHashCode();
                return h * 397 ^ U.GetHashCode();
            }
        }

        /// <summary>等値比較</summary>
        public static bool operator ==(EnuCoordinate l, EnuCoordinate r) => l.Equals(r);

        /// <summary>非等値比較</summary>
        public static bool operator !=(EnuCoordinate l, EnuCoordinate r) => !l.Equals(r);

        /// <inheritdoc/>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "(E={0:F4}, N={1:F4}, U={2:F4})", E, N, U);
    }
}
