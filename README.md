# CoordConv

平面直角座標系・緯度経度・ECEF・ENU の座標変換ライブラリ（C# / netstandard2.0）。

## 構成

```
CoordConv.sln
src/CoordConv/            ライブラリ本体
docs/formulas.md          算式（数式）の説明
tests/CoordConv.Tests/    単体テスト（xUnit）
```

## 実装状況

- [x] ① 平面直角座標系 ⇔ 緯度経度（`TransverseMercator`, `JapanPlaneRectangular`）
- [x] ② 緯度経度 ⇔ ECEF（`Ecef`）
- [x] ③ ECEF ⇔ ENU（`Enu`, `EnuFrame`）

## 使い方

```csharp
using CoordConv;

// 緯度経度 → 平面直角座標（IX系）
PlaneCoordinate p = JapanPlaneRectangular.ToPlane(36.1037748, 140.0878550, zone: 9);
// p.X = 北向き [m], p.Y = 東向き [m]

// 平面直角座標 → 緯度経度
GeodeticCoordinate g = JapanPlaneRectangular.ToGeodetic(p, zone: 9);

// 投影オブジェクトを直接使う（収差角・縮尺係数も取れる）
TransverseMercator tm = JapanPlaneRectangular.GetProjection(9);
double t     = tm.TrueNorthAngle(36.1, 140.1);       // 真北方向角 [度]（国土地理院の「子午線収差角」と同じ符号）
double gamma = tm.MeridianConvergence(36.1, 140.1);  // 子午線収差角 [度]（国際的な符号：東で正。上の符号違い）
double m     = tm.PointScaleFactor(36.1, 140.1);

// UTM
TransverseMercator utm = TransverseMercator.Utm(54);

// 緯度経度・楕円体高 → ECEF（楕円体の既定は GRS80）
EcefCoordinate e = Ecef.FromGeodetic(36.1037748, 140.0878550, 70.0);

// ECEF → 緯度経度・楕円体高
GeodeticCoordinate g2 = Ecef.ToGeodetic(e);

// ECEF ⇔ ENU（基準点を指定）
var origin = new GeodeticCoordinate(36.10, 140.08, 50.0);
EnuCoordinate enu = Enu.FromEcef(e, origin);
EcefCoordinate e2 = Enu.ToEcef(enu, origin);

// 同じ基準点で何度も変換するなら EnuFrame を使い回す
var frame = new EnuFrame(origin);
EnuCoordinate v = frame.FromEcef(e);
double az = v.Azimuth, el = v.Elevation, r = v.SlantRange;  // 方位角[度]・仰角[度]・斜距離[m]
GeodeticCoordinate g3 = frame.ToGeodetic(v);                 // ENU → 緯度経度（ECEF経由）
```

### メソッドチェーン

各座標型に変換メソッドがあるので、平面直角座標 → 緯度経度 → ECEF → ENU を続けて書ける。

```csharp
var frame = new EnuFrame(JapanPlaneRectangular.GetOrigin(9).WithHeight(50.0));

EnuCoordinate enu = new PlaneCoordinate(1000.0, 2000.0)
    .ToGeodetic(zone: 9, height: 80.0)   // 平面直角座標 → 緯度経度（楕円体高を付与）
    .ToEcef()                            // → ECEF
    .ToEnu(frame);                       // → ENU

PlaneCoordinate back = enu.ToGeodetic(frame).ToPlane(9);
```

### 高さについて

高さは全て**楕円体高**。標高（海抜）しか分からない場合は ジオイド高 を足す：

```csharp
var g = GeodeticCoordinate.FromOrthometricHeight(lat, lon, orthometricHeight: 25.0, geoidHeight: 40.0);
```

### 楕円体

既定は GRS80（JGD2011 / JGD2024）。`Ellipsoid.WGS84`・`Ellipsoid.Bessel1841`（旧日本測地系）も各関数の `ellipsoid` 引数で指定できる。
GRS80 と WGS84 の差は ECEF・緯度経度で 0.1mm 未満。

## ビルドとテスト

```
dotnet test
```

テストプロジェクトの TargetFramework は net8.0。インストール済み SDK に合わせて変更する。

## 国土地理院の計算との一致

`tests/CoordConv.Tests/GsiReferenceTests.cs` で、国土地理院「測量計算サイト」API の出力（2026-12-01 取得、81件）と比較している。
差はすべて国土地理院側の出力の丸め幅以内。

| 変換 | 国土地理院 API | 点数 | 最大差 | 国土地理院の出力単位 |
|---|---|---|---|---|
| 緯度経度 → 平面直角座標 X, Y | bl2xy（全19系） | 38 | 0.03～0.05 mm ※ | 0.1 mm |
| 　〃 真北方向角（子午線収差角） | bl2xy | 38 | 0.0044″ | 0.01″ |
| 　〃 縮尺係数 | bl2xy | 38 | 5.0e-9 | 1e-8 |
| 平面直角座標 → 緯度経度 | xy2bl（全19系） | 19 | 5.8e-9° | 1e-8° |
| 緯度経度 → ECEF | trans（cnv_type=0） | 10 | 0.47 mm | 1 mm |
| ECEF → 緯度経度・楕円体高 | trans（cnv_type=1） | 8 | 5.6e-9°, 0.49 mm | 1e-8°, 1 mm |
| ENU の距離・方位角 | bl2st_calc（測地線） | 6 | 1 mm 未満, 0.004″ | 1 mm, 0.01″ |

※ 国土地理院は入力緯度経度を 0.00001″ 単位に丸めて計算するため、同じ丸めを入れて比較。丸めない場合の差は最大 0.15 mm。
ENU は国土地理院に直接の API がないため、測地線長・方位角と比較（ENU は直線距離なので、弦と弧の差 s³/24R² を補正）。

## 算式

数式の詳細は [docs/formulas.md](docs/formulas.md) を参照。

- 平面直角座標：河瀬和重(2011)「Gauss-Krüger投影における経緯度座標及び平面直角座標相互間の座標換算についてのより簡明な計算方法」国土地理院時報 121。
- ECEF → 緯度経度：Bowring(1976) の式を初期値とした反復（通常2回で収束）。楕円体高は h = p·cosφ + Z·sinφ − a·√(1−e²sin²φ)。
- ENU：基準点の測地緯度 φ・経度 λ による回転（U は楕円体法線方向）。
