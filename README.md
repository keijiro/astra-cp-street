# After Rain — 夜の果て

[日本語](README.ja.md)

| Concept art | Unity screenshots |
| :---: | :---: |
| [![Concept art](Docs/concept.jpg)](Docs/concept.jpg) | [![Unity screenshots](Docs/AfterRain.jpg)](Docs/AfterRain.jpg) |

One prompt gave Codex 30 minutes to turn four paintings of a cyberpunk street into **one 3D scene** in Unity 6.7. Look up from the alley at the footbridges, then switch to the view from above. The same cables, signs and rooftops appear in both shots.

C# generates the entire streetscape inside Unity at import time. You can rebuild the geometry without an external modeling tool. The two textures made with Python are included.

## Explore the street

Open [AfterRain.unity](Assets/AfterRain.unity) in Unity **6000.7.0f1** (URP 17.7), enter Play Mode and focus the Game view. Use the number row to switch shots. Set the aspect ratio to **3:2** to match the panels above, or try [16:9](Docs/GameView.png) for a wider view.

| Key | View | Panel |
| --- | --- | --- |
| 1 | [The alley and the cat BAR sign](Docs/Arcade.jpg) · starting view | Bottom left |
| 2 | Footbridges and rooftop machinery | Top right |
| 3 | The main tower from the A7 terrace | Bottom right |
| 4 | Stairs to the night market | Top left |

## The Codex session

The brief prioritized atmosphere, visual density and a hand-drawn look over exact geometry. Codex worked from a single user message with no follow-up prompts.

<details>
<summary>Original prompt in Japanese, verbatim</summary>

```text
# Cyberpunk Street プロジェクト

Docs/concept.jpg にあるコンセプトアートのシーンを Unity 上に再現してください。

いわゆる AAA ゲームのクオリティを目指しつつ、この画像にあるようなノンフォト風の表現も再現してください。

なお、この画像はあくまでもコンセプトアートなので、この形状を厳密に再現するという意味ではなく、この見た目、雰囲気、密度感、等々を再現するのが意図となります。

Unity 6.7 の URP 機能を活用してください。例えば反射表現については Screen Space Reflection を活用することが推奨されます。

Persistent モードで品質を高め続け、30 分経過したところで一旦区切りをつけて、その時点で手をつけていた作業を終えたら完了としてください。
```

</details>

<details>
<summary>English translation</summary>

**Cyberpunk Street Project**

Please recreate the scene from the concept art in Docs/concept.jpg in Unity.

Aim for the quality of a AAA game while also reproducing the non-photorealistic style of the image.

Since this is concept art, the intent is to capture the look, atmosphere, density and so on, without having to reproduce the shapes exactly.

Make use of the URP features in Unity 6.7. For example, I recommend using Screen Space Reflection for reflections.

Keep improving the quality in Persistent mode. At the 30-minute mark, stop taking on new work and finish up whatever you're working on at that point.

</details>

| Session detail | Recorded value |
| --- | --- |
| Model / reasoning effort | GPT-6.3 Astra (`gpt-6.3-astra`) / Persistent |
| Codex CLI | 0.178.0 |
| Time in Japan | 2026-12-16, 22:41:28–23:11:35 JST |
| Elapsed time | 30 min 6.757 s |
| Model responses | 142 usage records |
| Total tokens | 18,087,615 |
| Estimated API equivalent | **US$11.10** |

### Where the tokens went

Each request includes context from earlier steps. The log counts that context again each time, and **98.9% of input tokens were cache hits**. The largest single input was 205,759 tokens.

| Token category | Tokens | USD per million | USD |
| --- | ---: | ---: | ---: |
| Uncached input | 199,362 | 8.00 | 1.59 |
| Cached input | 17,829,011 | 0.40 | 7.13 |
| Output, including 5,455 reasoning tokens | 59,242 | 40.00 | 2.37 |

The estimate uses [OpenAI’s Standard API rates](https://developers.openai.com/api/docs/models/gpt-6.3-astra) and rounds the total once. It covers model tokens in the main session only. The log does not establish the actual amount billed.

## How the scene took shape

Times are relative to the start of the task.

- **00–05 min · Choose the anchor shot.** Codex picked the lower-left alley, with stairs on the left, a bridge overhead and neon reflected underfoot. It checked URP support for screen space reflections (SSR), prepared the lettering and wrote the first surface and outline shaders.
- **05–12 min · Check the first render.** The camera saw mostly the underside of the stairs. An awning hid the last character of a sign. Codex turned the stairs diagonally toward the shop, adjusted the camera and rendered again to check legibility.
- **12–18 min · Give the alley depth.** Towers filled the gap above the bridge. Warm lights drew the eye past the end of the street. Codex added steam and halos, then reduced the haze when it obscured the center of the frame.
- **18–26 min · Revisit the street from above.** The rooftop shot exposed a repetitive skyline. Codex gave the main tower a stepped crown and a glowing emblem, then raised a cable that crossed the emblem. It added tanks and air conditioners to the rooftops and checked the alley again.
- **26–30 min · Test and export.** Codex sent virtual keystrokes `2 → 3 → 4 → 1` in Play Mode and checked the camera pose and field of view each time. Toggling SSR changed **76,210 of 221,184 pixels** in the bottom quarter of the test frame. It restored SSR, reopened the scene to check references and saved the four views in the same order as the artwork.

## Building the city

### From one integer to 61 meshes

[Nocturne.quarter](Assets/AfterRain/Nocturne.quarter) contains a single integer, `3371`. [QuarterImporter.cs](Assets/AfterRain/Editor/QuarterImporter.cs) reads it as a random seed and builds a model named 夜の果て. The scene holds an instance of this model. Entering Play Mode requires no city generation.

[District.cs](Assets/AfterRain/Editor/District.cs) lays out 11 buildings on each side of the street, three crossings and six layers of skyline. The code fixes the main sightlines and uses seeded variation for details like metal colors, cable sag and tower heights. Boxes, beams and tubes share a quad builder. Each sagging cable is a chain of short tubes following a parabola.

The importer groups geometry by architectural unit so Unity can cull parts independently. The finished district has **61 meshes, 427,048 triangles and 87 point lights**. After editing the generator, let Unity recompile and choose **Reimport** on `Nocturne.quarter`.

### Light, lettering and rain

- **Signs.** [Signage.cs](Assets/AfterRain/Editor/Signage.cs) places the signs. Each letter occupies a quad whose UV data carries a glyph index. [Type.png](Assets/AfterRain/Type.png) stores the sharp lettering and two blurred copies in separate RGB channels, so the shader can vary the glow independently of the strokes.
- **Wet pavement.** [Patina.png](Assets/AfterRain/Patina.png) supplies noise at several scales. [City.shader](Assets/AfterRain/City.shader) passes surface normals and smoothness to URP for SSR. Its `Glint` function adds streaks for lights that fall outside the screen. Adjust **Water coverage** in [Steel.mat](Assets/AfterRain/Steel.mat) to change the puddles.
- **Atmosphere.** [Air.shader](Assets/AfterRain/Air.shader) draws steam and halos. [Print.shader](Assets/AfterRain/Print.shader) adds ink outlines and grain in a full-screen pass. The [Midnight volume](Assets/AfterRain/Midnight.asset) controls bloom, tone mapping and vignette.

Only regenerating the two PNGs requires [Lettering.py](Tools/Lettering.py). Run `python3 Tools/Lettering.py` from the project root on macOS with Pillow, NumPy, SciPy, Hiragino Kaku Gothic W3 and Arial installed.

### Scope

[CityViews.cs](Assets/AfterRain/CityViews.cs) moves one camera between four composed views. The set has no collision setup for free roaming, and interiors are only built where visible. The session verified the scene in the Unity Editor on Metal. A standalone build was not tested.

[More on scene and renderer settings (Japanese)](Docs/AfterRain.md)
