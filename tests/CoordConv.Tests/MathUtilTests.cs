using Xunit;

namespace CoordConv.Tests
{
    public class MathUtilTests
    {
        [Fact]
        public void 度分秒と度の相互変換()
        {
            double deg = MathUtil.DmsToDeg(36, 6, 13.58925);
            var dms = MathUtil.DegToDms(deg);
            Assert.False(dms.Negative);
            Assert.Equal(36, dms.Deg);
            Assert.Equal(6, dms.Min);
            Assert.Equal(13.58925, dms.Sec, 6);
        }

        [Fact]
        public void 度が0の負値を扱える()
        {
            Assert.Equal(-0.5, MathUtil.DmsToDeg(0, 30, 0, negative: true), 12);
            Assert.True(MathUtil.DegToDms(-0.5).Negative);
        }

        [Theory]
        [InlineData(190.0, -170.0)]
        [InlineData(-190.0, 170.0)]
        [InlineData(180.0, -180.0)]
        [InlineData(140.0, 140.0)]
        public void 経度の正規化(double input, double expected)
        {
            Assert.Equal(expected, MathUtil.NormalizeLongitude(input), 12);
        }
    }
}
