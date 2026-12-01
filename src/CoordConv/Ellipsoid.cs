using System;

namespace CoordConv
{
    /// <summary>
    /// 回転楕円体。全ての変換で共通に使う。
    /// </summary>
    public sealed class Ellipsoid : IEquatable<Ellipsoid>
    {
        /// <summary>名称</summary>
        public string Name { get; }

        /// <summary>長半径 a [m]</summary>
        public double A { get; }

        /// <summary>逆扁平率 1/f</summary>
        public double InverseFlattening { get; }

        /// <summary>扁平率 f</summary>
        public double F { get; }

        /// <summary>短半径 b = a(1 - f) [m]</summary>
        public double B { get; }

        /// <summary>第一離心率の二乗 e² = f(2 - f)</summary>
        public double E2 { get; }

        /// <summary>第二離心率の二乗 e'² = e² / (1 - e²)</summary>
        public double Ep2 { get; }

        /// <summary>第三扁平率 n = f / (2 - f)</summary>
        public double N { get; }

        /// <summary>楕円体を定義する。</summary>
        /// <param name="name">名称</param>
        /// <param name="a">長半径 [m]</param>
        /// <param name="inverseFlattening">逆扁平率 1/f</param>
        public Ellipsoid(string name, double a, double inverseFlattening)
        {
            if (!(a > 0)) throw new ArgumentOutOfRangeException(nameof(a), "長半径は正の値です。");
            if (!(inverseFlattening > 1)) throw new ArgumentOutOfRangeException(nameof(inverseFlattening), "逆扁平率は1より大きい値です。");

            Name = name ?? string.Empty;
            A = a;
            InverseFlattening = inverseFlattening;
            F = 1.0 / inverseFlattening;
            B = a * (1.0 - F);
            E2 = F * (2.0 - F);
            Ep2 = E2 / (1.0 - E2);
            N = F / (2.0 - F);
        }

        /// <summary>GRS80（JGD2000 / JGD2011 / JGD2024 で採用）</summary>
        public static readonly Ellipsoid GRS80 = new Ellipsoid("GRS80", 6378137.0, 298.257222101);

        /// <summary>WGS84（GPS）</summary>
        public static readonly Ellipsoid WGS84 = new Ellipsoid("WGS84", 6378137.0, 298.257223563);

        /// <summary>Bessel 1841（旧日本測地系 Tokyo Datum）</summary>
        public static readonly Ellipsoid Bessel1841 = new Ellipsoid("Bessel1841", 6377397.155, 299.152813);

        /// <summary>卯酉線曲率半径 N(φ) [m]</summary>
        /// <param name="latitudeRad">緯度 [rad]</param>
        public double PrimeVerticalRadius(double latitudeRad)
        {
            double s = Math.Sin(latitudeRad);
            return A / Math.Sqrt(1.0 - E2 * s * s);
        }

        /// <summary>子午線曲率半径 M(φ) [m]</summary>
        /// <param name="latitudeRad">緯度 [rad]</param>
        public double MeridianRadius(double latitudeRad)
        {
            double s = Math.Sin(latitudeRad);
            double w2 = 1.0 - E2 * s * s;
            return A * (1.0 - E2) / (w2 * Math.Sqrt(w2));
        }

        /// <inheritdoc/>
        public bool Equals(Ellipsoid other) =>
            other is object && A == other.A && InverseFlattening == other.InverseFlattening;

        /// <inheritdoc/>
        public override bool Equals(object obj) => Equals(obj as Ellipsoid);

        /// <inheritdoc/>
        public override int GetHashCode() => A.GetHashCode() * 397 ^ InverseFlattening.GetHashCode();

        /// <inheritdoc/>
        public override string ToString() => $"{Name} (a={A}, 1/f={InverseFlattening})";
    }
}
