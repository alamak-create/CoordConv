using System;

namespace CoordConv
{
    /// <summary>
    /// 横メルカトル図法（ガウス・クリューゲル図法）による緯度経度⇔平面座標の変換。
    /// 算式は河瀬(2011)の n 展開（国土地理院採用）。原点から数百km以内でサブmm精度。
    /// 日本の平面直角座標系・UTM のどちらにも使える汎用クラス。
    /// インスタンスは不変で、スレッドセーフ。
    /// </summary>
    public sealed class TransverseMercator
    {
        /// <summary>楕円体</summary>
        public Ellipsoid Ellipsoid { get; }

        /// <summary>原点緯度 [度]</summary>
        public double OriginLatitude { get; }

        /// <summary>中央子午線（原点経度）[度]</summary>
        public double CentralMeridian { get; }

        /// <summary>中央子午線上の縮尺係数 m0</summary>
        public double ScaleFactor { get; }

        /// <summary>X（北向き）に加える偽北距 [m]</summary>
        public double FalseNorthing { get; }

        /// <summary>Y（東向き）に加える偽東距 [m]</summary>
        public double FalseEasting { get; }

        // 級数係数（楕円体と m0 で決まる）
        private readonly double _n;
        private readonly double _aBar;   // Ā = m0·a/(1+n)·A0
        private readonly double _sPhi0;  // S̄φ0 = 原点緯度までの子午線弧長 × m0
        private readonly double[] _alpha = new double[6];
        private readonly double[] _beta = new double[6];
        private readonly double[] _delta = new double[7];

        /// <summary>投影を定義する。</summary>
        /// <param name="ellipsoid">楕円体</param>
        /// <param name="originLatitude">原点緯度 [度]</param>
        /// <param name="centralMeridian">中央子午線 [度]</param>
        /// <param name="scaleFactor">縮尺係数 m0（平面直角座標系 0.9999、UTM 0.9996）</param>
        /// <param name="falseNorthing">偽北距 [m]</param>
        /// <param name="falseEasting">偽東距 [m]</param>
        public TransverseMercator(Ellipsoid ellipsoid, double originLatitude, double centralMeridian,
                                  double scaleFactor, double falseNorthing = 0.0, double falseEasting = 0.0)
        {
            Ellipsoid = ellipsoid ?? throw new ArgumentNullException(nameof(ellipsoid));
            if (originLatitude < -90 || originLatitude > 90)
                throw new ArgumentOutOfRangeException(nameof(originLatitude));
            if (!(scaleFactor > 0))
                throw new ArgumentOutOfRangeException(nameof(scaleFactor));

            OriginLatitude = originLatitude;
            CentralMeridian = centralMeridian;
            ScaleFactor = scaleFactor;
            FalseNorthing = falseNorthing;
            FalseEasting = falseEasting;

            double n = ellipsoid.N;
            double n2 = n * n, n3 = n2 * n, n4 = n3 * n, n5 = n4 * n, n6 = n5 * n;
            _n = n;

            // 子午線弧長の係数
            double a0 = 1.0 + n2 / 4.0 + n4 / 64.0;
            double[] aj =
            {
                0.0,
                -1.5 * (n - n3 / 8.0 - n5 / 64.0),
                15.0 / 16.0 * (n2 - n4 / 4.0),
                -35.0 / 48.0 * (n3 - 5.0 / 16.0 * n5),
                315.0 / 512.0 * n4,
                -693.0 / 1280.0 * n5,
            };

            double k = scaleFactor * ellipsoid.A / (1.0 + n);
            _aBar = k * a0;

            double phi0 = originLatitude * MathUtil.DegToRad;
            double s = a0 * phi0;
            for (int j = 1; j <= 5; j++) s += aj[j] * Math.Sin(2 * j * phi0);
            _sPhi0 = k * s;

            _alpha[1] = n / 2.0 - 2.0 / 3.0 * n2 + 5.0 / 16.0 * n3 + 41.0 / 180.0 * n4 - 127.0 / 288.0 * n5;
            _alpha[2] = 13.0 / 48.0 * n2 - 3.0 / 5.0 * n3 + 557.0 / 1440.0 * n4 + 281.0 / 630.0 * n5;
            _alpha[3] = 61.0 / 240.0 * n3 - 103.0 / 140.0 * n4 + 15061.0 / 26880.0 * n5;
            _alpha[4] = 49561.0 / 161280.0 * n4 - 179.0 / 168.0 * n5;
            _alpha[5] = 34729.0 / 80640.0 * n5;

            _beta[1] = n / 2.0 - 2.0 / 3.0 * n2 + 37.0 / 96.0 * n3 - 1.0 / 360.0 * n4 - 81.0 / 512.0 * n5;
            _beta[2] = 1.0 / 48.0 * n2 + 1.0 / 15.0 * n3 - 437.0 / 1440.0 * n4 + 46.0 / 105.0 * n5;
            _beta[3] = 17.0 / 480.0 * n3 - 37.0 / 840.0 * n4 - 209.0 / 4480.0 * n5;
            _beta[4] = 4397.0 / 161280.0 * n4 - 11.0 / 504.0 * n5;
            _beta[5] = 4583.0 / 161280.0 * n5;

            _delta[1] = 2.0 * n - 2.0 / 3.0 * n2 - 2.0 * n3 + 116.0 / 45.0 * n4 + 26.0 / 45.0 * n5 - 2854.0 / 675.0 * n6;
            _delta[2] = 7.0 / 3.0 * n2 - 8.0 / 5.0 * n3 - 227.0 / 45.0 * n4 + 2704.0 / 315.0 * n5 + 2323.0 / 945.0 * n6;
            _delta[3] = 56.0 / 15.0 * n3 - 136.0 / 35.0 * n4 - 1262.0 / 105.0 * n5 + 73814.0 / 2835.0 * n6;
            _delta[4] = 4279.0 / 630.0 * n4 - 332.0 / 35.0 * n5 - 399572.0 / 14175.0 * n6;
            _delta[5] = 4174.0 / 315.0 * n5 - 144838.0 / 6237.0 * n6;
            _delta[6] = 601676.0 / 22275.0 * n6;
        }

        /// <summary>
        /// UTM の投影を作る。
        /// </summary>
        /// <param name="zone">UTM ゾーン番号（1～60）。日本付近は 51～56。</param>
        /// <param name="northernHemisphere">北半球なら true（南半球は偽北距 10,000km）</param>
        /// <param name="ellipsoid">楕円体（既定 WGS84）</param>
        public static TransverseMercator Utm(int zone, bool northernHemisphere = true, Ellipsoid ellipsoid = null)
        {
            if (zone < 1 || zone > 60) throw new ArgumentOutOfRangeException(nameof(zone), "UTMゾーンは1～60です。");
            double cm = -183.0 + 6.0 * zone;
            return new TransverseMercator(ellipsoid ?? Ellipsoid.WGS84, 0.0, cm, 0.9996,
                                          northernHemisphere ? 0.0 : 10000000.0, 500000.0);
        }

        // ------------------------------------------------------------
        // 順変換：緯度経度 → 平面
        // ------------------------------------------------------------

        /// <summary>緯度経度 → 平面座標。高さは使わない。</summary>
        public PlaneCoordinate Forward(GeodeticCoordinate geodetic) => Forward(geodetic.Latitude, geodetic.Longitude);

        /// <summary>緯度経度 [度] → 平面座標。</summary>
        public PlaneCoordinate Forward(double latitude, double longitude)
        {
            ComputeXiEta(latitude, longitude, out double xi, out double eta, out _, out _);

            double sx = xi, sy = eta;
            for (int j = 1; j <= 5; j++)
            {
                double a = _alpha[j];
                sx += a * Math.Sin(2 * j * xi) * Math.Cosh(2 * j * eta);
                sy += a * Math.Cos(2 * j * xi) * Math.Sinh(2 * j * eta);
            }

            return new PlaneCoordinate(_aBar * sx - _sPhi0 + FalseNorthing,
                                       _aBar * sy + FalseEasting);
        }

        // ------------------------------------------------------------
        // 逆変換：平面 → 緯度経度
        // ------------------------------------------------------------

        /// <summary>平面座標 → 緯度経度。</summary>
        /// <param name="plane">平面座標</param>
        /// <param name="height">結果に入れる楕円体高 [m]（投影には影響しない）</param>
        public GeodeticCoordinate Inverse(PlaneCoordinate plane, double height = 0.0) =>
            Inverse(plane.X, plane.Y, height);

        /// <summary>平面座標 (X北, Y東) [m] → 緯度経度。</summary>
        public GeodeticCoordinate Inverse(double x, double y, double height = 0.0)
        {
            double xi = (x - FalseNorthing + _sPhi0) / _aBar;
            double eta = (y - FalseEasting) / _aBar;

            double xiP = xi, etaP = eta;
            for (int j = 1; j <= 5; j++)
            {
                double b = _beta[j];
                xiP -= b * Math.Sin(2 * j * xi) * Math.Cosh(2 * j * eta);
                etaP -= b * Math.Cos(2 * j * xi) * Math.Sinh(2 * j * eta);
            }

            double chi = Math.Asin(Math.Sin(xiP) / Math.Cosh(etaP));
            double phi = chi;
            for (int j = 1; j <= 6; j++) phi += _delta[j] * Math.Sin(2 * j * chi);

            double lam = CentralMeridian * MathUtil.DegToRad + Math.Atan2(Math.Sinh(etaP), Math.Cos(xiP));

            return new GeodeticCoordinate(phi * MathUtil.RadToDeg,
                                          MathUtil.NormalizeLongitude(lam * MathUtil.RadToDeg),
                                          height);
        }

        // ------------------------------------------------------------
        // 子午線収差角・縮尺係数
        // ------------------------------------------------------------

        /// <summary>
        /// 子午線収差角 γ [度]（国際的な定義：座標北から真北へ反時計回りの角）。
        /// 北半球では中央子午線より東で正。真北の方向は、座標北（X軸）から時計回りに -γ の向き。
        /// <para>
        /// 注意：国土地理院の計算サイト／API が「子午線収差角」(gridConv) として出す値は
        /// 符号が逆（東で負）。国土地理院と同じ値が欲しい場合は <see cref="TrueNorthAngle"/> を使う。
        /// </para>
        /// </summary>
        public double MeridianConvergence(double latitude, double longitude)
        {
            ComputeSigmaTau(latitude, longitude, out double sigma, out double tau,
                            out double t, out double tBar, out double dLam, out _);
            double tanL = Math.Tan(dLam);
            return Math.Atan2(tau * tBar + sigma * t * tanL, sigma * tBar - tau * t * tanL) * MathUtil.RadToDeg;
        }

        /// <summary>
        /// 真北方向角 [度]：座標北（X軸）から測った真北の方向（時計回りが正）＝ -<see cref="MeridianConvergence"/>。
        /// 国土地理院の計算サイト／API の「子午線収差角」(gridConv) と同じ符号・値。
        /// 方向角 T から方位角 A を求めるときは A = T - 真北方向角。
        /// </summary>
        public double TrueNorthAngle(double latitude, double longitude) => -MeridianConvergence(latitude, longitude);

        /// <summary>点の縮尺係数 m（平面上の距離 ÷ 楕円体上の距離）。</summary>
        public double PointScaleFactor(double latitude, double longitude)
        {
            ComputeSigmaTau(latitude, longitude, out double sigma, out double tau,
                            out double t, out _, out double dLam, out double phi);
            double c = Math.Cos(dLam);
            double r = (1.0 - _n) / (1.0 + _n) * Math.Tan(phi);
            return _aBar / Ellipsoid.A
                   * Math.Sqrt((sigma * sigma + tau * tau) / (t * t + c * c))
                   * Math.Sqrt(1.0 + r * r);
        }

        // ------------------------------------------------------------
        // 内部処理
        // ------------------------------------------------------------

        private void ComputeXiEta(double latitude, double longitude,
                                  out double xi, out double eta, out double t, out double tBar)
        {
            if (latitude < -90 || latitude > 90 || double.IsNaN(latitude))
                throw new ArgumentOutOfRangeException(nameof(latitude), "緯度は-90～90度です。");

            double phi = latitude * MathUtil.DegToRad;
            double dLam = MathUtil.NormalizeLongitude(longitude - CentralMeridian) * MathUtil.DegToRad;

            double sinPhi = Math.Sin(phi);
            double k = 2.0 * Math.Sqrt(_n) / (1.0 + _n);
            t = Math.Sinh(MathUtil.Atanh(sinPhi) - k * MathUtil.Atanh(k * sinPhi));
            tBar = Math.Sqrt(1.0 + t * t);

            xi = Math.Atan2(t, Math.Cos(dLam));
            eta = MathUtil.Atanh(Math.Sin(dLam) / tBar);
        }

        private void ComputeSigmaTau(double latitude, double longitude,
                                     out double sigma, out double tau,
                                     out double t, out double tBar, out double dLam, out double phi)
        {
            ComputeXiEta(latitude, longitude, out double xi, out double eta, out t, out tBar);
            phi = latitude * MathUtil.DegToRad;
            dLam = MathUtil.NormalizeLongitude(longitude - CentralMeridian) * MathUtil.DegToRad;

            sigma = 1.0;
            tau = 0.0;
            for (int j = 1; j <= 5; j++)
            {
                double a2j = 2 * j * _alpha[j];
                sigma += a2j * Math.Cos(2 * j * xi) * Math.Cosh(2 * j * eta);
                tau += a2j * Math.Sin(2 * j * xi) * Math.Sinh(2 * j * eta);
            }
        }
    }
}
