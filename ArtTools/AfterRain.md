# After Rain — 雨上がりの電気街

Unity 6000.7.0f1 と URP 17.7 で制作した夜景の環境スタディです。
[4視点の一覧](../Previews/AfterRain.jpg) は同じシーンの Main Camera で撮影しました。

## 見る

[AfterRain.unity](../Assets/AfterRain/AfterRain.unity) を開いて Game ビューを表示します。
横長の 3:2 が撮影時の比率です。16:9 でも左右に街が広がります。
編集時は `01   Midnight` の `Main Camera` にある Viewpoints のボタンで切り替えられます。
再生中は数字キーで選択、スペースキーで次の視点へ移動します。

| キー | 視点 | 見どころ |
| --- | --- | --- |
| 1 | [Market stairs](../Previews/1-Market-stairs.jpg) | 月見酒場の階段と水たまり |
| 2 | [Over the viaduct](../Previews/2-Over-the-viaduct.jpg) | 給水塔から見下ろす連絡橋 |
| 3 | [Cat bar](../Previews/3-Cat-bar.jpg) | 猫のネオンと店舗の連なり |
| 4 | [Last stop](../Previews/4-Last-stop.jpg) | 赤い庇の下から眺める高層街 |

## 調整する

- カメラは Viewpoints の Shots に位置、回転、垂直画角を保存します。ボタンを押した瞬間だけ値をコピーするので、選んだ後もカメラを自由に移動できます。
- `Assets/AfterRain/Art/Midnight.asset` はこのシーンのグローバル Volume 用です。露出 +0.42 EV、コントラスト +2、彩度 −4、ACES、Bloom のしきい値 0.8、強度 0.76、散乱 0.865、Vignette 0.24。カメラの HDR、ポスト処理、Opaque Texture と Depth Texture を有効にしてあります。
- `Patina.mat` で街灯の光量、環境光、ネオンの発光量を変更できます。金属の縁の摩耗、表面の粗さ、視線に応じた反射をシェーダーで計算します。光源の位置・色は `Lamps.asset`、近景の遮蔽は 10 cm 間隔の `Occluders.asset` に格納してあります。Unity のディレクショナルライトは夜空の光に使い、局所光 70 個は専用シェーダーで処理します。ライトマップのベイクは不要です。
- `Pavement.mat` の Water level は水たまりの面積、Water displacement は反射像の揺らぎ、Reflection は反射強度です。地面はワールド Y=0。各メッシュの Reflection 子オブジェクトが同じメッシュを反転して描き、路面が URP の不透明カラーを参照します。地下に見える形状はこのためのものです。カメラを路面より上に置いてください。
- `Vapour.mat` でネオン周辺の光の散乱と排気の濃さを変更できます。波紋、湯気、発光のわずかな変動はシェーダーの時間で駆動します。

## 制作データ

`Geometry` は建物、橋、看板、配管、植栽、屋上、遠景などをまとめた静的メッシュです。
上記の視点とその周辺に合わせて作成しています。建物の内部、歩行用の当たり判定や街区外からの眺めは制作範囲に含めていません。
局所光と遮蔽のデータは静的です。建物や看板を大きく移すときは生成コード側で光源や遮蔽物も移してください。

通常の閲覧に生成作業は不要です。
[Canal.cs](Canal.cs) はプロジェクト直下から既存の Unity Pipeline で実行できる生成元です。
生成済みメッシュ、光源テーブル、カメラ設定などを更新するので、手作業の変更を残したい場合は先に別途保存してください。

```sh
unity command script run --project-path "$PWD" --file ArtTools/Canal.cs --entry AfterRain.Editor.Canal.Build
```

看板の字形は添付の [Letterpress.swift](Letterpress.swift) から macOS のシステム書体で描画しました。
フォント本体は含みません。文字を追加する場合はこのファイルと Canal.cs の Kana を揃え、macOS で
`swift ArtTools/Letterpress.swift` を実行後、シーンを再生成します。

元の Main.unity、ビルド対象、共通の描画設定、パッケージ構成はそのままです。
追加物は Assets/AfterRain とその .meta、ArtTools、Previews にまとまっています。
この追加全体の取り消しには、元のシーンに戻ってそれらを取り除きます。生成済みアセットは単一の Undo の対象外です。

## 確認した資料

- Unity 6.7 の [カメラのポスト処理](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/add-post-processing.html)、[Volume](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/Volumes.html)、[設定](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/set-up-a-volume.html)、[Profile](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/Volume-Profile.html)。取得できないページは [6.3 の Override](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/VolumeOverrides.html) とプロジェクト内の設定・実描画で補いました。
- CLI の common-workflows.md、integration-advanced.md、projects-templates.md、diagnostics-maintenance.md、playmode-verification-loop.md。Pipeline の connectivity.md、scripts.md、capture.md、scenes.md、runtime.md、assets-and-files.md、gameobjects-and-components.md、build-and-compilation.md、editor-lifecycle-and-observability.md。
- ライティングの set-up.md、style.md、environment.md。手元の Unity で script run、script recompile_status、capture game_view、editor.playmode、console status を使用しました。

## 動作確認

- Unity 6000.7.0f1 のエディターで保存後に再度開き、14 個のルート、64 個の共有メッシュ、125 個の MeshFilter、4 視点を確認。4 枚のプレビューは再読み込み後のカメラで出力しました。
- Play モードで仮想キーボードから数字キー 2、3、4、1 とスペースを送り、各位置、回転、画角を照合しました。再生終了後のコンソールはエラー、警告ともに 0 件です。
- 個別の出力は 2400 × 1600、一覧は 4804 × 3204 ピクセルです。撮影時には縦横 2 倍で描画して縮小し、細い電線や金属の縁のちらつきを抑えています。実際の Game ビューでは解像度によって細部の見え方が変わります。
- スタンドアロンのビルド、モバイルでの性能測定は実施していません。
