using System;
using System.Globalization;

namespace CoordConv
{
    /// <summary>
    /// 地心直交座標（ECEF: Earth-Centered, Earth-Fixed）[m]。
    /// 原点 = 楕円体中心、X軸 = 経度0°の赤道方向、Y軸 = 東経90°の赤道方向、Z軸 = 北極方向。
    /// </summary>
    public readonly struct EcefCoordinate : IEquatable<EcefCoordinate>
    {
        /// <summary>X [m]</summary>
        public double X { get; }

        /// <summary>Y [m]</summary>
        public double Y { get; }

        /// <summary>Z [m]</summary>
        public double Z { get; }

        /// <summary>ECEF座標を作る。</summary>
        public EcefCoordinate(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>原点からの距離 [m]</summary>
        public double Norm => Math.Sqrt(X * X + Y * Y + Z * Z);

        /// <summary>2点間の直線距離 [m]</summary>
        public static double Distance(EcefCoordinate a, EcefCoordinate b)
        {
            double dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>緯度経度・楕円体高に変換する。<see cref="Ecef.ToGeodetic(EcefCoordinate, Ellipsoid)"/> と同じ。</summary>
        public GeodeticCoordinate ToGeodetic(Ellipsoid ellipsoid = null) => Ecef.ToGeodetic(this, ellipsoid);

        /// <summary>指定した ENU 座標系での座標に変換する。</summary>
        public EnuCoordinate ToEnu(EnuFrame frame) =>
            (frame ?? throw new ArgumentNullException(nameof(frame))).FromEcef(this);

        /// <summary>分解（タプル受け取り用）</summary>
        public void Deconstruct(out double x, out double y, out double z)
        {
            x = X;
            y = Y;
            z = Z;
        }

        /// <inheritdoc/>
        public bool Equals(EcefCoordinate other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is EcefCoordinate other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                int h = X.GetHashCode();
                h = h * 397 ^ Y.GetHashCode();
                return h * 397 ^ Z.GetHashCode();
            }
        }

        /// <summary>等値比較</summary>
        public static bool operator ==(EcefCoordinate l, EcefCoordinate r) => l.Equals(r);

        /// <summary>非等値比較</summary>
        public static bool operator !=(EcefCoordinate l, EcefCoordinate r) => !l.Equals(r);

        /// <inheritdoc/>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "(X={0:F4}, Y={1:F4}, Z={2:F4})", X, Y, Z);
    }
}
