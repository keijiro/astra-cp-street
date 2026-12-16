using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.AssetImporters;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

[ScriptedImporter(2, "quarter")]
sealed class QuarterImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context)
    {
        const string path = "Assets/AfterRain/Steel.mat";
        context.DependsOnSourceAsset(path);
        context.DependsOnSourceAsset("Assets/AfterRain/Air.mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var seed = int.Parse(File.ReadAllText(context.assetPath));
        new Quarter(context, material, seed).Build();
    }
}

// The mesh is built at import time. Each architectural unit remains independently
// cullable, with stable sub-asset names so scene overrides survive reimports.
sealed partial class Quarter
{
    readonly AssetImportContext _context;
    readonly Material _material;
    readonly System.Random _rng;
    readonly GameObject _root = new GameObject("夜の果て");
    readonly List<V> _vertices = new();
    readonly List<V> _normals = new();
    readonly List<Color32> _colors = new();
    readonly List<Vector4> _panels = new();
    readonly List<int> _indices = new();

    static readonly V X = V.right, Y = V.up, Z = V.forward;
    const int Ink = 0x242137, Black = 0x151524, Steel = 0x605874, Zinc = 0x98909c;
    const int Oxide = 0x914544, Brass = 0xbd8861, Teal = 0x406671, Bone = 0xdfceae;
    const int Amber = 0xff783f, Gold = 0xffa15a, Pink = 0xff1977, Red = 0xff2340;
    const int Cyan = 0x28e4ff, Blue = 0x369eff, Violet = 0xc55fff;
    const float Pipe = -1, Wet = -2, Glass = -3, Sky = -4;
    const string Glyphs = "夢じゃない夜の果てでここにいるまたどか空酒猫珈琲電気街食堂階段路地星月光温泉湯営業中東京南口出口危険高圧注意横丁薬局音楽喫茶休憩所深海風雨駅花園新宿区配管立入禁止荘号室北閉店ラーメンコンビニ" +
                          "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-./+▲◆";

    public Quarter(AssetImportContext context, Material material, int seed)
    {
        _context = context;
        _material = material;
        _rng = new System.Random(seed);
        context.AddObjectToAsset("Quarter", _root);
        context.SetMainObject(_root);
    }

    float R(float lo = 0, float hi = 1) => Lerp(lo, hi, (float)_rng.NextDouble());
    int I(int count) => _rng.Next(count);
    int Metal() => I(5) switch { 0 => Ink, 1 => Steel, 2 => 0x493c52, 3 => 0x36415a, _ => 0x634d53 };
    static Color32 Tint(int c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

    void Finish(string name, Material material = null)
    {
        if (_vertices.Count == 0) return;
        var mesh = new Mesh { name = name };
        if (_vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(_vertices);
        mesh.SetNormals(_normals);
        mesh.SetColors(_colors);
        mesh.SetUVs(0, _panels);
        mesh.SetTriangles(_indices, 0);
        _context.AddObjectToAsset(name, mesh);
        var go = new GameObject(name);
        go.transform.SetParent(_root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material ? material : _material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        _vertices.Clear();
        _normals.Clear();
        _colors.Clear();
        _panels.Clear();
        _indices.Clear();
    }

    void Quad(V a, V b, V c, V d, int color, float mode = 0, int glyph = 0)
    {
        var n = V.Cross(d-a,b-a).normalized;
        var k = _vertices.Count;
        _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
        var tint = Tint(color);
        for (var i = 0; i < 4; i++)
        {
            _normals.Add(n);
            _colors.Add(tint);
        }
        _panels.Add(new(0,0,mode,glyph));
        _panels.Add(new(1,0,mode,glyph));
        _panels.Add(new(1,1,mode,glyph));
        _panels.Add(new(0,1,mode,glyph));
        _indices.Add(k); _indices.Add(k+2); _indices.Add(k+1);
        _indices.Add(k); _indices.Add(k+3); _indices.Add(k+2);
    }

    void Face(V p, V u, V v, int color, float mode = 0, int glyph = 0)
    {
        var a = p - (u+v)*.5f;
        Quad(a, a+u, a+u+v, a+v, color, mode, glyph);
    }

    void Box(V p, V u, V v, V w, int color, float mode = 0)
    {
        Face(p-w*.5f,u,v,color,mode);
        Face(p+w*.5f,-u,v,color,mode);
        Face(p-u*.5f,-w,v,color,mode);
        Face(p+u*.5f,w,v,color,mode);
        Face(p-v*.5f,u,-w,color,mode);
        Face(p+v*.5f,u,w,color,mode);
    }

    void Box(V p, float x, float y, float z, int color, float mode = 0)
      => Box(p, X*x, Y*y, Z*z, color, mode);

    void Beam(V a, V b, float width, int color, float depth = 0, float mode = 0)
    {
        var axis = (b-a).normalized;
        var side = V.Cross(axis, Abs(axis.y) < .99f ? Y : Z).normalized;
        Box((a+b)*.5f,side*width,V.Cross(axis,side)*(depth == 0 ? width : depth),b-a,color,mode);
    }

    void Tube(V a, V b, float r, int color, int sides = 8, float mode = Pipe, float endRadius = -1)
    {
        var axis = (b-a).normalized;
        var u = V.Cross(axis, Abs(axis.y) < .99f ? Y : Z).normalized;
        var v = V.Cross(axis,u);
        var r2 = endRadius < 0 ? r : endRadius;
        var d = u;
        for (var i = 1; i <= sides; i++)
        {
            var t = 2*PI*i/sides;
            var e = u*Cos(t) + v*Sin(t);
            Quad(a+d*r,b+d*r2,b+e*r2,a+e*r,color,mode);
            d = e;
        }
    }

    void Cable(V a, V b, float sag, float radius = .019f, int color = Black, int count = 16)
    {
        var prev = a;
        for (var i = 1; i <= count; i++)
        {
            var t = i/(float)count;
            var p = V.Lerp(a,b,t)-Y*(4*t*(1-t)*sag);
            Tube(prev,p,radius,color,5);
            prev = p;
        }
    }

    int _lampIndex;

    void LightAt(V p, int color, float power, float range)
    {
        var go = new GameObject($"Lamp {_lampIndex++:000} • {color:X6}");
        go.transform.SetParent(_root.transform, false);
        go.transform.localPosition = p;
        var lamp = go.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = range;
        lamp.intensity = power;
        lamp.color = Tint(color);
        Halo(p,range*.88f,range*.94f,color,Min(.052f,power*.017f));
    }

    void Letters(V p, V right, string text, float size, int color, float strength, bool vertical = false)
    {
        var pitch = vertical ? -Y * .95f : right * .8f;
        for (var i = 0; i < text.Length; i++)
        {
            var glyph = Glyphs.IndexOf(text[i]) + 1;
            if (glyph == 0) continue;
            var center = p + pitch*((i-(text.Length-1)*.5f)*size);
            Face(center,right*size,Y*size,color,strength,glyph);
        }
    }
}

} // namespace AfterRain.Editor
