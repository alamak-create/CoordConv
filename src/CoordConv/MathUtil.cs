using System;

namespace CoordConv
{
    /// <summary>角度換算などの補助関数。</summary>
    public static class MathUtil
    {
        /// <summary>度→ラジアン係数</summary>
        public const double DegToRad = Math.PI / 180.0;

        /// <summary>ラジアン→度係数</summary>
        public const double RadToDeg = 180.0 / Math.PI;

        /// <summary>
        /// 度分秒→度。deg が負、または negative が true のとき負の値を返す
        /// （-0°30' のように度が0の負値は negative で指定する）。
        /// </summary>
        public static double DmsToDeg(int deg, int min, double sec, bool negative = false)
        {
            double v = Math.Abs(deg) + min / 60.0 + sec / 3600.0;
            return (deg < 0 || negative) ? -v : v;
        }

        /// <summary>度→度分秒。Deg・Min・Sec は非負で、符号は Negative で返す。</summary>
        public static (bool Negative, int Deg, int Min, double Sec) DegToDms(double degrees)
        {
            double a = Math.Abs(degrees);
            int d = (int)Math.Floor(a);
            double mf = (a - d) * 60.0;
            int m = (int)Math.Floor(mf);
            double s = (mf - m) * 60.0;
            return (degrees < 0, d, m, s);
        }

        /// <summary>経度を [-180, 180) に正規化する。</summary>
        public static double NormalizeLongitude(double lonDeg)
        {
            double v = (lonDeg + 180.0) % 360.0;
            if (v < 0) v += 360.0;
            return v - 180.0;
        }

        // netstandard2.0 には Math.Atanh がないため自前実装
        internal static double Atanh(double x) => 0.5 * Math.Log((1.0 + x) / (1.0 - x));
    }
}
