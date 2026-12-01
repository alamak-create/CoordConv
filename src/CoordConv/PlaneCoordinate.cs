using System;
using System.Globalization;

namespace CoordConv
{
    /// <summary>
    /// 投影後の平面座標 [m]。
    /// 日本の平面直角座標系の慣例に合わせ、X = 北向き（Northing）、Y = 東向き（Easting）。
    /// 数学座標の x, y とは逆なので注意。
    /// </summary>
    public readonly struct PlaneCoordinate : IEquatable<PlaneCoordinate>
    {
        /// <summary>X座標＝北向き [m]</summary>
        public double X { get; }

        /// <summary>Y座標＝東向き [m]</summary>
        public double Y { get; }

        /// <summary>北距（= X）[m]</summary>
        public double Northing => X;

        /// <summary>東距（= Y）[m]</summary>
        public double Easting => Y;

        /// <summary>平面座標を作る。</summary>
        /// <param name="x">X＝北向き [m]</param>
        /// <param name="y">Y＝東向き [m]</param>
        public PlaneCoordinate(double x, double y)
        {
            X = x;
            Y = y;
        }

        /// <summary>緯度経度に変換する。<see cref="JapanPlaneRectangular.ToGeodetic(PlaneCoordinate, int, double, Ellipsoid)"/> と同じ。</summary>
        /// <param name="zone">系番号（1～19）</param>
        /// <param name="height">結果に入れる楕円体高 [m]</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public GeodeticCoordinate ToGeodetic(int zone, double height = 0.0, Ellipsoid ellipsoid = null) =>
            JapanPlaneRectangular.ToGeodetic(this, zone, height, ellipsoid);

        /// <summary>分解（タプル受け取り用）</summary>
        public void Deconstruct(out double x, out double y)
        {
            x = X;
            y = Y;
        }

        /// <inheritdoc/>
        public bool Equals(PlaneCoordinate other) => X.Equals(other.X) && Y.Equals(other.Y);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is PlaneCoordinate other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => unchecked(X.GetHashCode() * 397 ^ Y.GetHashCode());

        /// <summary>等値比較</summary>
        public static bool operator ==(PlaneCoordinate l, PlaneCoordinate r) => l.Equals(r);

        /// <summary>非等値比較</summary>
        public static bool operator !=(PlaneCoordinate l, PlaneCoordinate r) => !l.Equals(r);

        /// <inheritdoc/>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "(X={0:F4}, Y={1:F4})", X, Y);
    }
}
