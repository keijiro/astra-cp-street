# After Rain — 夜の果て

Unity 6.7（6000.7.0f1）と URP 17.7 で作った、雨上がりの街の環境シーンです。[コンセプトアート](concept.jpg) の 4 つの構図を同じ街に配置しました。下図は Unity の Main Camera から出力したものです。

[![街の 4 視点](AfterRain.jpg)](AfterRain.jpg)

## 見方

[Assets/AfterRain.unity](../Assets/AfterRain.unity) を開き、Play Mode に入ると、5秒ごとに 1 → 2 → 3 → 4 → 1 の順で視点が切り替わります。切り替えの前後に各0.5秒のフェードアウトとフェードインが入ります。Game ビューにフォーカスしてキーボード上段の数字を押すと、選んだ視点から巡回を再開します。原画に近い縦横比は 3:2 です。[16:9 の Game ビュー](GameView.png) では左右がもう少し広く映ります。オフスクリーン出力と Game ビューでは、発光部分の明るさに差があります。

| キー | 場所 | 上図の位置 |
| --- | --- | --- |
| 1 | [路地と猫の BAR](Arcade.jpg) | 左下・初期視点 |
| 2 | 渡り廊下と屋上設備の俯瞰 | 右上 |
| 3 | A7 のテラスから見た主塔 | 右下 |
| 4 | 夜市へ続く階段 | 左上 |

## 構図と質感の調整

- **Main Camera** の [CityViews.cs](../Assets/AfterRain/CityViews.cs) に視点と画角があります。初期視点を編集するときはシーンに保存したカメラの Transform と Field of View も合わせてください。
- **夜の果て** は [Nocturne.quarter](../Assets/AfterRain/Nocturne.quarter) のモデルインスタンスです。[Editor/District.cs](../Assets/AfterRain/Editor/District.cs) の `Build` から街区ごとの生成処理を呼び出します。生成コードを編集したら Unity でコンパイル後に `Nocturne.quarter` を Reimport すると反映されます。ファイル内の整数は乱数シードです。配置は同梱のシードに合わせてあります。
- **Steel.mat** の Water coverage で水たまりの面積を調整できます。[City.shader](../Assets/AfterRain/City.shader) は路面の法線と滑らかさを DepthNormals パスにも出力します。SSR に加え、主要な光源に合わせたハイライトを `Glint` で補っています。看板を移動する場合はその光源位置も合わせてください。
- **Air.mat** は湯気と光のにじみ、**Print.mat** は輪郭の太さ、紙の粒子感、縁の光を制御します。背景の空はモデルの外周を覆うメッシュに描いています。色の遠近感はシェーダー内の高さと距離で調整しています。
- **Midnight** は [Midnight.asset](../Assets/AfterRain/Midnight.asset) を使う Global Volume です。SSR は Full 解像度、強度 0.91。Bloom は Threshold 0.59、Intensity 0.63、Scatter 0.78。Neutral トーンマッピング、ビネット、フィルムグレインを併用しています。
- プロジェクトの [DefaultRenderer.asset](../Assets/URP/DefaultRenderer.asset) は Forward+ で、SSAO、SSR、輪郭用の Full Screen Pass を有効にしています。輪郭処理はこのレンダラーを使う他のカメラにも適用されます。
- 看板と表面ノイズ用の PNG は同梱済みです。再生成する場合だけ、macOS のプロジェクトルートで [Tools/Lettering.py](../Tools/Lettering.py) を実行します。Python、Pillow、NumPy、SciPy、ヒラギノ角ゴシック W3、Arial を使用します。

## 確認範囲

Unity Editor の Metal 環境で、シーンの再読込、全視点の描画、Play Mode での仮想キーボード入力、SSR 切り替え前後の画素差を確認しました。街全体で 61 メッシュ、427,048 三角形、点光源 87 個です。4 つの視点を中心に作った背景で、自由移動用の衝突判定や全方向から見える内装はありません。

### 制作時に参照した資料

[Unity 6.7 の照明](https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting-configuration-workflow)、
[URP ポスト処理](https://docs.unity.com/en-us/engine/6000.7/manual/post-processing-and-full-screen-effects/urp/add-post-processing)、
[Volume Overrides](https://docs.unity.com/en-us/engine/6000.7/manual/post-processing-and-full-screen-effects/urp/volumes-landing-page/volume-overrides)、
[URP 17.7 API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.7/api/UnityEngine.Rendering.Universal.ScreenSpaceReflectionRendererFeature.html)。
カメラの設定はインストール済み URP と Editor の実値で確認しました。

Unity CLI の `projects-templates.md`、`integration-advanced.md`、`common-workflows.md`、`diagnostics-maintenance.md`、`build-run-test.md`、`playmode-verification-loop.md`、Pipeline の `connectivity.md`、`commands/` 内の `scripts.md`、`build-and-compilation.md`、`editor-lifecycle-and-observability.md`、`scenes.md`、`assets-and-files.md`、`capture.md`、`runtime.md`、`wait.md` も参照しました。
