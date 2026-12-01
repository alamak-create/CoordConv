using System;

namespace CoordConv
{
    /// <summary>
    /// 日本の平面直角座標系（I～XIX系）。
    /// 各系の <see cref="TransverseMercator"/> を提供する。
    /// どの系を使うかは都道府県・地域で決まっており（平成14年国土交通省告示第9号）、
    /// 緯度経度からは一意に決まらないため、系番号は呼び出し側で指定する。
    /// </summary>
    public static class JapanPlaneRectangular
    {
        /// <summary>縮尺係数 m0</summary>
        public const double ScaleFactor = 0.9999;

        /// <summary>系の数</summary>
        public const int ZoneCount = 19;

        /// <summary>各系の原点（緯度, 経度）[度]。インデックス = 系番号 - 1。</summary>
        private static readonly double[,] OriginTable =
        {
            { 33.0, 129.0 + 30.0 / 60.0 },  // I
            { 33.0, 131.0 },                // II
            { 36.0, 132.0 + 10.0 / 60.0 },  // III
            { 33.0, 133.0 + 30.0 / 60.0 },  // IV
            { 36.0, 134.0 + 20.0 / 60.0 },  // V
            { 36.0, 136.0 },                // VI
            { 36.0, 137.0 + 10.0 / 60.0 },  // VII
            { 36.0, 138.0 + 30.0 / 60.0 },  // VIII
            { 36.0, 139.0 + 50.0 / 60.0 },  // IX
            { 40.0, 140.0 + 50.0 / 60.0 },  // X
            { 44.0, 140.0 + 15.0 / 60.0 },  // XI
            { 44.0, 142.0 + 15.0 / 60.0 },  // XII
            { 44.0, 144.0 + 15.0 / 60.0 },  // XIII
            { 26.0, 142.0 },                // XIV
            { 26.0, 127.0 + 30.0 / 60.0 },  // XV
            { 26.0, 124.0 },                // XVI
            { 26.0, 131.0 },                // XVII
            { 20.0, 136.0 },                // XVIII
            { 26.0, 154.0 },                // XIX
        };

        // GRS80 の投影は使い回す（TransverseMercator は不変なので共有して安全）
        private static readonly TransverseMercator[] Grs80Projections = CreateAll(Ellipsoid.GRS80);

        private static TransverseMercator[] CreateAll(Ellipsoid ell)
        {
            var arr = new TransverseMercator[ZoneCount];
            for (int i = 0; i < ZoneCount; i++)
                arr[i] = new TransverseMercator(ell, OriginTable[i, 0], OriginTable[i, 1], ScaleFactor);
            return arr;
        }

        /// <summary>系の原点の緯度経度を返す。</summary>
        /// <param name="zone">系番号（1～19）</param>
        public static GeodeticCoordinate GetOrigin(int zone)
        {
            ValidateZone(zone);
            return new GeodeticCoordinate(OriginTable[zone - 1, 0], OriginTable[zone - 1, 1]);
        }

        /// <summary>系の投影を返す。</summary>
        /// <param name="zone">系番号（1～19）</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）。旧日本測地系なら Bessel1841。</param>
        public static TransverseMercator GetProjection(int zone, Ellipsoid ellipsoid = null)
        {
            ValidateZone(zone);
            if (ellipsoid == null || ellipsoid.Equals(Ellipsoid.GRS80))
                return Grs80Projections[zone - 1];
            return new TransverseMercator(ellipsoid, OriginTable[zone - 1, 0], OriginTable[zone - 1, 1], ScaleFactor);
        }

        /// <summary>緯度経度 → 平面直角座標。</summary>
        public static PlaneCoordinate ToPlane(GeodeticCoordinate geodetic, int zone, Ellipsoid ellipsoid = null) =>
            GetProjection(zone, ellipsoid).Forward(geodetic);

        /// <summary>緯度経度 [度] → 平面直角座標。</summary>
        public static PlaneCoordinate ToPlane(double latitude, double longitude, int zone, Ellipsoid ellipsoid = null) =>
            GetProjection(zone, ellipsoid).Forward(latitude, longitude);

        /// <summary>平面直角座標 → 緯度経度。</summary>
        /// <param name="plane">平面直角座標</param>
        /// <param name="zone">系番号（1～19）</param>
        /// <param name="height">結果に入れる楕円体高 [m]（投影には影響しない。ECEF/ENU へ続けて変換するとき用）</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static GeodeticCoordinate ToGeodetic(PlaneCoordinate plane, int zone, double height = 0.0, Ellipsoid ellipsoid = null) =>
            GetProjection(zone, ellipsoid).Inverse(plane, height);

        /// <summary>平面直角座標 (X北, Y東) [m] → 緯度経度。</summary>
        public static GeodeticCoordinate ToGeodetic(double x, double y, int zone, double height = 0.0, Ellipsoid ellipsoid = null) =>
            GetProjection(zone, ellipsoid).Inverse(x, y, height);

        private static void ValidateZone(int zone)
        {
            if (zone < 1 || zone > ZoneCount)
                throw new ArgumentOutOfRangeException(nameof(zone), zone, "系番号は1～19です。");
        }
    }
}
