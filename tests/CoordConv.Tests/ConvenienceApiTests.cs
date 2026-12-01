using System;
using Xunit;

namespace CoordConv.Tests
{
    public class ConvenienceApiTests
    {
        [Fact]
        public void 平面直角座標からENUまでメソッドチェーンで変換できる()
        {
            var origin = JapanPlaneRectangular.GetOrigin(9).WithHeight(50.0);
            var frame = new EnuFrame(origin);

            var g = new PlaneCoordinate(1000.0, 2000.0).ToGeodetic(zone: 9, height: 80.0);
            Assert.Equal(80.0, g.Height);

            EnuCoordinate enu = g.ToEcef().ToEnu(frame);
            Assert.Equal(enu, g.ToEnu(frame));
            Assert.InRange(enu.U - 30.0, -0.5, 0.0);   // 高さの差 30m − 地球の丸み（約0.4m）

            // 逆方向：ENU → 緯度経度 → 平面直角座標
            var back = enu.ToGeodetic(frame);
            var p = back.ToPlane(9);
            Assert.InRange(p.X - 1000.0, -1e-6, 1e-6);
            Assert.InRange(p.Y - 2000.0, -1e-6, 1e-6);
            Assert.InRange(back.Height - 80.0, -1e-6, 1e-6);
            Assert.InRange(EcefCoordinate.Distance(enu.ToEcef(frame), g.ToEcef()), 0, 1e-6);
        }

        [Fact]
        public void 静的関数とインスタンスメソッドの結果が同じ()
        {
            var g = new GeodeticCoordinate(35.6812, 139.7671, 40.0);
            Assert.Equal(Ecef.FromGeodetic(g), g.ToEcef());
            Assert.Equal(JapanPlaneRectangular.ToPlane(g, 9), g.ToPlane(9));

            var e = g.ToEcef(Ellipsoid.WGS84);
            Assert.Equal(Ecef.ToGeodetic(e, Ellipsoid.WGS84), e.ToGeodetic(Ellipsoid.WGS84));

            var origin = new GeodeticCoordinate(36.0, 140.0, 0.0);
            var enu = Enu.FromGeodetic(g, origin);
            var g2 = Enu.ToGeodetic(enu, origin);
            Assert.InRange(g2.Latitude - g.Latitude, -1e-11, 1e-11);
            Assert.InRange(g2.Height - g.Height, -1e-6, 1e-6);
        }

        [Fact]
        public void 標高とジオイド高から楕円体高を作れる()
        {
            var g = GeodeticCoordinate.FromOrthometricHeight(36.0, 140.0, 25.0, 40.0);
            Assert.Equal(65.0, g.Height);
        }

        [Fact]
        public void 真北方向角は子午線収差角の符号違いで東側で負()
        {
            var tm = JapanPlaneRectangular.GetProjection(9);
            double lon = tm.CentralMeridian + 0.5;
            Assert.True(tm.MeridianConvergence(36.0, lon) > 0);
            Assert.True(tm.TrueNorthAngle(36.0, lon) < 0);
            Assert.Equal(-tm.MeridianConvergence(36.0, lon), tm.TrueNorthAngle(36.0, lon));
        }

        [Fact]
        public void ENU座標系にnullを渡すと例外()
        {
            Assert.Throws<ArgumentNullException>(() => new GeodeticCoordinate(36, 140).ToEnu(null));
            Assert.Throws<ArgumentNullException>(() => new EcefCoordinate(1, 2, 3).ToEnu(null));
            Assert.Throws<ArgumentNullException>(() => new EnuCoordinate(1, 2, 3).ToEcef(null));
        }
    }
}
