using System;
using Xunit;

namespace CoordConv.Tests
{
    public class EcefTests
    {
        private const double MmTol = 0.001;
        private const double DegTol = 1e-11;  // ≒ 1μm

        [Fact]
        public void 赤道と本初子午線の交点()
        {
            var p = Ecef.FromGeodetic(0.0, 0.0, 0.0);
            Assert.Equal(6378137.0, p.X, 6);
            Assert.Equal(0.0, p.Y, 6);
            Assert.Equal(0.0, p.Z, 6);
        }

        [Fact]
        public void 北極は短半径になる()
        {
            var p = Ecef.FromGeodetic(90.0, 123.0, 10.0);
            Assert.InRange(p.X, -1e-6, 1e-6);
            Assert.InRange(p.Y, -1e-6, 1e-6);
            Assert.Equal(Ellipsoid.GRS80.B + 10.0, p.Z, 6);

            var g = Ecef.ToGeodetic(new EcefCoordinate(0, 0, -(Ellipsoid.GRS80.B + 5.0)));
            Assert.Equal(-90.0, g.Latitude, 12);
            Assert.Equal(5.0, g.Height, 6);
        }

        [Fact]
        public void 東経90度の赤道上はY軸上()
        {
            var p = Ecef.FromGeodetic(0.0, 90.0, 100.0, Ellipsoid.WGS84);
            Assert.InRange(p.X, -1e-6, 1e-6);
            Assert.Equal(6378237.0, p.Y, 6);
        }

        [Theory]
        [InlineData(36.103774791666, 140.087855041666, 0.0)]
        [InlineData(35.6812, 139.7671, 40.0)]
        [InlineData(-33.8688, 151.2093, -30.0)]
        [InlineData(89.9999, -45.0, 1000.0)]
        [InlineData(-89.99999, 10.0, 0.0)]
        [InlineData(0.0, -179.9, 0.0)]
        [InlineData(45.0, 45.0, 35786000.0)]   // 静止軌道高度
        [InlineData(20.0, 136.0, -5000.0)]
        public void 往復変換が一致する(double lat, double lon, double h)
        {
            foreach (var ell in new[] { Ellipsoid.GRS80, Ellipsoid.WGS84, Ellipsoid.Bessel1841 })
            {
                var g = Ecef.ToGeodetic(Ecef.FromGeodetic(lat, lon, h, ell), ell);
                Assert.InRange(g.Latitude - lat, -DegTol, DegTol);
                Assert.InRange(g.Longitude - lon, -DegTol, DegTol);
                Assert.InRange(g.Height - h, -MmTol, MmTol);
            }
        }

        [Fact]
        public void 全球格子で往復変換が一致する()
        {
            for (double lat = -90; lat <= 90; lat += 7.5)
            for (double lon = -180; lon < 180; lon += 15)
            {
                var g = Ecef.ToGeodetic(Ecef.FromGeodetic(lat, lon, 123.456));
                Assert.InRange(g.Latitude - lat, -DegTol, DegTol);
                if (Math.Abs(lat) < 90)
                    Assert.InRange(MathUtil.NormalizeLongitude(g.Longitude - lon), -DegTol, DegTol);
                Assert.InRange(g.Height - 123.456, -1e-6, 1e-6);
            }
        }

        [Fact]
        public void 楕円体高は法線方向の距離()
        {
            // 同じ緯度経度で高さだけ変えると、ECEF上の距離＝高さの差
            var a = Ecef.FromGeodetic(36.0, 140.0, 0.0);
            var b = Ecef.FromGeodetic(36.0, 140.0, 1000.0);
            Assert.Equal(1000.0, EcefCoordinate.Distance(a, b), 6);
        }

        [Fact]
        public void 緯度が範囲外なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Ecef.FromGeodetic(90.1, 0, 0));
        }
    }

    public class EnuTests
    {
        private static readonly GeodeticCoordinate Tsukuba = new GeodeticCoordinate(36.1037748, 140.0878550, 70.0);

        [Fact]
        public void 基準点は0_0_0()
        {
            var frame = new EnuFrame(Tsukuba);
            var enu = frame.FromEcef(frame.OriginEcef);
            Assert.Equal(0.0, enu.E, 9);
            Assert.Equal(0.0, enu.N, 9);
            Assert.Equal(0.0, enu.U, 9);
        }

        [Fact]
        public void 真上の点はUのみ()
        {
            var up = new GeodeticCoordinate(Tsukuba.Latitude, Tsukuba.Longitude, Tsukuba.Height + 500.0);
            var enu = new EnuFrame(Tsukuba).FromGeodetic(up);
            Assert.InRange(enu.E, -1e-6, 1e-6);
            Assert.InRange(enu.N, -1e-6, 1e-6);
            Assert.Equal(500.0, enu.U, 6);
            Assert.Equal(90.0, enu.Elevation, 9);
        }

        [Fact]
        public void 北と東の向きが正しい()
        {
            var frame = new EnuFrame(Tsukuba);
            const double d = 1e-5; // 度（約1m）
            double phi = Tsukuba.LatitudeRad;
            var ell = Ellipsoid.GRS80;

            var n = frame.FromGeodetic(new GeodeticCoordinate(Tsukuba.Latitude + d, Tsukuba.Longitude, Tsukuba.Height));
            double expectedN = (ell.MeridianRadius(phi) + Tsukuba.Height) * d * MathUtil.DegToRad;
            Assert.InRange(n.N - expectedN, -1e-6, 1e-6);
            Assert.InRange(n.E, -1e-9, 1e-9);
            Assert.InRange(MathUtil.NormalizeLongitude(n.Azimuth), -1e-6, 1e-6); // 359.999... も北

            var e = frame.FromGeodetic(new GeodeticCoordinate(Tsukuba.Latitude, Tsukuba.Longitude + d, Tsukuba.Height));
            double expectedE = (ell.PrimeVerticalRadius(phi) + Tsukuba.Height) * Math.Cos(phi) * d * MathUtil.DegToRad;
            Assert.InRange(e.E - expectedE, -1e-6, 1e-6);
            Assert.Equal(90.0, e.Azimuth, 4);
        }

        [Fact]
        public void 遠くの同じ高さの点は地球の丸みで下がる()
        {
            // 北へ約10km：U ≒ -d²/(2R) ≒ -7.8m
            var frame = new EnuFrame(Tsukuba);
            var p = frame.FromGeodetic(new GeodeticCoordinate(Tsukuba.Latitude + 0.09, Tsukuba.Longitude, Tsukuba.Height));
            double r = Math.Sqrt(Ellipsoid.GRS80.MeridianRadius(Tsukuba.LatitudeRad)
                                 * Ellipsoid.GRS80.PrimeVerticalRadius(Tsukuba.LatitudeRad));
            Assert.InRange(p.U - (-p.N * p.N / (2 * r)), -0.05, 0.05);
        }

        [Fact]
        public void 往復変換が一致する()
        {
            var frame = new EnuFrame(Tsukuba);
            var rnd = new Random(1);
            for (int i = 0; i < 1000; i++)
            {
                var enu = new EnuCoordinate((rnd.NextDouble() - 0.5) * 2e5,
                                            (rnd.NextDouble() - 0.5) * 2e5,
                                            (rnd.NextDouble() - 0.5) * 2e4);
                var back = frame.FromEcef(frame.ToEcef(enu));
                Assert.InRange(back.E - enu.E, -1e-6, 1e-6);
                Assert.InRange(back.N - enu.N, -1e-6, 1e-6);
                Assert.InRange(back.U - enu.U, -1e-6, 1e-6);

                var g = frame.ToGeodetic(enu);
                var back2 = frame.FromGeodetic(g);
                Assert.InRange(back2.SlantRange - enu.SlantRange, -1e-6, 1e-6);
            }
        }

        [Fact]
        public void 回転で距離が保存される()
        {
            var frame = new EnuFrame(new GeodeticCoordinate(-40.0, -70.0, 0.0), Ellipsoid.WGS84);
            var v = frame.RotateToEnu(1234.5, -678.9, 4321.0);
            double norm = Math.Sqrt(1234.5 * 1234.5 + 678.9 * 678.9 + 4321.0 * 4321.0);
            Assert.Equal(norm, v.SlantRange, 9);
        }

        [Fact]
        public void 簡易関数とEnuFrameが一致する()
        {
            var target = Ecef.FromGeodetic(35.6812, 139.7671, 40.0);
            var a = Enu.FromEcef(target, Tsukuba);
            var b = new EnuFrame(Tsukuba).FromEcef(target);
            Assert.Equal(b, a);

            var c = Enu.ToEcef(a, Tsukuba);
            Assert.InRange(EcefCoordinate.Distance(c, target), 0, 1e-6);
        }

        [Fact]
        public void 方位角仰角から作れる()
        {
            var v = EnuCoordinate.FromAzimuthElevation(225.0, 30.0, 1000.0);
            Assert.Equal(225.0, v.Azimuth, 9);
            Assert.Equal(30.0, v.Elevation, 9);
            Assert.Equal(1000.0, v.SlantRange, 9);
        }

        [Fact]
        public void 平面直角座標から緯度経度_ECEF_ENUまで通しで使える()
        {
            // 平面直角座標(IX系) → 緯度経度 → ENU（基準点：IX系原点）
            var g = JapanPlaneRectangular.ToGeodetic(1000.0, 2000.0, 9);
            var origin = JapanPlaneRectangular.GetOrigin(9);
            var enu = new EnuFrame(origin).FromGeodetic(g);
            // 原点付近では N≒X/m0, E≒Y/m0 （子午線収差・縮尺差で1m未満のずれ）
            Assert.InRange(enu.N - 1000.0 / 0.9999, -1.0, 1.0);
            Assert.InRange(enu.E - 2000.0 / 0.9999, -1.0, 1.0);
        }
    }
}
