# After Rain

English · [日本語](README.ja.md)

*After Rain* is a Unity scene built by Codex from a [four-panel concept board](street-image-board.jpg). The entire street, from the grip strips on the stairs to the towers on the horizon, comes from one C# mesh generator, [Canal.cs](ArtTools/Canal.cs).

| Concept art | Market stairs · Unity Game view, camera 1 |
| --- | --- |
| ![Four views of a neon-lit street after rain](street-image-board.jpg) | ![Market stairs — a steel staircase rises on the left of a wet alley beneath neon signs and a footbridge](Previews/1-Market-stairs.jpg) |

## The Codex session

One prompt asked Codex to capture the mood, visual density and physically based look of the reference, with room to reinterpret the geometry. In **Persistent** mode, Astra was asked to keep improving the scene for 30 minutes, then finish the work in progress and stop.

| Session | Recorded value |
| --- | --- |
| Model | GPT-6.3 Astra (`gpt-6.3-astra`) |
| Elapsed time | 30 min 5 sec from prompt to completion |
| Input | 180,340 uncached + 10,243,283 cached |
| Output | 59,447 tokens, including 7,108 reasoning tokens |
| Total | 10,483,070 tokens across all requests |
| Estimated API cost | **US$7.92** for Astra tokens |

The cumulative count includes context reused across requests. The estimate applies [OpenAI’s Standard API rates](https://developers.openai.com/api/docs/models/gpt-6.3-astra) of $8 per million uncached input tokens, $0.40 per million cached input tokens and $40 per million output tokens. It excludes separate tool and approval-review costs. The figure is a hypothetical API equivalent. It does not represent a Codex invoice.

## How Astra built the scene

With access to Unity, Astra could interpret the reference, write a scene generator, inspect its renders and revise the geometry. For example, an early Game view showed mostly the underside of the staircase. Astra reversed the flight so the treads were visible from the street, then checked the new composition in Unity.

- **Modeling.** Astra wrote all the geometry in [C#](ArtTools/Canal.cs) using Unity’s Mesh API. It used Unity CLI and Unity Pipeline to run the generator and capture the [scene](Assets/AfterRain/AfterRain.unity) in Unity 6000.7.0f1 with URP 17.7. Python helped edit source files. All modeling took place in Unity without Blender or Python geometry scripts.
- **Textures.** [Grain()](ArtTools/Canal.cs#L288) combines several scales of noise in a 512 × 512 texture shared by surfaces, pavement and mist. [Letterpress.swift](ArtTools/Letterpress.swift) uses AppKit and macOS fonts to draw Japanese characters and Latin signs into a [2048 × 2048 atlas](Assets/AfterRain/Art/Letterpress.png). C# also packs light and occlusion data into textures.
- **Shaders.** Astra added three custom URP shaders. [Canal](Assets/AfterRain/Shaders/Canal.shader) handles worn metal and luminous signs, [Puddles](Assets/AfterRain/Shaders/Puddles.shader) renders wet pavement and ripples, and [Aerosol](Assets/AfterRain/Shaders/Aerosol.shader) adds steam and haze around the lights.

## From concept art to street layout

The staircase on the left, the bridge framing the alley and the distant skyline anchored the composition. Astra translated these visual cues into dimensions and positions in C#. The generator itself reads no image or depth map.

All four views share one street. The view from above shows how the bridges span the gap between two rows of shops. At street level, those same bridges frame the signs further down the alley.

| 2 · Over the viaduct | 3 · Cat bar |
| --- | --- |
| ![Rooftop view down the street across several footbridges](Previews/2-Over-the-viaduct.jpg) | ![Pink cat sign beside the alley with successive bridges overhead](Previews/3-Cat-bar.jpg) |

[District()](ArtTools/Canal.cs#L1585) lays out ten buildings on each side of the street. Each has a 5.8 m frontage and a floor count specified in an array. [Block()](ArtTools/Canal.cs#L852) uses a floor height of 3.18 m and usually places the facade 4.43–4.90 m from the street centerline. The first building on the left sits **7.54 m** back, leaving room for the staircase in the opening shot.

Each building gets its own random seed based on its side and index. This keeps variations in panel color and window lighting repeatable, even when the preceding building changes.

## How a staircase becomes triangles

[Approach()](ArtTools/Canal.cs#L524) builds the foreground staircase in 18 steps. Each iteration moves 21.1 cm horizontally and 17.8 cm vertically, then adds a tread, a riser, a metal edge and four narrow grip strips. Even the strips are geometry.

Follow one strip down through the generator:

1. [Box()](ArtTools/Canal.cs#L117) turns its dimensions into three axis vectors. `Cuboid()` uses them to place six rectangular panels.
2. [Quad()](ArtTools/Canal.cs#L67) computes a face normal with a cross product and emits four vertices and two triangles. Adjacent faces have independent normals, so the edges stay sharp.
3. [Vertex()](ArtTools/Canal.cs#L52) appends position, normal, color and shader data to shared lists. One strip adds **24 vertices and 12 triangles** without creating a GameObject.

Curved details use a second family of primitives. [Rod()](ArtTools/Canal.cs#L124) connects two rings of vertices along an arbitrary axis. [Pipe()](ArtTools/Canal.cs#L1183) adds rounded elbows and collars along a path. [Wire()](ArtTools/Canal.cs#L164) samples a parabola and joins the samples with thin hexagonal rods:

```csharp
var q=V.Lerp(a,b,t)-Y*(4*t*(1-t)*sag);
```

Here `V` is `Vector3` and `Y` is the up vector. The offset vanishes at both ends and reaches the full sag halfway across.

## Saving and shading the meshes

[Flush()](ArtTools/Canal.cs#L248) writes the accumulated lists into a Unity `Mesh`, saves it under [Geometry](Assets/AfterRain/Geometry) and clears the lists for the next group. Each shop building gets its own mesh. The scene contains **64 unique meshes and about 610,000 triangles** before reflection copies.

- **Materials.** Vertex RGB stores surface color and alpha stores roughness. Depending on the surface, the four components of UV0 carry face coordinates for edge wear, glyph coordinates or emission data. [Canal.shader](Assets/AfterRain/Shaders/Canal.shader) interprets these attributes.
- **Lighting.** As boxes are built, [Obstacle()](ArtTools/Canal.cs#L94) records nearby solid volumes on a 10 cm grid. The shader uses this grid to approximate occlusion for 70 local lights.
- **Reflections.** Most objects have a child named `Reflection` that reuses the same mesh with its Y scale set to −1. [Puddles.shader](Assets/AfterRain/Shaders/Puddles.shader) samples the opaque scene color and distorts the reflected image across the pavement. This reuse accounts for 125 mesh filters across 64 meshes.

![Last stop — the skyline seen from a terrace under a red awning, with a glowing emblem on the central tower](Previews/4-Last-stop.jpg)

*Last stop · Camera 4 looks past the shops toward the skyline generated by [Tower()](ArtTools/Canal.cs#L1687).*

## Regenerating the scene

The scene is designed around the four camera views. It has no walkable collision setup or modeled building interiors. Lighting and occlusion data are static, so update them alongside major geometry changes.

> [!WARNING]
> Regeneration rewrites the scene, mesh assets, lighting data and camera settings. Back up manual changes first. A single Undo will not restore all generated assets.

With Unity CLI and Unity Pipeline configured, exit Play mode, save open scenes and run this from the project root:

```sh
unity command script run --project-path "$PWD" --file ArtTools/Canal.cs --entry AfterRain.Editor.Canal.Build
```

See the [production notes in Japanese](ArtTools/AfterRain.md) for material controls, font atlas regeneration and verification details.
