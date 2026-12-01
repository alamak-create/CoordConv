using System;
using System.Globalization;

namespace CoordConv
{
    /// <summary>
    /// 測地座標（緯度・経度・楕円体高）。角度は度、高さはメートル。
    /// </summary>
    public readonly struct GeodeticCoordinate : IEquatable<GeodeticCoordinate>
    {
        /// <summary>緯度 [度]（北が正）</summary>
        public double Latitude { get; }

        /// <summary>経度 [度]（東が正）</summary>
        public double Longitude { get; }

        /// <summary>楕円体高 [m]</summary>
        public double Height { get; }

        /// <summary>測地座標を作る。</summary>
        /// <param name="latitude">緯度 [度]</param>
        /// <param name="longitude">経度 [度]</param>
        /// <param name="height">楕円体高 [m]</param>
        public GeodeticCoordinate(double latitude, double longitude, double height = 0.0)
        {
            Latitude = latitude;
            Longitude = longitude;
            Height = height;
        }

        /// <summary>緯度 [rad]</summary>
        public double LatitudeRad => Latitude * MathUtil.DegToRad;

        /// <summary>経度 [rad]</summary>
        public double LongitudeRad => Longitude * MathUtil.DegToRad;

        /// <summary>ラジアンから作る。</summary>
        public static GeodeticCoordinate FromRadians(double latitudeRad, double longitudeRad, double height = 0.0) =>
            new GeodeticCoordinate(latitudeRad * MathUtil.RadToDeg, longitudeRad * MathUtil.RadToDeg, height);

        /// <summary>度分秒から作る。南緯・西経は度に負の値を与える。</summary>
        public static GeodeticCoordinate FromDms(int latDeg, int latMin, double latSec,
                                                 int lonDeg, int lonMin, double lonSec, double height = 0.0) =>
            new GeodeticCoordinate(MathUtil.DmsToDeg(latDeg, latMin, latSec),
                                   MathUtil.DmsToDeg(lonDeg, lonMin, lonSec), height);

        /// <summary>
        /// 標高とジオイド高から作る（楕円体高 = 標高 + ジオイド高）。
        /// 本ライブラリの高さは全て楕円体高なので、標高しか分からないときに使う。
        /// ジオイド高は国土地理院「ジオイド高計算」等で求める。
        /// </summary>
        public static GeodeticCoordinate FromOrthometricHeight(double latitude, double longitude,
                                                               double orthometricHeight, double geoidHeight) =>
            new GeodeticCoordinate(latitude, longitude, orthometricHeight + geoidHeight);

        /// <summary>高さだけ差し替えたコピーを返す。</summary>
        public GeodeticCoordinate WithHeight(double height) => new GeodeticCoordinate(Latitude, Longitude, height);

        // ------------------------------------------------------------
        // 変換（各変換クラスへの近道）
        // ------------------------------------------------------------

        /// <summary>ECEF に変換する。<see cref="Ecef.FromGeodetic(GeodeticCoordinate, Ellipsoid)"/> と同じ。</summary>
        public EcefCoordinate ToEcef(Ellipsoid ellipsoid = null) => Ecef.FromGeodetic(this, ellipsoid);

        /// <summary>平面直角座標に変換する。<see cref="JapanPlaneRectangular.ToPlane(GeodeticCoordinate, int, Ellipsoid)"/> と同じ。</summary>
        public PlaneCoordinate ToPlane(int zone, Ellipsoid ellipsoid = null) => JapanPlaneRectangular.ToPlane(this, zone, ellipsoid);

        /// <summary>指定した ENU 座標系での座標に変換する。</summary>
        public EnuCoordinate ToEnu(EnuFrame frame) =>
            (frame ?? throw new ArgumentNullException(nameof(frame))).FromGeodetic(this);

        /// <summary>分解（タプル受け取り用）</summary>
        public void Deconstruct(out double latitude, out double longitude, out double height)
        {
            latitude = Latitude;
            longitude = Longitude;
            height = Height;
        }

        /// <inheritdoc/>
        public bool Equals(GeodeticCoordinate other) =>
            Latitude.Equals(other.Latitude) && Longitude.Equals(other.Longitude) && Height.Equals(other.Height);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is GeodeticCoordinate other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                int h = Latitude.GetHashCode();
                h = h * 397 ^ Longitude.GetHashCode();
                return h * 397 ^ Height.GetHashCode();
            }
        }

        /// <summary>等値比較</summary>
        public static bool operator ==(GeodeticCoordinate l, GeodeticCoordinate r) => l.Equals(r);

        /// <summary>非等値比較</summary>
        public static bool operator !=(GeodeticCoordinate l, GeodeticCoordinate r) => !l.Equals(r);

        /// <inheritdoc/>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "(Lat={0:F9}, Lon={1:F9}, H={2:F4})", Latitude, Longitude, Height);
    }
}
