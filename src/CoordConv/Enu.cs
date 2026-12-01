using System;

namespace CoordConv
{
    /// <summary>
    /// ECEF と ENU の相互変換（一回だけ使う場合の簡易関数）。
    /// 同じ基準点で何度も変換するなら <see cref="EnuFrame"/> を使うと回転行列を使い回せる。
    /// </summary>
    public static class Enu
    {
        /// <summary>ECEF → ENU。</summary>
        /// <param name="ecef">変換する点</param>
        /// <param name="origin">ENU の基準点（緯度経度・楕円体高）</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static EnuCoordinate FromEcef(EcefCoordinate ecef, GeodeticCoordinate origin, Ellipsoid ellipsoid = null) =>
            new EnuFrame(origin, ellipsoid).FromEcef(ecef);

        /// <summary>ENU → ECEF。</summary>
        /// <param name="enu">変換する点</param>
        /// <param name="origin">ENU の基準点（緯度経度・楕円体高）</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static EcefCoordinate ToEcef(EnuCoordinate enu, GeodeticCoordinate origin, Ellipsoid ellipsoid = null) =>
            new EnuFrame(origin, ellipsoid).ToEcef(enu);

        /// <summary>緯度経度・楕円体高 → ENU（ECEF 経由）。</summary>
        /// <param name="target">変換する点</param>
        /// <param name="origin">ENU の基準点</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static EnuCoordinate FromGeodetic(GeodeticCoordinate target, GeodeticCoordinate origin, Ellipsoid ellipsoid = null) =>
            new EnuFrame(origin, ellipsoid).FromGeodetic(target);

        /// <summary>ENU → 緯度経度・楕円体高（ECEF 経由）。</summary>
        /// <param name="enu">変換する点</param>
        /// <param name="origin">ENU の基準点</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public static GeodeticCoordinate ToGeodetic(EnuCoordinate enu, GeodeticCoordinate origin, Ellipsoid ellipsoid = null) =>
            new EnuFrame(origin, ellipsoid).ToGeodetic(enu);
    }

    /// <summary>
    /// 基準点を固定した ENU 局所座標系。
    /// インスタンスは不変で、スレッドセーフ。
    ///
    /// 回転行列 R（ECEF差分 → ENU）：
    /// <code>
    ///   [ E ]   [ -sinλ        cosλ       0    ] [ dX ]
    ///   [ N ] = [ -sinφ·cosλ  -sinφ·sinλ  cosφ ] [ dY ]
    ///   [ U ]   [  cosφ·cosλ   cosφ·sinλ  sinφ ] [ dZ ]
    /// </code>
    /// 逆変換は転置 Rᵀ。
    /// </summary>
    public sealed class EnuFrame
    {
        /// <summary>基準点（緯度経度・楕円体高）</summary>
        public GeodeticCoordinate Origin { get; }

        /// <summary>基準点の ECEF 座標</summary>
        public EcefCoordinate OriginEcef { get; }

        /// <summary>楕円体</summary>
        public Ellipsoid Ellipsoid { get; }

        private readonly double _sinLat, _cosLat, _sinLon, _cosLon;

        /// <summary>基準点を指定して ENU 座標系を作る。</summary>
        /// <param name="origin">基準点（緯度経度・楕円体高）</param>
        /// <param name="ellipsoid">楕円体（既定 GRS80）</param>
        public EnuFrame(GeodeticCoordinate origin, Ellipsoid ellipsoid = null)
        {
            Ellipsoid = ellipsoid ?? Ellipsoid.GRS80;
            Origin = origin;
            OriginEcef = Ecef.FromGeodetic(origin, Ellipsoid);

            _sinLat = Math.Sin(origin.LatitudeRad);
            _cosLat = Math.Cos(origin.LatitudeRad);
            _sinLon = Math.Sin(origin.LongitudeRad);
            _cosLon = Math.Cos(origin.LongitudeRad);
        }

        /// <summary>基準点を ECEF で指定して ENU 座標系を作る。</summary>
        public static EnuFrame FromEcefOrigin(EcefCoordinate originEcef, Ellipsoid ellipsoid = null) =>
            new EnuFrame(Ecef.ToGeodetic(originEcef, ellipsoid), ellipsoid);

        // ------------------------------------------------------------
        // ECEF ⇔ ENU
        // ------------------------------------------------------------

        /// <summary>ECEF → ENU。</summary>
        public EnuCoordinate FromEcef(EcefCoordinate ecef) =>
            RotateToEnu(ecef.X - OriginEcef.X, ecef.Y - OriginEcef.Y, ecef.Z - OriginEcef.Z);

        /// <summary>ENU → ECEF。</summary>
        public EcefCoordinate ToEcef(EnuCoordinate enu)
        {
            var d = RotateToEcef(enu);
            return new EcefCoordinate(OriginEcef.X + d.X, OriginEcef.Y + d.Y, OriginEcef.Z + d.Z);
        }

        // ------------------------------------------------------------
        // 緯度経度 ⇔ ENU（ECEF 経由の便利関数）
        // ------------------------------------------------------------

        /// <summary>緯度経度・楕円体高 → ENU。</summary>
        public EnuCoordinate FromGeodetic(GeodeticCoordinate geodetic) =>
            FromEcef(Ecef.FromGeodetic(geodetic, Ellipsoid));

        /// <summary>ENU → 緯度経度・楕円体高。</summary>
        public GeodeticCoordinate ToGeodetic(EnuCoordinate enu) =>
            Ecef.ToGeodetic(ToEcef(enu), Ellipsoid);

        // ------------------------------------------------------------
        // ベクトルの回転のみ（速度・基線ベクトル用。原点の平行移動なし）
        // ------------------------------------------------------------

        /// <summary>ECEF のベクトル (dX, dY, dZ) を ENU 成分に回転する。</summary>
        public EnuCoordinate RotateToEnu(double dx, double dy, double dz) =>
            new EnuCoordinate(
                -_sinLon * dx + _cosLon * dy,
                -_sinLat * _cosLon * dx - _sinLat * _sinLon * dy + _cosLat * dz,
                _cosLat * _cosLon * dx + _cosLat * _sinLon * dy + _sinLat * dz);

        /// <summary>ENU 成分のベクトルを ECEF の (dX, dY, dZ) に回転する。</summary>
        public EcefCoordinate RotateToEcef(EnuCoordinate v) =>
            new EcefCoordinate(
                -_sinLon * v.E - _sinLat * _cosLon * v.N + _cosLat * _cosLon * v.U,
                _cosLon * v.E - _sinLat * _sinLon * v.N + _cosLat * _sinLon * v.U,
                _cosLat * v.N + _sinLat * v.U);
    }
}
