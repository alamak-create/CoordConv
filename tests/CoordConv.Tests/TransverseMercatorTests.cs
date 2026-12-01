using System;
using Xunit;

namespace CoordConv.Tests
{
    public class TransverseMercatorTests
    {
        // 1mm
        private const double MmTol = 0.001;
        // 1e-9 度 ≒ 0.1mm
        private const double DegTol = 1e-9;

        [Fact]
        public void 原点は0_0になる()
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            var p = tm.Forward(36.0, 139.0 + 50.0 / 60.0);
            Assert.Equal(0.0, p.X, 6);
            Assert.Equal(0.0, p.Y, 6);
        }

        [Fact]
        public void 国土地理院の計算例と一致する_IX系()
        {
            // 36°06'13.58925", 140°05'16.27815" → X=11543.6883, Y=22916.2436（国土地理院の計算例）
            var g = GeodeticCoordinate.FromDms(36, 6, 13.58925, 140, 5, 16.27815);
            var p = JapanPlaneRectangular.ToPlane(g, 9);
            Assert.InRange(p.X - 11543.6883, -MmTol, MmTol);
            Assert.InRange(p.Y - 22916.2436, -MmTol, MmTol);
        }

        [Fact]
        public void UTM_独立な算式の値と一致する()
        {
            // 東京駅付近 / UTM 54N（Snyder の級数で計算した参照値。差は数mm以内の想定）
            var tm = TransverseMercator.Utm(54);
            var p = tm.Forward(35.6812, 139.7671);
            Assert.InRange(p.Northing - 3949290.0136, -0.01, 0.01);
            Assert.InRange(p.Easting - 388433.3746, -0.01, 0.01);
        }

        public static TheoryData<int> AllZones()
        {
            var d = new TheoryData<int>();
            for (int z = 1; z <= JapanPlaneRectangular.ZoneCount; z++) d.Add(z);
            return d;
        }

        [Theory]
        [MemberData(nameof(AllZones))]
        public void 全系で往復変換が一致する(int zone)
        {
            var o = JapanPlaneRectangular.GetOrigin(zone);
            var tm = JapanPlaneRectangular.GetProjection(zone);

            // 原点から ±1.5度 の格子
            for (double dLat = -1.5; dLat <= 1.5; dLat += 0.5)
            for (double dLon = -1.5; dLon <= 1.5; dLon += 0.5)
            {
                double lat = o.Latitude + dLat, lon = o.Longitude + dLon;
                var back = tm.Inverse(tm.Forward(lat, lon));
                Assert.InRange(back.Latitude - lat, -DegTol, DegTol);
                Assert.InRange(back.Longitude - lon, -DegTol, DegTol);
            }
        }

        [Fact]
        public void 逆変換で高さが引き継がれる()
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            var g = tm.Inverse(new PlaneCoordinate(1000, 2000), height: 45.6);
            Assert.Equal(45.6, g.Height);
        }

        [Fact]
        public void 中央子午線上では収差角0_縮尺係数はm0()
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            Assert.Equal(0.0, tm.MeridianConvergence(36.0, tm.CentralMeridian), 12);
            Assert.Equal(0.9999, tm.PointScaleFactor(36.0, tm.CentralMeridian), 12);
        }

        [Theory]
        [InlineData(36.1, 140.08)]
        [InlineData(37.0, 141.5)]
        [InlineData(34.0, 138.0)]
        public void 収差角と縮尺係数が数値微分と一致する(double lat, double lon)
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            const double d = 1e-6;
            var p0 = tm.Forward(lat, lon);
            var pN = tm.Forward(lat + d, lon);
            var pE = tm.Forward(lat, lon + d);

            // 真北方向（座標北から時計回り）= -γ
            double theta = Math.Atan2(pN.Y - p0.Y, pN.X - p0.X) * MathUtil.RadToDeg;
            Assert.InRange(tm.MeridianConvergence(lat, lon) + theta, -1e-6, 1e-6);

            // 東西方向の微小距離の比
            double phi = lat * MathUtil.DegToRad;
            double ds = Ellipsoid.GRS80.PrimeVerticalRadius(phi) * Math.Cos(phi) * d * MathUtil.DegToRad;
            double grid = Math.Sqrt(Math.Pow(pE.X - p0.X, 2) + Math.Pow(pE.Y - p0.Y, 2));
            Assert.InRange(tm.PointScaleFactor(lat, lon) - grid / ds, -1e-7, 1e-7);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(20)]
        public void 系番号が範囲外なら例外(int zone)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JapanPlaneRectangular.GetProjection(zone));
        }

        [Fact]
        public void 緯度が範囲外なら例外()
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            Assert.Throws<ArgumentOutOfRangeException>(() => tm.Forward(91.0, 140.0));
        }

        [Fact]
        public void 旧日本測地系の楕円体も使える()
        {
            var tm = JapanPlaneRectangular.GetProjection(9, Ellipsoid.Bessel1841);
            Assert.Same(Ellipsoid.Bessel1841, tm.Ellipsoid);
            var back = tm.Inverse(tm.Forward(36.1, 140.1));
            Assert.InRange(back.Latitude - 36.1, -DegTol, DegTol);
            Assert.InRange(back.Longitude - 140.1, -DegTol, DegTol);
        }
    }
}
