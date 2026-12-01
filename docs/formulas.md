# CoordConv 算式

本ライブラリが実装している座標変換の数式をまとめる。式中の記号は実装（`src/CoordConv`）の変数名と対応させてある。
数式は GitHub の Markdown 数式（MathJax）で表示できる形で書いている。

- [0. 記号と楕円体パラメータ](#0-記号と楕円体パラメータ)
- [1. 平面直角座標系 ⇔ 緯度経度](#1-平面直角座標系--緯度経度)
- [2. 緯度経度 ⇔ ECEF](#2-緯度経度--ecef)
- [3. ECEF ⇔ ENU](#3-ecef--enu)
- [4. 国土地理院の計算との比較](#4-国土地理院の計算との比較)
- [参考文献](#参考文献)

---

## 0. 記号と楕円体パラメータ

| 記号 | 意味 | 実装 |
|---|---|---|
| $a$ | 長半径 [m] | `Ellipsoid.A` |
| $1/f$ | 逆扁平率 | `Ellipsoid.InverseFlattening` |
| $f$ | 扁平率 | `Ellipsoid.F` |
| $b = a(1-f)$ | 短半径 [m] | `Ellipsoid.B` |
| $e^2 = f(2-f)$ | 第一離心率の二乗 | `Ellipsoid.E2` |
| $e'^2 = e^2/(1-e^2)$ | 第二離心率の二乗 | `Ellipsoid.Ep2` |
| $n = f/(2-f)$ | 第三扁平率 | `Ellipsoid.N` |
| $\varphi,\ \lambda$ | 緯度・経度（計算中はラジアン） | `GeodeticCoordinate` |
| $h$ | 楕円体高 [m] | `GeodeticCoordinate.Height` |

| 楕円体 | $a$ [m] | $1/f$ | 用途 |
|---|---|---|---|
| GRS80（既定） | 6378137 | 298.257222101 | JGD2000 / JGD2011 / JGD2024 |
| WGS84 | 6378137 | 298.257223563 | GPS |
| Bessel 1841 | 6377397.155 | 299.152813 | 旧日本測地系 |

曲率半径：

```math
W = \sqrt{1 - e^2 \sin^2\varphi}, \qquad
N(\varphi) = \frac{a}{W} \ \text{（卯酉線曲率半径）}, \qquad
M(\varphi) = \frac{a(1-e^2)}{W^3} \ \text{（子午線曲率半径）}
```

---

## 1. 平面直角座標系 ⇔ 緯度経度

実装：`TransverseMercator`, `JapanPlaneRectangular`

ガウス・クリューゲル投影（横メルカトル図法）。算式は国土地理院が採用している河瀬(2011)の第三扁平率 $n$ による展開。

**座標軸の向き：** 測量の慣例に合わせ、$x$ = 北向き、$y$ = 東向き [m]。数学の座標とは $x, y$ が逆になる。

### 1.1 定数

| 記号 | 意味 | 値 |
|---|---|---|
| $m_0$ | 中央子午線上の縮尺係数 | 平面直角座標系 0.9999（UTM は 0.9996） |
| $\varphi_0,\ \lambda_0$ | 系の原点の緯度・経度 | [1.6 各系の原点](#16-各系の原点) |

子午線弧長の係数：

```math
\begin{aligned}
A_0 &= 1 + \frac{n^2}{4} + \frac{n^4}{64} \\
A_1 &= -\frac{3}{2}\left(n - \frac{n^3}{8} - \frac{n^5}{64}\right) \\
A_2 &= \frac{15}{16}\left(n^2 - \frac{n^4}{4}\right) \\
A_3 &= -\frac{35}{48}\left(n^3 - \frac{5}{16}n^5\right) \\
A_4 &= \frac{315}{512}n^4 \\
A_5 &= -\frac{693}{1280}n^5
\end{aligned}
```

順変換の係数 $\alpha_j$：

```math
\begin{aligned}
\alpha_1 &= \frac{1}{2}n - \frac{2}{3}n^2 + \frac{5}{16}n^3 + \frac{41}{180}n^4 - \frac{127}{288}n^5 \\
\alpha_2 &= \frac{13}{48}n^2 - \frac{3}{5}n^3 + \frac{557}{1440}n^4 + \frac{281}{630}n^5 \\
\alpha_3 &= \frac{61}{240}n^3 - \frac{103}{140}n^4 + \frac{15061}{26880}n^5 \\
\alpha_4 &= \frac{49561}{161280}n^4 - \frac{179}{168}n^5 \\
\alpha_5 &= \frac{34729}{80640}n^5
\end{aligned}
```

逆変換の係数 $\beta_j$：

```math
\begin{aligned}
\beta_1 &= \frac{1}{2}n - \frac{2}{3}n^2 + \frac{37}{96}n^3 - \frac{1}{360}n^4 - \frac{81}{512}n^5 \\
\beta_2 &= \frac{1}{48}n^2 + \frac{1}{15}n^3 - \frac{437}{1440}n^4 + \frac{46}{105}n^5 \\
\beta_3 &= \frac{17}{480}n^3 - \frac{37}{840}n^4 - \frac{209}{4480}n^5 \\
\beta_4 &= \frac{4397}{161280}n^4 - \frac{11}{504}n^5 \\
\beta_5 &= \frac{4583}{161280}n^5
\end{aligned}
```

等角緯度 → 緯度の係数 $\delta_j$：

```math
\begin{aligned}
\delta_1 &= 2n - \frac{2}{3}n^2 - 2n^3 + \frac{116}{45}n^4 + \frac{26}{45}n^5 - \frac{2854}{675}n^6 \\
\delta_2 &= \frac{7}{3}n^2 - \frac{8}{5}n^3 - \frac{227}{45}n^4 + \frac{2704}{315}n^5 + \frac{2323}{945}n^6 \\
\delta_3 &= \frac{56}{15}n^3 - \frac{136}{35}n^4 - \frac{1262}{105}n^5 + \frac{73814}{2835}n^6 \\
\delta_4 &= \frac{4279}{630}n^4 - \frac{332}{35}n^5 - \frac{399572}{14175}n^6 \\
\delta_5 &= \frac{4174}{315}n^5 - \frac{144838}{6237}n^6 \\
\delta_6 &= \frac{601676}{22275}n^6
\end{aligned}
```

投影の尺度 $\bar{A}$ と、原点緯度までの子午線弧長（$m_0$ 倍）$\bar{S}_{\varphi_0}$：

```math
\bar{A} = \frac{m_0\, a}{1+n} A_0, \qquad
\bar{S}_{\varphi_0} = \frac{m_0\, a}{1+n}\left( A_0\varphi_0 + \sum_{j=1}^{5} A_j \sin 2j\varphi_0 \right)
```

### 1.2 順変換：緯度経度 → 平面直角座標

経度差 $\lambda_c = \lambda - \lambda_0$（$[-180°, 180°)$ に正規化）として、

```math
t = \sinh\!\left( \operatorname{artanh}(\sin\varphi) - \frac{2\sqrt{n}}{1+n}\,\operatorname{artanh}\!\left(\frac{2\sqrt{n}}{1+n}\sin\varphi\right) \right),
\qquad \bar{t} = \sqrt{1+t^2}
```

```math
\xi' = \arctan\frac{t}{\cos\lambda_c}, \qquad
\eta' = \operatorname{artanh}\frac{\sin\lambda_c}{\bar{t}}
```

```math
\begin{aligned}
x &= \bar{A}\left( \xi' + \sum_{j=1}^{5} \alpha_j \sin 2j\xi' \cosh 2j\eta' \right) - \bar{S}_{\varphi_0} \\
y &= \bar{A}\left( \eta' + \sum_{j=1}^{5} \alpha_j \cos 2j\xi' \sinh 2j\eta' \right)
\end{aligned}
```

UTM など偽北距 $x_F$・偽東距 $y_F$ がある場合は、それぞれ $x$, $y$ に加える。

### 1.3 逆変換：平面直角座標 → 緯度経度

```math
\xi = \frac{x - x_F + \bar{S}_{\varphi_0}}{\bar{A}}, \qquad
\eta = \frac{y - y_F}{\bar{A}}
```

```math
\begin{aligned}
\xi' &= \xi - \sum_{j=1}^{5} \beta_j \sin 2j\xi \cosh 2j\eta \\
\eta' &= \eta - \sum_{j=1}^{5} \beta_j \cos 2j\xi \sinh 2j\eta
\end{aligned}
```

```math
\chi = \arcsin\frac{\sin\xi'}{\cosh\eta'} \quad \text{（等角緯度）}
```

```math
\varphi = \chi + \sum_{j=1}^{6} \delta_j \sin 2j\chi, \qquad
\lambda = \lambda_0 + \arctan\frac{\sinh\eta'}{\cos\xi'}
```

### 1.4 子午線収差角・真北方向角

順変換の $\xi', \eta'$ を使って

```math
\sigma = 1 + \sum_{j=1}^{5} 2j\,\alpha_j \cos 2j\xi' \cosh 2j\eta', \qquad
\tau = \sum_{j=1}^{5} 2j\,\alpha_j \sin 2j\xi' \sinh 2j\eta'
```

```math
\gamma = \arctan\frac{\tau\,\bar{t} + \sigma\, t \tan\lambda_c}{\sigma\,\bar{t} - \tau\, t \tan\lambda_c}
```

| 量 | 式 | 実装 | 符号 |
|---|---|---|---|
| 子午線収差角（国際的な定義） | $\gamma$ | `MeridianConvergence` | 北半球で中央子午線より東が正 |
| 真北方向角 | $-\gamma$ | `TrueNorthAngle` | 東が負。国土地理院の出力（`gridConv`）と同じ |

真北の方向は、座標北（$x$ 軸）から時計回りに $-\gamma$ の向きになる。方向角 $T$ から方位角 $A$ を求めるときは $A = T - (-\gamma) = T + \gamma$。

### 1.5 縮尺係数

```math
m = \frac{\bar{A}}{a} \sqrt{\frac{\sigma^2 + \tau^2}{t^2 + \cos^2\lambda_c}}
\sqrt{1 + \left( \frac{1-n}{1+n} \tan\varphi \right)^2}
```

中央子午線上（$\lambda_c = 0$）では $m = m_0$ になる。

### 1.6 各系の原点

平成14年国土交通省告示第9号。どの系を使うかは都道府県・地域で決まっており、緯度経度からは一意に決まらないので、系番号は呼び出し側で指定する。

| 系 | 原点緯度 $\varphi_0$ | 原点経度 $\lambda_0$ | 系 | 原点緯度 $\varphi_0$ | 原点経度 $\lambda_0$ |
|---|---|---|---|---|---|
| I | 33°00′ | 129°30′ | XI | 44°00′ | 140°15′ |
| II | 33°00′ | 131°00′ | XII | 44°00′ | 142°15′ |
| III | 36°00′ | 132°10′ | XIII | 44°00′ | 144°15′ |
| IV | 33°00′ | 133°30′ | XIV | 26°00′ | 142°00′ |
| V | 36°00′ | 134°20′ | XV | 26°00′ | 127°30′ |
| VI | 36°00′ | 136°00′ | XVI | 26°00′ | 124°00′ |
| VII | 36°00′ | 137°10′ | XVII | 26°00′ | 131°00′ |
| VIII | 36°00′ | 138°30′ | XVIII | 20°00′ | 136°00′ |
| IX | 36°00′ | 139°50′ | XIX | 26°00′ | 154°00′ |
| X | 40°00′ | 140°50′ | | | |

UTM：$\varphi_0 = 0$、$\lambda_0 = -183° + 6° \times \text{ゾーン番号}$、$m_0 = 0.9996$、$y_F = 500\,000$ m、南半球は $x_F = 10\,000\,000$ m。

---

## 2. 緯度経度 ⇔ ECEF

実装：`Ecef`

ECEF（地心直交座標）は、原点が楕円体の中心で、$X$ 軸が経度 0° の赤道方向、$Y$ 軸が東経 90° の赤道方向、$Z$ 軸が北極方向。

### 2.1 順変換：緯度経度・楕円体高 → ECEF

```math
\begin{aligned}
X &= (N + h)\cos\varphi\cos\lambda \\
Y &= (N + h)\cos\varphi\sin\lambda \\
Z &= \bigl(N(1-e^2) + h\bigr)\sin\varphi
\end{aligned}
\qquad\text{ただし } N = \frac{a}{\sqrt{1 - e^2\sin^2\varphi}}
```

$h$ は楕円体高。標高 $H$ しか分からない場合は、ジオイド高 $N_g$ を使って $h = H + N_g$ とする（`GeodeticCoordinate.FromOrthometricHeight`）。

### 2.2 逆変換：ECEF → 緯度経度・楕円体高

経度はそのまま求まる：

```math
p = \sqrt{X^2 + Y^2}, \qquad \lambda = \operatorname{atan2}(Y,\ X)
```

緯度は、化成緯度 $\beta$ を介した Bowring の式を繰り返し使って求める。初期値は

```math
\beta^{(0)} = \operatorname{atan2}(a Z,\ b p)
```

で、以下を $|\varphi^{(k+1)} - \varphi^{(k)}| < 10^{-15}$ rad になるまで（最大10回）繰り返す。通常2回で収束する。

```math
\varphi^{(k+1)} = \operatorname{atan2}\!\left( Z + e'^2 b \sin^3\beta^{(k)},\ \ p - e^2 a \cos^3\beta^{(k)} \right),
\qquad
\beta^{(k+1)} = \operatorname{atan2}\!\left( b\sin\varphi^{(k+1)},\ a\cos\varphi^{(k+1)} \right)
```

楕円体高は、極付近でも桁落ちしない形で求める：

```math
h = p\cos\varphi + Z\sin\varphi - a\sqrt{1 - e^2\sin^2\varphi}
```

**極（$p = 0$）の扱い：** $\varphi = \pm 90°$（$Z$ の符号）、$\lambda = 0$（不定のため）、$h = |Z| - b$。

---

## 3. ECEF ⇔ ENU

実装：`Enu`, `EnuFrame`

ENU（局所直交座標）は、基準点 $(\varphi_0, \lambda_0, h_0)$ での楕円体の接平面上に取る座標で、$E$ = 東、$N$ = 北、$U$ = 楕円体の法線方向の上。

### 3.1 回転行列

基準点の測地緯度 $\varphi_0$・経度 $\lambda_0$ で決まる回転行列

```math
R =
\begin{pmatrix}
-\sin\lambda_0 & \cos\lambda_0 & 0 \\
-\sin\varphi_0\cos\lambda_0 & -\sin\varphi_0\sin\lambda_0 & \cos\varphi_0 \\
\cos\varphi_0\cos\lambda_0 & \cos\varphi_0\sin\lambda_0 & \sin\varphi_0
\end{pmatrix}
```

は直交行列（$R^{-1} = R^{\mathsf T}$）。

### 3.2 ECEF → ENU

基準点の ECEF 座標 $(X_0, Y_0, Z_0)$ を [2.1](#21-順変換緯度経度楕円体高--ecef) で求めておき、

```math
\begin{pmatrix} E \\ N \\ U \end{pmatrix}
= R
\begin{pmatrix} X - X_0 \\ Y - Y_0 \\ Z - Z_0 \end{pmatrix}
```

### 3.3 ENU → ECEF

```math
\begin{pmatrix} X \\ Y \\ Z \end{pmatrix}
= \begin{pmatrix} X_0 \\ Y_0 \\ Z_0 \end{pmatrix}
+ R^{\mathsf T}
\begin{pmatrix} E \\ N \\ U \end{pmatrix}
```

速度や基線ベクトルのように原点の平行移動が不要な量は、$R$ または $R^{\mathsf T}$ を掛けるだけ（`EnuFrame.RotateToEnu`, `RotateToEcef`）。

### 3.4 方位角・仰角・距離

```math
\begin{aligned}
\text{水平距離} &= \sqrt{E^2 + N^2} \\
\text{斜距離} \ \rho &= \sqrt{E^2 + N^2 + U^2} \\
\text{方位角} \ A &= \operatorname{atan2}(E,\ N) \quad (\text{北} = 0°,\ \text{時計回り},\ 0°\text{–}360°) \\
\text{仰角} \ \theta &= \operatorname{atan2}\!\left(U,\ \sqrt{E^2 + N^2}\right)
\end{aligned}
```

逆に方位角・仰角・斜距離から ENU を作る式（`EnuCoordinate.FromAzimuthElevation`）：

```math
E = \rho\cos\theta\sin A, \qquad N = \rho\cos\theta\cos A, \qquad U = \rho\sin\theta
```

### 3.5 楕円体面上の距離との関係

ENU の斜距離は2点を結ぶ直線（弦）の長さで、楕円体面に沿った測地線長 $s$ とは違う。同じ楕円体高の2点では、平均曲率半径 $R = \sqrt{MN}$ を使って近似的に

```math
\rho \approx s - \frac{s^3}{24R^2}
```

（$s$ = 10 km で約 1 mm、100 km で約 1 m）。また、同じ高さの点でも遠くなるほど $U$ は負になる（$U \approx -\dfrac{d^2}{2R}$、$d$ = 10 km で約 −7.8 m）。

---

## 4. 国土地理院の計算との比較

`tests/CoordConv.Tests/GsiReferenceTests.cs` で、国土地理院「測量計算サイト」API の出力（2026-12-01 取得、81点）と比較している。差はすべて国土地理院側の出力の丸め幅以内。

| 変換 | 国土地理院 API | 点数 | 最大差 | 国土地理院の出力単位 |
|---|---|---|---|---|
| 緯度経度 → 平面直角座標 $x, y$ | bl2xy（全19系） | 38 | 0.05 mm ※ | 0.1 mm |
| 　〃 真北方向角 $-\gamma$ | bl2xy | 38 | 0.0044″ | 0.01″ |
| 　〃 縮尺係数 $m$ | bl2xy | 38 | 5.0e-9 | 1e-8 |
| 平面直角座標 → 緯度経度 | xy2bl（全19系） | 19 | 5.8e-9° | 1e-8° |
| 緯度経度 → ECEF | trans（cnv_type=0） | 10 | 0.47 mm | 1 mm |
| ECEF → 緯度経度・楕円体高 | trans（cnv_type=1） | 8 | 5.6e-9°, 0.49 mm | 1e-8°, 1 mm |
| ENU の距離・方位角 | bl2st_calc（測地線） | 6 | 1 mm 未満, 0.004″ | 1 mm, 0.01″ |

※ 国土地理院は入力緯度経度を 0.00001″ 単位に丸めてから計算するため、同じ丸めを入れて比較した。丸めない場合の差は最大 0.15 mm。
ENU は国土地理院に直接の API がないため、測地線長・方位角と比較した（距離は [3.5](#35-楕円体面上の距離との関係) の弦と弧の差を補正）。

---

## 参考文献

- 河瀬和重 (2011)：Gauss-Krüger 投影における経緯度座標及び平面直角座標相互間の座標換算についてのより簡明な計算方法，国土地理院時報，121．
- 平成14年国土交通省告示第9号（平面直角座標系の原点）．
- Bowring, B. R. (1976): Transformation from spatial to geographical coordinates, Survey Review, 23(181), 323–327.
- 国土地理院 測量計算サイト API：https://vldb.gsi.go.jp/sokuchi/surveycalc/api_help.html
