using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace AfterRain.Editor {

// Regenerates the mesh assets from a deterministic seed. Run with Unity Pipeline.
public static class Canal
{
    const string Root = "Assets/AfterRain/";
    const string ScenePath = Root + "AfterRain.unity";
    static readonly V X = V.right, Y = V.up, Z = V.forward;
    static System.Random _rng;
    static float R(float a = 0, float b = 1) => Mathf.Lerp(a,b,(float)_rng.NextDouble());
    static int I(int n) => _rng.Next(n);
    static bool Chance(float p) => R() < p;
    static V P(float x, float y, float z) => new V(x,y,z);
    static V Dir(float a) => P(Cos(a),Sin(a),0);
    static Color C(int hex, float r = .54f) =>
        new Color(((hex>>16)&255)/255f, ((hex>>8)&255)/255f, (hex&255)/255f, r);
    static Color Tint(Color c, float s) => new Color(c.r*s,c.g*s,c.b*s,c.a);

    static readonly Color Iron = C(0x353642,.38f), Tar = C(0x1b1b25,.47f),
        Steel = C(0x646271,.35f), Tin = C(0x888584,.48f), Brass = C(0x9d6940,.36f),
        Paint = C(0x8c3c2f,.54f), Blue = C(0x355270), Bone = C(0xbaa895,.67f),
        Gold = C(0xffad59), Amber = C(0xff833a), Pink = C(0xff2784), Red = C(0xff293f),
        Aqua = C(0x2cdfff), Ice = C(0x8ebaff), Violet = C(0xc453ff);
    static readonly Color[] Patina = {C(0x6e6460),C(0x745554),C(0x6a7981),C(0x454959),
        C(0x5f6b6d),C(0x887567),C(0x7c7576),C(0x675051),C(0x536175)};
    static Color Metal() => Patina[I(Patina.Length)];
    static Material _mat, _wet, _mist;
    static readonly List<V> Vertices = new(), Normals = new();
    static readonly List<Color32> Colors = new();
    static readonly List<Vector4> Data = new();
    static readonly List<int> Indices = new();
    static readonly List<Color> Positions = new(), Intensities = new();
    static readonly byte[] Density = new byte[160*160*480];
    static int _tris;
    static Transform _parent;
    static string _group;
    static float _mode, _key;
    static readonly HashSet<string> Used = new();

    static void Vertex(V a,V n,Color c,float e,float u=0,float v=0)
    {
        Vertices.Add(a);
        Normals.Add(n);
        Colors.Add(c);
        Data.Add(new Vector4(_key+u,v,_mode!=0?_mode:e>0?1:0,e));
    }

    static void Tri(int a,int b,int c)
    {
        Indices.Add(a);
        Indices.Add(b);
        Indices.Add(c);
    }

    static void Quad(V a,V b,V c,V d,Color col,float e=0)
    {
        var n = V.Cross(b-a,c-a).normalized;
        var k = Vertices.Count;
        Vertex(a,n,col,e);
        Vertex(b,n,col,e);
        Vertex(c,n,col,e);
        Vertex(d,n,col,e);
        Tri(k,k+1,k+2);
        Tri(k,k+2,k+3);
    }

    static void Panel(V p,V right,V up,Color col,float e=0)
    {
        var a = p-(right+up)*.5f;
        var k=Vertices.Count;
        Quad(a,a+up,a+right+up,a+right,col,e);
        if (_mode!=0 || e>0) return;
        // Store metric face coordinates in the unused unlit/lettering channels.
        var w=right.magnitude*.5f;
        var h=up.magnitude*.5f;
        Data[k]   =new Vector4(-w,-h,-w,h);
        Data[k+1] =new Vector4(-w, h,-w,h);
        Data[k+2] =new Vector4( w, h,-w,h);
        Data[k+3] =new Vector4( w,-h,-w,h);
    }

    static void Obstacle(V p,V size)
    {
        var a=(p-size*.5f+P(8,0,4))*10;
        var b=(p+size*.5f+P(8,0,4))*10;
        int x0=Max(0,RoundToInt(a.x)), x1=Min(160,RoundToInt(b.x));
        int y0=Max(0,RoundToInt(a.y)), y1=Min(160,RoundToInt(b.y));
        int z0=Max(0,RoundToInt(a.z)), z1=Min(480,RoundToInt(b.z));
        if (x1<=x0 || y1<=y0) return;
        for (var z=z0;z<z1;z++)
            for (var y=y0;y<y1;y++)
                Array.Fill(Density,(byte)255,(z*160+y)*160+x0,x1-x0);
    }

    static void Cuboid(V p,V a,V b,V c,Color col,float e=0)
    {
        Panel(p-c*.5f,a,b,col,e);
        Panel(p+c*.5f,-a,b,col,e);
        Panel(p+a*.5f,c,b,col,e);
        Panel(p-a*.5f,-c,b,col,e);
        Panel(p+b*.5f,a,c,col,e);
        Panel(p-b*.5f,a,-c,col,e);
    }

    static void Box(V p,float w,float h,float d,Color col,float e=0)
    {
        Cuboid(p,X*w,Y*h,Z*d,col,e);
        if (_mode==0 && e==0 && w>=.05f && h>=.05f && d>=.05f)
            Obstacle(p,P(w,h,d));
    }

    static void Rod(V a,V b,float rad,Color col,int sides=8,float e=0,float end=-1)
    {
        var dir=(b-a).normalized;
        if (dir==V.zero) return;
        var u=V.Cross(dir,Abs(dir.y)>.9f?Z:Y).normalized;
        var v=V.Cross(dir,u);
        var k=Vertices.Count;
        if (end<0) end=rad;
        for (var i=0;i<sides;i++)
        {
            float t=2*PI*i/sides;
            var n=u*Cos(t)+v*Sin(t);
            var m=(n+dir*((rad-end)/(b-a).magnitude)).normalized;
            Vertex(a+n*rad,m,col,e);
            Vertex(b+n*end,m,col,e);
            int j=k+2*i, next=k+2*((i+1)%sides);
            Tri(j,next,j+1);
            Tri(j+1,next,next+1);
            if (i>1)
            {
                Tri(k,j,j-2);
                Tri(k+1,j-1,j+1);
            }
        }
    }

    static void Line(V a,V b,float r,Color c,float e=0) => Rod(a,b,r,c,6,e);

    static void Ring(V o,V u,V v,float radius,float r,Color c,float e=0,int count=24)
    {
        var a=o+radius*u;
        for (var i=1;i<=count;i++)
        {
            float t=i*2*PI/count;
            var b=o+radius*(u*Cos(t)+v*Sin(t));
            Line(a,b,r,c,e);
            a=b;
        }
    }

    static void Wire(V a,V b,float sag,float r,Color c,int count=15)
    {
        var p=a;
        for (var i=1;i<=count;i++)
        {
            float t=(float)i/count;
            var q=V.Lerp(a,b,t)-Y*(4*t*(1-t)*sag);
            Line(p,q,r,c);
            p=q;
        }
    }

    static void Lamp(V p,Color c,float intensity,float range,float area=.45f)
    {
        Positions.Add(new Color(p.x,p.y,p.z,1/(range*range)));
        Intensities.Add(new Color(c.r*c.r*intensity,c.g*c.g*intensity,c.b*c.b*intensity,area*area));
    }

    const string Kana = "夜の果て夢じゃないここにいる酒場空工またどかで猫路地東口雨電気街屋台中華食堂氷音楽出口市場珈琲月見通り営餃子階段立入禁止危険注意高圧湯";

    static void Stencil(V p,V right,V up,int id,Color col,float e,bool latin=false)
    {
        int stride=latin?4:16;
        float w=latin?512:128,h=latin?176:128;
        float pad=latin?8:1;
        float u=(id%stride*w+pad)/2048;
        float v=((latin?1344:1984)-id/stride*(latin?178:128)-h/2+pad)/2048;
        float u1=u+(w-pad*2)/2048, v1=v+(h-pad*2)/2048;
        var n=V.Cross(up,right).normalized;
        var a=p-(right+up)*.5f;
        var k=Vertices.Count;
        _mode=2;
        Vertex(a,n,col,e,u,v);
        Vertex(a+up,n,col,e,u,v1);
        Vertex(a+up+right,n,col,e,u1,v1);
        Vertex(a+right,n,col,e,u1,v);
        Tri(k,k+1,k+2);
        Tri(k,k+2,k+3);
        _mode=0;
    }

    static void Type(V p,V right,V up,string text,float size,Color c,float e,bool vertical=true)
    {
        for (int i=0;i<text.Length;i++)
        {
            var q=p+(vertical?-up:right)*size*(i-(text.Length-1)*.5f);
            Stencil(q,right*size,up*size,Kana.IndexOf(text[i]),c,e);
        }
    }

    // Asset creation and scene assembly
    static T Asset<T>(string name,Func<T> make) where T:UnityEngine.Object
    {
        var path=Root+name;
        var o=AssetDatabase.LoadAssetAtPath<T>(path);
        if (o==null)
        {
            o=make();
            AssetDatabase.CreateAsset(o,path);
        }
        return o;
    }

    static Transform Child(Transform parent,string name)
    {
        Transform t=parent?parent.Find(name):GameObject.Find(name)?.transform;
        if (!t)
        {
            t=new GameObject(name).transform;
            t.SetParent(parent,false);
            Undo.RegisterCreatedObjectUndo(t.gameObject,"After Rain");
        }
        return t;
    }

    static T Part<T>(Transform t) where T:Component =>
        t.TryGetComponent<T>(out var c) ? c : Undo.AddComponent<T>(t.gameObject);

    static void StartGroup(string name)
    {
        _parent=Child(null,name);
        _group=name;
    }

    static void Flush(string name,bool water=false,bool haze=false)
    {
        if (Vertices.Count==0) return;
        var key=_group+" - "+name;
        if (!Used.Add(key)) throw new InvalidOperationException(key);
        var m=Asset("Geometry/"+key+".asset",()=>new Mesh());
        m.Clear();
        m.name=key;
        m.indexFormat=Vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        m.SetVertices(Vertices);
        m.SetNormals(Normals);
        m.SetColors(Colors);
        m.SetUVs(0,Data);
        m.SetTriangles(Indices,0);
        EditorUtility.SetDirty(m);
        void Draw(Transform t)
        {
            Part<MeshFilter>(t).sharedMesh=m;
            var mr=Part<MeshRenderer>(t);
            mr.sharedMaterial=haze?_mist:water?_wet:_mat;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            mr.lightProbeUsage=LightProbeUsage.Off;
            mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        var main=Child(_parent,name);
        Draw(main);
        if (!water && !haze)
        {
            var mirror=Child(main,"Reflection");
            mirror.localScale=P(1,-1,1);
            Draw(mirror);
        }
        _tris+=Indices.Count/3;
        Vertices.Clear();
        Normals.Clear();
        Colors.Clear();
        Data.Clear();
        Indices.Clear();
    }

    static Texture2D Grain()
    {
        const int dim=512;
        var tex=new Texture2D(dim,dim,TextureFormat.RGBA32,true,true);
        var pixels=new Color32[dim*dim];
        for (int i=0;i<pixels.Length;i++) pixels[i]=new Color32((byte)I(256),0,0,(byte)I(256));
        for (int scale=8;scale<=512;scale*=2)
        {
            var table=new float[scale*scale];
            for (int i=0;i<table.Length;i++) table[i]=R(-1,1);
            float Sample(int x,int y) => table[(x%scale)+(y%scale)*scale];
            for (int y=0;y<dim;y++)
            for (int x=0;x<dim;x++)
            {
                float u=(float)x/dim*scale,v=(float)y/dim*scale;
                int a=(int)u,b=(int)v;
                float s=SmoothStep(0,1,u-a),t=SmoothStep(0,1,v-b);
                var f=Mathf.Lerp(Mathf.Lerp(Sample(a,b),Sample(a+1,b),s),
                                 Mathf.Lerp(Sample(a,b+1),Sample(a+1,b+1),s),t);
                int k=y*dim+x;
                var c=pixels[k];
                c.g=(byte)Clamp((scale==8?128:c.g)+f*76*Pow(8f/scale,.41f),0,255);
                c.b=(byte)Clamp((scale==8?128:c.b)+f*22*Pow(scale/8f,.37f),0,255);
                pixels[k]=c;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    static void Textures()
    {
        _rng=new System.Random(119);
        var noise=Asset("Art/Weather.asset",Grain);
        var ink=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/Letterpress.png");
        var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"Art/Letterpress.png");
        if (importer.sRGBTexture || importer.maxTextureSize!=2048)
        {
            importer.sRGBTexture=false;
            importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.anisoLevel=8;
            importer.SaveAndReimport();
        }
        _mat=Asset("Art/Patina.mat",()=>new Material(Shader.Find("After Rain/Canal")));
        _wet=Asset("Art/Pavement.mat",()=>new Material(Shader.Find("After Rain/Puddles")));
        _mat.SetTexture("_Grain",noise);
        _wet.SetTexture("_Grain",noise);
        _mist=Asset("Art/Vapour.mat",()=>new Material(Shader.Find("After Rain/Aerosol")));
        _mist.SetTexture("_Grain",noise);
        EditorUtility.SetDirty(_mist);
        _mat.SetTexture("_Ink",ink);
        EditorUtility.SetDirty(_mat);
        EditorUtility.SetDirty(_wet);
    }

    static void Illuminate()
    {
        var grid=Asset("Art/Occluders.asset",()=>new Texture3D(160,160,480,TextureFormat.R8,true));
        grid.wrapMode=TextureWrapMode.Clamp;
        grid.filterMode=FilterMode.Trilinear;
        grid.SetPixelData(Density,0);
        grid.Apply();
        EditorUtility.SetDirty(grid);
        var strip=Asset("Art/Lamps.asset",()=>new Texture2D(128,2,TextureFormat.RGBAFloat,false,true));
        for (int i=0;i<Positions.Count;i++)
        {
            strip.SetPixel(i,0,Positions[i]);
            strip.SetPixel(i,1,Intensities[i]);
        }
        strip.Apply();
        EditorUtility.SetDirty(strip);
        _mat.SetTexture("_Blocks",grid);
        _mat.SetTexture("_Lights",strip);
        _mat.SetFloat("_LampCount",Positions.Count);
        _wet.SetTexture("_Lights",strip);
        _wet.SetFloat("_LampCount",Positions.Count);
    }

    static T Effect<T>(VolumeProfile p) where T:VolumeComponent
    {
        if (!p.TryGet<T>(out var c))
        {
            c=p.Add<T>();
            c.name=typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c,p);
        }
        EditorUtility.SetDirty(c);
        return c;
    }

    static Camera Rig()
    {
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=C(0x404d70);
        var t=Child(null,"01   Midnight");
        var moon=Part<Light>(Child(t,"Sky light"));
        moon.type=LightType.Directional;
        moon.transform.rotation=Q.Euler(48,-138,0);
        moon.color=C(0x7096ff);
        moon.intensity=.48f;
        var camera=Part<Camera>(Child(t,"Main Camera"));
        camera.tag="MainCamera";
        var views=Part<Viewpoints>(camera.transform);
        views.Shots=new[]
        {
            new Viewpoints.Shot("Market stairs",P(.51f,1.44f,-5.12f),-8,-5.7f,55),
            new Viewpoints.Shot("Over the viaduct",P(-2.46f,13.15f,.14f),21,9.1f,54),
            new Viewpoints.Shot("Cat bar",P(-.44f,1.29f,1.28f),-8,3,54),
            new Viewpoints.Shot("Last stop",P(.66f,1.65f,50.83f),-8.5f,-7.1f,68)
        };
        views.Cut(0);
        EditorUtility.SetDirty(views);
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=C(0x1f2953);
        camera.nearClipPlane=.075f;
        camera.farClipPlane=480;
        camera.allowHDR=true;
        camera.cullingMask=-1;
        var data=camera.GetUniversalAdditionalCameraData();
        data.requiresColorOption=CameraOverrideOption.On;
        data.requiresDepthOption=CameraOverrideOption.On;
        data.stopNaN=true;
        data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        data.volumeLayerMask=1;
        var v=Part<Volume>(Child(t,"Film stock"));
        v.isGlobal=true;
        v.priority=5;
        var profile=Asset("Art/Midnight.asset",ScriptableObject.CreateInstance<VolumeProfile>);
        v.sharedProfile=profile;
        var bloom=Effect<Bloom>(profile);
        bloom.threshold.Override(.8f);
        bloom.intensity.Override(.76f);
        bloom.scatter.Override(.865f);
        bloom.highQualityFiltering.Override(true);
        var tone=Effect<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.ACES);
        var grade=Effect<ColorAdjustments>(profile);
        grade.contrast.Override(2);
        grade.postExposure.Override(.42f);
        grade.saturation.Override(-4);
        var vignette=Effect<Vignette>(profile);
        vignette.intensity.Override(.24f);
        vignette.smoothness.Override(.54f);
        EditorUtility.SetDirty(profile);
        return camera;
    }

    // Steelwork, bridge decking and exterior circulation
    static void Rail(V a,V b,float height=1.04f,int bays=5,bool infill=false)
    {
        var y=Y*height;
        var dir=(b-a).normalized;
        for (int i=0;i<=bays;i++)
        {
            var p=V.Lerp(a,b,(float)i/bays);
            Rod(p,p+y,.037f,Iron);
            Rod(p,p+Y*.14f,.062f,Steel);
            Rod(p+y*.84f,p+y*.9f,.052f,Brass);
        }
        Line(a+y-dir*.1f,b+y+dir*.1f,.046f,Steel);
        Line(a+y*.54f,b+y*.54f,.022f,Iron);
        Line(a+y*.13f,b+y*.13f,.034f,Iron);
        if (infill)
        {
            for (int i=1;i<bays*6;i++)
            {
                var p=V.Lerp(a,b,(float)i/(bays*6));
                Line(p+y*.13f,p+y*.93f,.009f,Iron);
            }
        }
    }

    static void Bridge(float z,float floor,float depth,float tilt)
    {
        V B(float x,float y,float dz) => P(x,y+floor+x*tilt,z+dz);
        var half=depth*.5f;
        var axis=P(1,tilt,0);
        Cuboid(B(0,-.145f,0),axis*11,Y*.29f,Z*depth,Iron);
        for (int sign=-1;sign<=1;sign+=2)
        {
            float a=sign*half;
            var m=B(0,-.305f,a);
            Cuboid(m,axis*10.6f,Y*.56f,Z*.105f,Metal());
            foreach (var dy in new[]{-.285f,.27f})
                Cuboid(m+Y*dy,axis*11,Y*.08f,Z*.27f,Iron);
            for (int i=-7;i<=7;i++)
            {
                var p=m+axis*(i*.69f);
                Box(p,.063f,.54f,.22f,Iron);
                Box(p,.15f,.47f,.154f,Steel);
                for (int j=-1;j<=1;j+=2)
                    Rod(p+Y*(j*.17f),p+Y*(j*.17f)-Z*.115f,.035f,Tar,6);
            }
            Rail(B(-5,0,a),B(5,0,a),1.08f,8);
            for (int s=-1;s<=1;s+=2)
            {
                var p=B(4.48f*s,-.56f,a);
                var q=B(2.76f*s,-.56f,a);
                for (int j=-1;j<=1;j+=2)
                {
                    var t=p-Y*(1.45f+.18f*j);
                    Line(t,q+Y*(j*.09f),.094f,Iron);
                    Box(t,.42f,.39f,.28f,Steel);
                }
                Line(p-Y*.99f,p-X*s*.49f-Y*.03f,.055f,Steel);
            }
            for (int k=0;k<3;k++)
            {
                var d=Y*(.14f*k-.17f)+Z*(sign*.17f);
                Line(m-axis*5+d,m+axis*5+d,k==0?.061f:.026f,k==1?Paint:Iron);
                for (int j=-4;j<=4;j++)
                    Line(m+axis*j+d,m+axis*(j+.064f)+d,k==0?.078f:.038f,Steel);
            }
        }
        for (int i=-7;i<=7;i++)
        {
            var p=B(i*.66f,-.345f,0);
            Box(p,.105f,.28f,depth,Iron);
            Box(p-Y*.14f,.19f,.05f,depth,Steel);
        }
        for (int i=-1;i<=1;i+=2)
        {
            var p=B(i*3.37f,-.65f,-half*.75f);
            Box(p,.8f,.13f,.21f,Tar);
            Line(p-X*.33f-Y*.08f,p+X*.33f-Y*.08f,.035f,Gold,6);
            Lamp(p-Y*.18f,Amber,3,3.75f);
        }
        Wire(B(-4,-.54f,-half),B(3.2f,-.52f,-half),.39f,.019f,Tar);
        Wire(B(-3,-.52f,-half),B(1.3f,-.52f,-half),.3f,.013f,Tar);
    }

    static void Approach(float x,float z,float y,float width,int count,int sign)
    {
        const float rise=.178f,run=.211f;
        V Step(float i) => P(x+run*sign*i,y+rise*i,z);
        void StepBox(V p,float w,float h,float d,Color c) => Box(p,d,h,w,c);
        var a=Step(0);
        var b=Step(count);
        for (var i=1;i<=count;i++)
        {
            var p=Step(i);
            StepBox(p-Y*.04f,width,.08f,run+.015f,Steel);
            StepBox(p-X*(sign*.1f)-Y*.098f,width,.166f,.038f,Iron);
            StepBox(p-X*(sign*.103f)-Y*.015f,width+.025f,.041f,.046f,i%4==1?Brass:Tin);
            for (int k=0;k<4;k++)
                StepBox(p+X*((k-1.5f)*.045f)+Y*.003f,width-.05f,.007f,.026f,Tar);
            for (int k=-1;k<=1;k+=2)
            {
                var f=p-Z*(k*(width*.5f+.025f))-Y*.08f;
                Rod(f,f-Z*k*.069f,.026f,Steel,6);
            }
        }
        for (int i=-1;i<=1;i+=2)
        {
            var edge=-Z*(i*(width*.5f+.04f));
            var vector=b-a;
            var m=(a+b)*.5f+edge;
            Cuboid(m,Z*.088f,Y*.355f,vector,Iron);
            Cuboid(m-Y*.164f,Z*.13f,Y*.052f,vector,Steel);
            Cuboid(m+Y*.182f,Z*.125f,Y*.042f,vector,Steel);
            Rail(a+edge+Y*.17f,b+edge+Y*.17f,.915f,5);
            for (int j=0;j<6;j++)
            {
                var post=V.Lerp(a,b,j/5f)+edge;
                Rod(post+Y*.79f,post+Y*.862f,.041f,Paint,8);
                if (j%2==0)
                    Rod(post+Y*.26f,post+Y*.36f,.042f,Gold,8,1.4f);
            }
            var landing=b+X*sign*.79f;
            StepBox(landing+edge-Y*.15f,.125f,.37f,1.67f,Steel);
            Rail(b+edge,b+edge+X*sign*1.56f,1.06f,2);
            Line(a+edge+Y*.26f,a+edge-Y*.08f,.055f,Tar);
            for (var j=1;j<=3;j++)
            {
                var p=Step(count*j/3f)+edge-Y*.2f;
                var g=P(p.x,y,p.z);
                StepBox((p+g)*.5f,.106f,p.y-y,.145f,Steel);
                StepBox(g+Y*.13f,.18f,.26f,.21f,Iron);
                if (j>1) Line(g+Y*.24f,Step((j-1)*count/3f)+edge-Y*.22f,.056f,Iron);
            }
        }
        StepBox(b+X*sign*.79f-Y*.128f,width+.09f,.235f,1.64f,Iron);
        for (int i=0;i<8;i++)
            StepBox(b+X*(sign*(.1f+i*.2f)),width,.032f,.186f,Steel);
    }

    // Sheet metal and recessed windows
    static void Window(int side,float wall,float z,float y,float w,float h,bool lit)
    {
        V T(float d,float b,float a) => P((wall-d)*side,y+b,z+a);
        var trim=Chance(.72f)?Iron:Steel;
        var c=Chance(.85f)?Gold:Ice;
        Box(T(.065f,0,0),.13f,h+.22f,w+.2f,trim);
        Box(T(.14f,0,0),.05f,h,w,Tar);
        int panes=Max(2,RoundToInt(w/.55f));
        var basePower=lit?R(.73f,3.76f):.025f;
        if (c==Ice) basePower*=.42f;
        for (int j=0;j<panes;j++)
        {
            var len=w/panes;
            float a=(j+.5f)*len-w/2;
            Box(T(.167f,0,a),.018f,h-.06f,len-.045f,lit?c:Ice,basePower*R(.28f,1.1f));
            if (Chance(.38f))
            {
                float bh=R(.17f,.62f)*h;
                Box(T(.19f,h*.5f-bh*.5f,a),.019f,bh,len-.035f,trim);
                for (int k=0;k<bh/.08f;k++)
                    Box(T(.203f,h*.5f-.08f*k,a),.01f,.018f,len-.035f,Tar);
            }
            if (lit && Chance(.33f))
                Box(T(.19f,-h*.39f,a),.018f,h*.21f,len*.53f,Iron);
        }
        Box(T(.199f,h*.23f,0),.065f,.042f,w,trim);
        for (int i=0;i<3;i++)
        {
            float offset=i*.12f-.43f;
            Box(T(.224f,h*offset,0),.049f,.024f,w,Iron);
        }
        for (int i=-1;i<=1;i+=2)
            Box(T(.226f,-.3f*h,i*.32f*w),.066f,.37f*h,.042f,Iron);
        Box(T(.205f,-h*.5f-.04f,0),.38f,.106f,w+.35f,Tin);
        Box(T(.22f,h*.5f+.13f,0),.44f,.071f,w+.43f,trim);
        if (lit && z<32 && Chance(.53f)) Lamp(T(.43f,0,0),c,basePower*.7f,3.45f,.69f);
    }

    static void Vent(int s,float wall,float z,float y,float scale)
    {
        V T(float d,float b,float a) => P((wall-scale*d)*s,y+scale*b,z+scale*a);
        var col=Chance(.64f)?Tin:Steel;
        Box(T(.29f,0,0),.46f*scale,.77f*scale,1.09f*scale,col);
        foreach (int k in new[]{-1,1})
        {
            Box(T(.28f,-.43f,.37f*k),scale*.64f,scale*.064f,scale*.073f,Iron);
            Line(T(.07f,-.76f,.37f*k),T(.5f,-.44f,.37f*k),.026f*scale,Iron);
        }
        Rod(T(.515f,0,-.125f),T(.545f,0,-.125f),scale*.339f,Tar,20);
        for (int k=0;k<5;k++)
        {
            var dir=P(0,Sin(k*1.257f),Cos(k*1.257f));
            var a=T(.56f,0,-.125f);
            var b=a+dir*.258f*scale;
            Rod(a,b,.039f*scale,Steel,5,0,.089f*scale);
        }
        Rod(T(.554f,0,-.125f),T(.638f,0,-.125f),.07f*scale,Iron,12);
        for (int k=1;k<=5;k++)
            Ring(T(.646f,0,-.125f),Y,Z,scale*.067f*k,.009f*scale,Iron,0,16);
        for (int k=-1;k<=1;k+=2)
            Line(T(.65f,-.24f,-.125f-k*.24f),T(.65f,.24f,-.125f+k*.24f),.012f*scale,Iron);
        for (int k=-4;k<=4;k++)
            Box(T(.525f,k*.056f,.386f),.016f*scale,.02f*scale,.182f*scale,Iron);
        Box(T(.536f,.295f,.386f),.021f*scale,.061f*scale,.183f*scale,Paint);
        Wire(T(.24f,-.32f,.49f),T(.1f,-.62f,.95f),.37f,.033f*scale,Tar);
    }

    static void Service(int s,float wall,float z,float y)
    {
        V T(float d,float b,float a) => P((wall-d)*s,y+b,z+a);
        var paint=Metal();
        Box(T(.082f,1.26f,0),.21f,2.52f,1.7f,Iron);
        Box(T(.197f,1.26f,0),.044f,2.37f,1.52f,paint);
        foreach (int j in new[]{-1,1})
        {
            Box(T(.227f,1.22f,j*.688f),.037f,2.26f,.038f,Steel);
            for (int k=0;k<3;k++)
                Box(T(.25f,.26f+k*.91f,j*.69f),.068f,.17f,.13f,Iron);
        }
        Box(T(.245f,1.28f,.455f),.05f,.44f,.135f,Iron);
        Line(T(.34f,1.13f,.455f),T(.34f,1.43f,.455f),.031f,Tin);
        for (int k=0;k<2;k++)
            Line(T(.24f,1.13f+k*.3f,.455f),T(.34f,1.13f+k*.3f,.455f),.031f,Steel);
        for (int k=0;k<8;k++)
            Box(T(.232f,.29f+.049f*k,0),.046f,.024f,.98f,Iron);
        Box(T(.23f,1.93f,0),.028f,.29f,.88f,Tar);
        Stencil(T(.25f,1.93f,0),-Z*s*.75f,Y*.246f,Chance(.5f)?3:9,Bone,.28f,true);
    }

    // Shopfronts
    static void Canopy(int s,float wall,float z,float y,float width,float depth,Color c)
    {
        V T(float u,float v)
        {
            float a=u*width;
            float droop=Sin(PI*u)*Sin(PI*v)*.26f+Sin(u*PI)*v*.09f;
            float fold=.021f*Sin(45*u+v*3)+.016f*Sin(23*u-2*v)+.012f*Sin(113*u+v)+.04f*Sin(8*u);
            return P((wall-v*depth)*s,y-v*.48f-droop+fold,z+a-width/2);
        }
        for (int i=0;i<40;i++)
        {
            float u=i/40f,f=u+.025f;
            var color=Tint(c,i%10==0?.74f:R(.91f,1.04f));
            for (int j=0;j<6;j++)
            {
                float v=j/6f,g=(j+1)/6f;
                var a=T(u,v); var b=T(f,v); var d=T(u,g); var e=T(f,g);
                Quad(a,b,e,d,color);
                Quad(d,e,b,a,color);
            }
            var l=T(u,1); var r=T(f,1);
            float drop=.135f+.03f*Sin(u*50);
            Quad(l,l-Y*drop,r-Y*drop,r,c);
            Quad(r,r-Y*drop,l-Y*drop,l,c);
            Line(l-Y*drop,r-Y*drop,.011f,Iron);
        }
        for (int i=0;i<3;i++)
        {
            var a=T(.5f*i,0)-Y*.09f; var b=T(.5f*i,1)-Y*.09f;
            Line(a,b,.032f,Steel);
            Line(a-Y*1.11f,b,.029f,Iron);
            Box(a-Y*1.11f,.16f,.19f,.12f,Iron);
        }
        Line(T(0,1)-Y*.12f,T(1,1)-Y*.12f,.033f,Iron);
    }

    static void Shop(int s,float wall,float z,float y,float w,bool red)
    {
        V T(float d,float b,float a) => P((wall-d)*s,y+b,z+a);
        var paint=red?Paint:Blue;
        var timber=C(0x723a24,.56f);
        Box(T(.11f,1.38f,0),.22f,2.76f,w,Tar);
        Box(T(.21f,1.27f,0),.1f,2.5f,w-.21f,Amber,1.65f);
        var panes=RoundToInt(w/.52f);
        for (int i=0;i<panes;i++)
        {
            var a=(i+.5f)*w/panes-w*.5f;
            Box(T(.28f,1.42f,a),.048f,2.22f,w/panes-.057f,Gold,R(1.3f,4.5f));
            Box(T(.368f,1.33f,a-w/panes*.5f),.16f,2.58f,.071f,timber);
            Box(T(.38f,.37f,a),.105f,.72f,w/panes-.041f,timber);
            for (int j=-1;j<=1;j+=2)
                Box(T(.35f,1.55f,a+.13f*j),.075f,1.62f,.022f,Brass);
            if (i>=panes/2)
            {
                var p=T(.478f,1.03f,a);
                Box(p,.41f,.079f,w/panes,timber);
                for (int k=-1;k<=1;k++)
                {
                    float h=R(.15f,.39f);
                    var b=p+Z*.117f*k+Y*.034f;
                    var c=Chance(.5f)?Iron:C(0x324631);
                    Rod(b,b+Y*h,.049f,c);
                    Rod(b+Y*h,b+Y*(h+.088f),.021f,c);
                    Rod(b+Y*.047f,b+Y*.117f,.05f,Bone);
                }
            }
        }
        for (int i=0;i<3;i++)
            Box(T(.419f,.74f+i*.723f,0),.085f,.059f,w,timber);
        for (int i=-1;i<=1;i+=2)
        {
            var a=i*w*.5f;
            Box(T(.29f,1.35f,a),.43f,2.71f,.17f,Iron);
            Box(T(.53f,1.37f,a),.065f,2.68f,.057f,Brass);
            Box(T(.41f,.26f,a),.32f,.52f,.23f,Steel);
        }
        Box(T(.357f,2.51f,0),.47f,.37f,w+.21f,timber);
        Box(T(.44f,.076f,0),.94f,.15f,w+.24f,Steel);
        Box(T(.785f,.137f,0),.32f,.047f,w+.18f,Iron);
        var chars=red?"酒場月見":"中華食堂";
        for (int i=0;i<5;i++)
        {
            var a=(2-i)*s*w*.182f;
            var p=T(.65f,2.116f,a);
            var drop=R(.54f,.64f);
            var u=-Z*s*(w*.182f-.026f);
            var v=(Y+X*s*.066f)*drop;
            Cuboid(p,u,v,X*s*.022f,paint);
            if (i<4) Stencil(p-X*s*.022f,-Z*s*.39f,Y*.39f,Kana.IndexOf(chars[i]),Bone,.68f);
        }
        Line(T(.68f,2.46f,-w*.53f),T(.68f,2.46f,w*.53f),.036f,Steel);
        Canopy(s,wall,z,y+3.16f,w+.28f,1.39f,red?C(0xb53c20):C(0x275068));
        Box(T(1.07f,2.575f,0),.24f,.145f,1.73f,Iron);
        Line(T(1.07f,2.48f,-.77f),T(1.07f,2.48f,.77f),.049f,Gold,8);
        Lamp(T(1.01f,2.28f,0),Gold,9.8f,4.5f,.62f);
        Lamp(T(.95f,1.13f,-.85f),Amber,6.4f,4.25f,.54f);
        var o=T(1.08f,1.93f,w*.395f);
        Line(o,o+Y*.78f,.021f,Tar);
        for (int i=-6;i<=6;i++)
        {
            float r=.2f*Sqrt(1-i*i*.018f);
            Rod(o+Y*(i*.05f-.022f),o+Y*(i*.05f+.022f),r,red?Red:Amber,16,1.94f);
            Rod(o+Y*(i*.05f-.025f),o+Y*(i*.05f-.022f),r+.001f,red?Red:Amber,16,.39f);
        }
        Stencil(o-Z*.211f,X*.244f,Y*.295f,Kana.IndexOf(red?'酒':'食'),Tar,.028f);

        for (int i=-1;i<=1;i+=2)
            Rod(o+Y*(i*.302f),o+Y*(i*.382f),.106f,Tar,12);
    }

    static void Cat(V p,float width,Color c,float power)
    {
        var points=new[]{(-.44f,.01f),(-.39f,.18f),(-.41f,.39f),(-.35f,.426f),
            (-.192f,.305f),(0,.316f),(.192f,.305f),(.35f,.426f),(.41f,.39f),
            (.39f,.18f),(.44f,.01f),(.4f,-.147f),(.262f,-.258f),(0,-.28f),(-.262f,-.258f),
            (-.4f,-.147f),(-.44f,.01f)};
        V A(float x,float y) => p+P(x,y,0)*width;
        for (int i=1;i<points.Length;i++)
        {
            var (x,y)=points[i-1];
            var (u,v)=points[i];
            Line(A(x,y),A(u,v),width*.012f,c,power);
        }
        for (int i=-1;i<=1;i+=2)
        {
            Ring(A(i*.195f,.049f),X,Y*1.35f,.033f*width,.012f*width,c,power,10);
            Line(A(i*.32f,-.046f),A(i*.506f,-.014f),width*.012f,c,power);
            Line(A(i*.33f,-.096f),A(i*.49f,-.15f),width*.012f,c,power);
            Line(A(0,-.04f),A(i*.049f,-.095f),width*.011f,c,power);
            Line(A(i*.049f,-.095f),A(i*.097f,-.065f),width*.011f,c,power);
        }
    }

    static void Sign(int s,float x,float z,float y,string text,float w,Color c,bool cat=false)
    {
        float h=cat?w*1.62f:text.Length*w*.755f+.37f;
        var p=P(x*s,y,z);
        var back=Tint(c,.235f);
        Box(p,w+.116f,h+.13f,.32f,Tar);
        Box(p-Z*.08f,w+.048f,h+.076f,.22f,Steel);
        Box(p-Z*.17f,w,h,.08f,back);
        Box(p-Z*.214f,w*.94f,h-.07f,.012f,c,.086f);
        for (int i=-1;i<=1;i+=2)
        {
            var top=p+Y*i*(h*.5f-.117f);
            var side=p+X*i*(w*.5f-.049f);
            Line(top-Z*.24f-X*(w*.5f-.05f),top-Z*.24f+X*(w*.5f-.05f),.012f,c,2.4f);
            Line(side-Z*.24f-Y*(h*.5f-.117f),side-Z*.24f+Y*(h*.5f-.117f),.012f,c,2.4f);
            for (int j=-1;j<=1;j+=2)
                Box(top+X*j*(w*.5f+.053f),.075f,.173f,.433f,Iron);
            var mount=P(s*4.8f,top.y,z);
            Line(top,mount,.069f,Steel);
            Line(top+X*(s*.19f),mount+Y*i*.36f,.04f,Iron);
            Box(mount,.34f,.68f,.26f,Iron);
        }
        if (cat)
        {
            Cat(p-Z*.275f+Y*w*.273f,w*.806f,c,6.8f);
            Stencil(p-Z*.26f-Y*w*.421f,X*w*.96f,Y*w*.351f,0,c,7,true);
            Line(p-Z*.26f-Y*w*.15f-X*w*.394f,p-Z*.26f-Y*w*.15f+X*w*.394f,.011f,c,4);
        }
        else Type(p-Z*.26f,X,Y,text,w*.751f,Color.Lerp(c,Color.white,.41f),5.4f);
        Lamp(p-Z*.69f,c,9,5.73f,.97f);
        Lamp(p-X*s*(w*.5f+.19f),c,10.2f,5.57f,.89f);
        if (z<24) Lamp(p+X*s*(w*.5f+.19f),c,4.4f,3.71f,.93f);
        Wire(p+Y*(h*.47f),P(s*4.65f,y+h*.5f+.4f,z+.81f),.55f,.021f,Tar);
    }

    static void Riser(int s,float wall,float z,float h,float radius,Color col)
    {
        var p=P((wall-radius-.075f)*s,0,z);
        Rod(p,p+Y*h,radius,col,12);
        for (float y=.38f;y<h;y+=2.67f)
        {
            var a=p+Y*y;
            Rod(a,a+Y*.119f,radius+.03f,Iron,10);
            Rod(a+Y*.012f,a+Y*.093f,radius+.036f,Steel,10);
            Box(a+X*s*radius,.23f,.088f,radius*3,Iron);
        }
        Rod(p+Y*h,p+Y*h+X*s*.62f,radius,col);
    }

    static void Block(int s,int index,float z,float w,int floors)
    {
        float wall=R(4.43f,4.9f);
        if (s<0 && index==0) wall=7.54f;
        float h=floors*3.18f;
        var finish=Metal();
        V T(float d,float b,float a) => P((wall-d)*s,b,z+a);
        Box(T(-3.5f,h*.5f,0),7,h,w-.046f,finish);
        for (var j=0;j<floors;j++)
        {
            float y=j*3.18f;
            var panels=RoundToInt(w/1.45f);
            for (int k=0;k<panels;k++)
            {
                var a=((k+.5f)/panels-.5f)*w;
                var p=T(.032f,y+1.57f,a);
                Box(p,.067f,3.105f,w/panels-.026f,Tint(finish,R(.77f,1.16f)));
                for (int t=-1;t<=1;t+=2)
                {
                    Box(p+Z*(t*(w/panels*.5f-.046f))-X*s*.046f,.044f,3.095f,.034f,Steel);
                    if (index<4)
                    for (int r=-1;r<=1;r++)
                    {
                        var bolt=p+Y*(r*1.33f)+Z*(t*(w/panels*.5f-.099f));
                        Rod(bolt,bolt-X*s*.094f,.021f,Iron,5);
                    }
                }
            }
            Box(T(.08f,y+.124f,0),.34f,.222f,w,Iron);
            Box(T(.146f,y+.217f,0),.297f,.038f,w,Steel);
            if (j>0)
            {
                Line(T(.31f,y+.092f,-w*.5f),T(.31f,y+.092f,w*.5f),.064f,Tar);
                for (int k=-2;k<=2;k++)
                    Box(T(.314f,y+.096f,k*.973f),.145f,.16f,.058f,Steel);
            }
            bool cafe=(s==-1 && index==0 && j==1) ||
                (j==0 && ((s==1 && (index==1 || index==3 || index==6)) ||
                          (s==-1 && (index==2 || index==4 || index==7))));
            if (cafe)
            {
                Shop(s,wall,z,y,Min(3.96f,w-.72f),Chance(.62f));
            }
            else if (j==0)
            {
                Service(s,wall,z-.7f,0);
                Vent(s,wall,z+1.18f,2.1f,1);
                for (int k=0;k<3;k++)
                {
                    var t=T(.213f,.46f+.43f*k,1.07f);
                    Box(t,.31f,.38f,.72f,Steel);
                    Box(t-X*s*.161f,.036f,.33f,.662f,Metal());
                    Box(t-X*s*.19f,.049f,.119f,.187f,Tar);
                }
            }
            else
            {
                Window(s,wall,z-.36f,y+1.64f,w*.48f,1.4f,Chance(.61f));
                if (Chance(.72f)) Vent(s,wall,z+w*.323f,y+R(1,2.47f),R(.78f,1.13f));
                if (Chance(.4f))
                {
                    var p=T(.51f,y+.205f,-.14f);
                    Box(p,1,.142f,w*.76f,Steel);
                    Rail(p-X*s*.46f-Z*w*.38f,p-X*s*.46f+Z*w*.38f,1.02f,4,true);
                    for (int k=-1;k<=1;k+=2)
                        Line(p+X*s*.45f+Z*w*k*.335f-Y*.643f,p-X*s*.42f+Z*w*k*.335f,.048f,Iron);
                }
                if (Chance(.37f)) Canopy(s,wall,z-.36f,y+2.78f,w*.61f,1.03f,Chance(.66f)?Blue:Paint);
            }
            foreach (int t in new[]{-1,1})
            {
                Box(T(.119f,y+1.58f,t*(w*.5f-.094f)),.262f,3.15f,.135f,Iron);
                for (int k=0;k<3;k++)
                    Box(T(.17f,y+.45f+1.14f*k,t*(w*.5f-.094f)),.291f,.088f,.22f,Steel);
            }
        }
        for (int i=0;i<3;i++)
            Riser(s,wall-.23f,z-w*.5f+.19f+i*.192f,h+R(0,.73f),i==0?.105f:.043f,i==2?Paint:Steel);
        Box(T(.084f,h,0),.455f,.27f,w+.23f,Iron);
        Rail(T(0,h,-w*.5f),T(0,h,w*.5f),1.23f,4);
        var chimney=T(-.95f,h,R(-2,2));
        Rod(chimney,chimney+Y*2,.41f,Steel,12);
        Rod(chimney+Y*1.96f,chimney+Y*2.12f,.51f,Iron,12);
        var mast=T(-.61f,h,.8f);
        Line(mast,mast+Y*3.4f,.036f,Iron);
        for (var k=0;k<4;k++)
            Line(mast+Y*(2.69f+k*.17f)-X*.42f,mast+Y*(2.69f+k*.17f)+X*.42f,.023f,Tar);
        if (index<7) Wire(T(.48f,h-.88f,-w*.66f),T(.39f,h-.38f,w*.7f),R(.41f,1.39f),.026f,Tar);
    }


    // Containers with raised lips, sprung latches, protective feet and shipping labels
    static void Trunk(V o,float w,float h,float d,Color c,int id)
    {
        var p=o+Y*h*.5f;
        Box(p,w-.058f,h-.082f,d-.058f,c);
        Box(o+Y*(h-.051f),w,.092f,d,Iron);
        Box(o+Y*(h-.019f),w-.018f,.072f,d-.019f,c);
        Box(o+Y*.075f,w-.018f,.064f,d-.018f,Iron);
        for (int i=-1;i<=1;i+=2)
        {
            for (int j=-1;j<=1;j+=2)
            {
                var corner=o+X*i*(w*.5f-.047f)+Z*j*(d*.5f-.047f);
                Box(corner+Y*h*.5f,.094f,h,.094f,Steel);
                Box(corner+Y*.065f,.135f,.131f,.126f,Iron);
                Box(corner+Y*(h-.05f),.141f,.146f,.129f,Iron);
                Box(corner+Y*(h-.05f)-Z*j*.033f,.074f,.052f,.209f,Tin);
                var latch=o+X*i*(w*.5f-.178f)+Z*j*d*.5f+Y*(h-.117f);
                Box(latch,.087f,.186f,.032f,Tar);
                Box(latch+Z*j*.028f,.056f,.124f,.022f,Tin);
                Box(latch+Y*.04f+Z*j*.038f,.081f,.025f,.031f,Steel);
            }
            Box(p+X*i*(w*.5f-.04f),.045f,h*.48f,d*.48f,Iron);
            Box(p+X*i*(w*.5f-.015f),.033f,.05f,d*.44f,Steel);
            Box(p+X*i*w*.354f,.043f,h-.15f,d-.011f,c);
            Box(o+X*i*(w*.5f-.223f)+Y*h,.06f,.08f,d*.88f,c);
        }
        var front=p-Z*d*.5f;
        Box(front,.31f,.142f,.016f,Tar);
        Stencil(front-Z*.012f,X*.286f,Y*.091f,id,Bone,.12f,true);
        Box(front-Y*.093f,.27f,.014f,.017f,Paint);
        for (int i=0;i<3;i++)
        {
            var q=front-X*w*.27f+Y*R(-h*.24f,h*.14f);
            Box(q,R(.046f,.12f),R(.015f,.045f),.012f,i==0?Bone:Brass);
        }
    }

    static void Basket(V o,Color c)
    {
        Box(o+Y*.032f,.68f,.064f,.495f,c);
        for (int i=-1;i<=1;i+=2)
        {
            var p=o+X*i*.317f;
            var q=o+Z*i*.228f;
            Box(p+Y*.19f,.032f,.277f,.464f,Tar);
            Box(q+Y*.19f,.647f,.277f,.031f,Tar);
            for (var j=0;j<3;j++)
            {
                Box(p+Y*(.122f+j*.111f),.062f,.034f,.524f,c);
                Box(q+Y*(.122f+j*.111f),.689f,.034f,.062f,c);
            }
            for (var j=-5;j<=5;j++)
            {
                Box(p+Y*.19f+Z*j*.044f,.051f,.314f,.011f,c);
                Box(q+Y*.19f+X*j*.061f,.017f,.314f,.052f,c);
            }
        }
    }

    static void Planter(V o,float scale,int bunches=24)
    {
        var pot=Chance(.62f)?C(0x934e36,.72f):C(0x777973);
        void Disk(float y,float h,float r,Color c,float end=-1) =>
            Rod(o+Y*y*scale,o+Y*(y+h)*scale,r*scale,c,18,0,end*scale);
        Disk(0,.038f,.161f,Iron);
        Disk(.027f,.322f,.151f,pot,.22f);
        Disk(.301f,.073f,.23f,pot);
        Disk(.368f,.009f,.201f,Tar);
        Disk(.052f,.018f,.16f,pot);
        var soil=o+Y*.374f*scale;
        for (int i=0;i<bunches;i++)
        {
            float a=i*2.39996f+R(-.39f,.39f);
            var dir=P(Cos(a),0,Sin(a));
            var tan=P(-Sin(a),0,Cos(a));
            float height=R(.25f,.87f)*scale;
            float length=R(.13f,.55f)*scale;
            var green=Color.Lerp(C(0x327146,.46f),C(0x93a344,.39f),R());
            var start=soil+dir*R(.015f,.109f)*scale;
            var bend=R(.24f,1.23f);
            float width=scale*R(.026f,.075f);
            var twist=Y*R(-.96f,.96f);
            V Spine(float t) => start+dir*(length*t)+Y*(height*t*(1.72f-bend*t*1.6f));
            V Margin(float t,int side) => Spine(t)+(side*(tan+twist)+Y*.33f)*width*Sin(PI*t);
            for (int j=0;j<5;j++)
            for (int side=-1;side<=1;side+=2)
            {
                float t=j*.2f,u=t+.2f;
                var c=Tint(green,.62f+.41f*t);
                var a0=Spine(t); var b=Margin(t,side); var d=Spine(u); var e=Margin(u,side);
                if (j==0) b+=tan*.004f*side;
                if (j==4) e+=tan*.004f*side;
                Quad(a0,b,e,d,c);
                Quad(d,e,b,a0,c);
            }
        }
    }

    static void Stand(V p,float rot,int id)
    {
        var q=Q.Euler(0,rot,0);
        var u=q*X; var v=q*Z;
        for (int i=-1;i<=1;i+=2)
        {
            var b=Y+v*.28f*i;
            var a=p+Y*1.04f-b*.51f;
            Cuboid(a,u*.615f,b*.79f,v*.05f,Brass);
            Cuboid(a+v*i*.029f,u*.54f,b*.71f,v*.021f,Tar);
            for (int k=-1;k<=1;k+=2)
                Line(a+u*k*.281f-b*.5f,a+u*k*.281f+b*.51f,.023f,Brass);
            var front=a+v*i*.043f;
            Stencil(front+b*.18f,-u*i*.456f,b*.187f,id,Gold,.67f,true);
            for (int j=0;j<6;j++)
                Cuboid(front-b*(j*.055f+.015f),u*R(.28f,.433f),b*.018f,v*.007f,Bone);
        }
        Line(p+Y*1.04f-u*.33f,p+Y*1.04f+u*.33f,.029f,Iron);
    }

    static void Grate(float x,float z,float length,float width)
    {
        var p=P(x,.014f,z);
        Box(p,width,.023f,length,Tar);
        for (int i=-1;i<=1;i+=2)
            Box(p+X*i*width*.5f,.035f,.038f,length,Steel);
        int n=RoundToInt(length/.059f);
        for (int i=0;i<n;i++)
            Box(p+Y*.016f+Z*((i+.5f)/n-.5f)*length,width,.028f,.022f,Iron);
        for (int i=-1;i<=1;i+=2)
            Box(p+X*i*width*.24f+Y*.014f,.023f,.025f,length,Iron);
    }

    static void StreetLife()
    {
        StartGroup("09   Deliveries");
        _rng=new System.Random(148);
        Trunk(P(3.38f,0,-.76f),1.21f,1.07f,.93f,C(0x596272),3);
        Trunk(P(4.08f,0,.66f),.91f,.86f,.96f,Steel,23);
        Trunk(P(3.93f,.9f,.65f),1.03f,.57f,.79f,Paint,4);
        Basket(P(2.46f,0,-.63f),Paint);
        Basket(P(2.46f,.364f,-.63f),Blue);
        Basket(P(3.04f,0,1.42f),Brass);
        Trunk(P(-3.33f,0,-1.14f),1.28f,.87f,.82f,Steel,9);
        Trunk(P(-3.44f,.91f,-1.08f),1.07f,.59f,.71f,Blue,11);
        Trunk(P(-2.71f,0,-1.86f),.95f,.51f,.69f,Paint,4);
        Basket(P(-2.35f,0,-.57f),Blue);
        Basket(P(-2.35f,.364f,-.57f),Paint);
        Flush("Porters yard");
        Stand(P(2.69f,0,3.83f),26,20);
        Stand(P(-2.94f,0,9.37f),-22,15);
        Stand(P(2.88f,0,15.24f),16,18);
        for (int i=0;i<8;i++)
        {
            int s=i%2==0?-1:1;
            float z=5.33f+3.32f*i;
            Trunk(P(3.41f*s,0,z),1.04f,.74f,.82f,Metal(),I(11));
            Basket(P(3.41f*s,.79f,z),Chance(.5f)?Blue:Paint);
            if (Chance(.68f)) Basket(P(3.41f*s,0,z+.77f),Brass);
        }
        Flush("Crates and menus");
        StartGroup("10   Pocket gardens");
        _rng=new System.Random(464);
        Planter(P(-1.91f,0,-.56f),.98f,34);
        Planter(P(-1.43f,0,-.35f),.77f);
        Planter(P(-2.31f,.74f,-.53f),.83f);
        Planter(P(-5.25f,3.38f,2.68f),1.14f);
        Planter(P(3.05f,0,1.73f),1.23f,39);
        Planter(P(3.26f,1.12f,-.61f),.94f);
        Planter(P(2.21f,0,1.74f),.75f);
        Flush("Ferns");
        for (int i=0;i<12;i++)
        {
            float z=i*1.89f+4.19f;
            int side=i%2==0?-1:1;
            Planter(P(side*R(2.55f,3.36f),0,z),R(.71f,1.65f),16);
            Planter(P(side*R(2.55f,3.36f),0,z+.54f),R(.67f,.97f),10);
        }
        Flush("Shop gardens");
        StartGroup("07   Street");
        for (int side=-1;side<=1;side+=2)
        {
            for (int i=0;i<8;i++)
            {
                var z=2.5f*i-.5f;
                Grate(side*2.03f,z,2.467f,.227f);
                Box(P(side*2.23f,.033f,z),.12f,.06f,2.47f,Metal());
            }
        }
        Flush("Storm drains");
    }


    // Each volume's front faces bound a ray integral in Aerosol.
    static void Haze(V p,Color c,float radius,float gain,float height=1,bool steam=false)
    {
        int k=Vertices.Count;
        Cuboid(p,X*radius*2,Y*radius*height*2,Z*radius*2,c);
        float seed=steam?R(1,50):0;
        for (int i=k;i<Vertices.Count;i++)
        {
            Normals[i]=p;
            Data[i]=new Vector4(gain,radius,1/height,seed);
        }
    }

    static void Air()
    {
        StartGroup("11   Vapour");
        _rng=new System.Random(414);
        for (int i=0;i<Positions.Count;i++)
        {
            var a=Positions[i]; var f=Intensities[i];
            var c=new Color(Sqrt(f.r),Sqrt(f.g),Sqrt(f.b));
            var gain=c.maxColorComponent;
            c/=gain;
            Haze(P(a.r,a.g,a.b),c,1.79f,gain*gain*.013f);
        }
        Haze(P(3.51f,4.38f,2.87f),Pink,1.76f,.31f,1.69f);
        Haze(P(-3.07f,3.09f,7.53f),Pink,2.15f,.26f,1.21f);
        Haze(P(-2.47f,2.58f,14.96f),Aqua,1.66f,.219f,1.64f);
        Haze(P(17,18,106),Aqua,13,.37f,1.86f);
        Haze(P(-16,13,94),Pink,8,.31f,1.91f);
        Haze(P(-4,58,134),Amber,18,.47f,1.43f);
        Haze(P(3.89f,9.18f,11.21f),Aqua,2,.37f);
        Haze(P(-3.52f,8.04f,9.95f),Red,2.09f,.37f);
        Haze(P(-4.82f,4.72f,2.1f),Amber,2.6f,.26f);
        Haze(P(3.41f,2.23f,4.27f),Gold,1.92f,.19f);
        Flush("Airglow",false,true);
        Haze(P(-1.97f,.81f,5.12f),C(0xff8fad),.74f,.083f,1.94f,true);
        Haze(P(-2.13f,.27f,4.76f),Ice,.77f,.051f,.58f,true);
        Haze(P(1.93f,.53f,10.64f),Gold,.94f,.14f,1.67f,true);
        Haze(P(1.75f,.29f,9.79f),Gold,1.28f,.094f,.57f,true);
        Haze(P(-1.34f,.39f,16.78f),Ice,2.74f,.068f,.48f,true);
        Haze(P(1.56f,1.26f,22.68f),Pink,2.39f,.092f,1.56f,true);
        Haze(P(0,1.38f,37.18f),Gold,4.43f,.157f,.55f,true);
        Flush("Exhaust",false,true);
    }


    // Street services. The path is a centreline with rounded 90-degree elbows.
    static void Pipe(float r,Color col,params V[] knots)
    {
        V start=knots[0];
        for (int i=1;i<knots.Length;i++)
        {
            var corner=knots[i];
            var incoming=(corner-start).normalized;
            var next=i==knots.Length-1?corner:knots[i+1];
            var outgoing=(next-corner).normalized;
            float bend=Min(r*2.35f,Min(V.Distance(corner,next)*.42f,V.Distance(start,corner)*.68f));
            var end=corner-incoming*bend;
            Rod(start,end,r,col,12);
            float len=V.Distance(start,end);
            if (len>.38f)
            {
                for (int j=0;j<=FloorToInt(len/1.55f);j++)
                {
                    var p=V.Lerp(start,end,(j+.5f)/(1+FloorToInt(len/1.55f)));
                    Rod(p-incoming*r*.38f,p+incoming*r*.38f,r+.024f,Iron,12);
                    Rod(p-incoming*r*.19f,p+incoming*r*.19f,r+.029f,Steel,12);
                }
            }
            if (bend<.001f) break;
            var centre=end+outgoing*bend;
            for (int j=1;j<=6;j++)
            {
                float t=j*PI/12;
                var p=centre+bend*(incoming*Sin(t)-outgoing*Cos(t));
                var extension=(p-end).normalized*(r*.145f);
                Rod(end-extension,p+extension,r, col,12);
                end=p;
            }
            start=end;
        }
    }

    static void Valve(V p,float size)
    {
        Rod(p,p-Z*size*.82f,size*.34f,Brass,10);
        Rod(p-Z*size*.58f,p-Z*size*1.42f,size*.118f,Steel,8);
        var o=p-Z*size*1.42f;
        Ring(o,X,Y,size,.022f,Paint,0,22);
        for (int i=0;i<5;i++) Line(o,o+Dir(i*PI*.4f)*size,.017f,Paint);
        Rod(o,o-Z*.048f,size*.23f,Iron,6);
    }

    static void JunctionBox(V o,float w,float h,int id)
    {
        Box(o,w,h,.291f,Iron);
        Box(o-Z*.161f,w-.053f,h-.049f,.073f,Metal());
        Box(o+Y*h*.5f-Z*.022f,w+.062f,.074f,.394f,Steel);
        var p=o-Z*.21f;
        Box(p+Y*h*.214f,w*.69f,.128f,.021f,Tar);
        Stencil(p+Y*h*.214f-Z*.014f,X*w*.62f,Y*.089f,id,Bone,.18f,true);
        for (int i=-1;i<=1;i+=2)
        {
            Box(p+X*i*w*.416f,.049f,h*.83f,.026f,Steel);
            for (int j=-1;j<=1;j+=2)
            {
                var b=p+X*i*w*.418f+Y*j*h*.407f;
                Rod(b,b-Z*.043f,.017f,Tin,6);
            }
        }
        for (int i=0;i<4;i++)
            Box(p-Y*(.081f+i*.041f),w*.47f,.018f,.035f,Iron);
        for (int i=-1;i<=1;i++)
        {
            var q=p-Y*h*.51f+X*w*.21f*i+Z*.136f;
            Rod(q,q-Y*.081f,.048f,Tar);
            Wire(q,q+P(.16f*i,-.46f,.42f),.213f,.021f,Iron,8);
        }
        Box(p+X*w*.236f,.064f,.023f,.026f,Amber,1.86f);
        Box(p+X*w*.075f,.036f,.023f,.026f,Red,.92f);
    }

    static void Mast(V o,int sign)
    {
        var h=R(8.1f,11.25f);
        var c=C(0x54505a,.41f);
        Rod(o,o+Y*h,.127f,c,14,0,.091f);
        Rod(o,o+Y*.57f,.16f,Iron,12);
        for (float y=.3f;y<h;y+=.81f)
        {
            var p=o+Y*y;
            Rod(p,p+Y*.055f,.14f,Iron,12);
            Rod(p+Y*.013f,p+Y*.032f,.148f,Steel,12);
            Line(p,p+X*sign*.28f,.019f,Steel);
            Box(p+X*sign*.29f,.035f,.117f,.056f,Iron);
        }
        for (int j=0;j<2;j++)
        {
            var p=o+Y*(h-.65f-j*1.12f);
            Box(p,1.89f,.111f,.135f,Iron);
            for (int i=-2;i<=2;i++)
            {
                var a=p+X*i*.409f;
                Rod(a,a+Y*.224f,.029f,Steel);
                for (int k=0;k<3;k++)
                    Rod(a+Y*(.1f+k*.066f),a+Y*(.143f+k*.066f),.063f,Tar);
            }
            Line(p-Y*.63f,p+X*.83f,.028f,Steel);
            Line(p-Y*.63f,p-X*.83f,.028f,Steel);
        }
        JunctionBox(o+X*sign*.22f+Y*2.35f-Z*.08f,.59f,.861f,4);
        for (int i=0;i<4;i++)
        {
            var p=o+Y*(3.48f+i*.19f);
            Line(p,p+X*sign*1.61f,.039f,Steel);
            Wire(p,p+X*sign*1.43f+Y*.21f+Z*.28f,.21f+i*.09f,.018f,Tar);
        }
    }

    static void Services()
    {
        StartGroup("12   Conduits");
        _rng=new System.Random(711);
        Pipe(.12f,Steel,P(-4,.152f,-2.42f),P(-2.15f,.152f,-2.42f),P(-2.15f,.152f,-1.32f),
             P(-1.58f,.152f,-1.32f),P(-1.58f,.152f,2.42f),P(-3.52f,.152f,2.42f));
        Pipe(.089f,Iron,P(-4,.13f,-2.71f),P(-1.94f,.13f,-2.71f),P(-1.94f,.13f,-1.61f),
             P(-1.34f,.13f,-1.61f),P(-1.34f,.13f,.056f),P(-1.34f,-.18f,.056f));
        Rod(P(-1.33f,.01f,-1.45f),P(-1.33f,.321f,-1.45f),.097f,Iron,10);
        Valve(P(-1.33f,.32f,-1.45f),.149f);
        Pipe(.12f,C(0x656267,.33f),P(4.5f,.17f,-1.56f),P(2.16f,.17f,-1.56f),
            P(2.16f,.17f,-.26f),P(3.71f,.17f,-.26f),P(3.71f,5.81f,-.26f),
            P(4.59f,5.81f,-.26f));
        Valve(P(3.71f,1.67f,-.26f),.213f);
        for (int j=0;j<3;j++)
        {
            var p=P(3.98f+.139f*j,0,-.16f);
            Pipe(.048f,j==1?Paint:Steel,p,p+Y*(3.06f+j*.17f),p+Y*(3.06f+j*.17f)+X*1.19f);
        }
        JunctionBox(P(3.91f,2.47f,-.34f),.612f,.839f,22);
        JunctionBox(P(-3.84f,1.92f,-.39f),.711f,.76f,4);
        Pipe(.082f,Iron,P(-3.55f,0,-.14f),P(-3.55f,2.61f,-.14f),P(-5.52f,2.61f,-.14f),
             P(-5.52f,2.61f,2.34f));
        Flush("Pressure mains");
        Mast(P(3.74f,0,2.33f),1);
        Mast(P(-3.78f,0,6.41f),-1);
        Mast(P(3.53f,0,12.83f),1);
        Mast(P(-3.81f,0,18.61f),-1);
        Flush("Power distribution");
        for (int i=0;i<6;i++)
        {
            float offset=.056f*i;
            var a=P(-4.31f,6.01f+offset,2.92f);
            var b=P(3.87f,7.39f,2.33f+offset);
            Wire(a,b,i<3?.719f+i*.061f:1.19f+i*.043f,i==0?.027f:.013f,Tar,28);
            a=P(-3.74f,4.77f+offset,6.46f);
            b=P(3.63f,4.87f,13.16f+offset);
            Wire(a,b,.92f+i*.043f,i==0?.026f:.012f,Tar,24);
            var d=P(3.62f-i*.055f,6.73f,2.36f);
            Wire(d,d+Z*10.46f-Y*.44f,1.44f+i*.092f,.021f,Tar);
            var e=P(-3.71f,6.35f,.05f*i-2.5f);
            Wire(e,e+Z*8.86f+Y*.19f,1.08f+i*.16f,.019f,Iron);
        }
        var coil=P(-3.77f,4.77f,6.31f);
        for (int i=0;i<4;i++) Ring(coil-Z*.024f*i,X,Y,.346f,.019f,Tar);
        Flush("Cable looms");
    }


    static void Chair(V o,float angle)
    {
        var q=Q.Euler(0,angle,0);
        V T(float x,float y,float z) => o+q*P(x,y,z);
        var c=C(0x977665);
        for (int i=-1;i<=1;i+=2)
        {
            Line(T(i*.28f,0,-.236f),T(i*.231f,.45f,-.185f),.028f,c);
            Line(T(i*.28f,0,.28f),T(i*.231f,.45f,.226f),.028f,c);
            Line(T(i*.23f,.45f,.226f),T(i*.23f,.98f,.3f),.032f,c);
            Line(T(i*.236f,.44f,-.14f),T(i*.266f,.666f,-.175f),.019f,c);
            Line(T(i*.266f,.666f,-.175f),T(i*.231f,.666f,.25f),.026f,c);
        }
        for (int i=-2;i<=2;i++)
        {
            Cuboid(T(i*.086f,.73f,.271f),q*X*.054f,q*P(0,.51f,.08f),q*Z*.036f,c);
            Cuboid(T(0,.44f,i*.094f),q*X*.523f,Y*.054f,q*Z*.087f,c);
        }
        Line(T(-.24f,.98f,.3f),T(.24f,.98f,.3f),.039f,c);
    }

    static void Terrace()
    {
        StartGroup("13   Last stop");
        _rng=new System.Random(830);
        var a=P(-6,0,56.12f);
        var b=P(6,0,56.12f);
        Rail(a,b,1.18f,8);
        Box(P(0,.113f,56.12f),12,.19f,.282f,Steel);
        Box(P(0,.199f,56.12f),12,.039f,.317f,Iron);
        for (int i=-4;i<=4;i++)
        {
            var p=P(i*1.5f,.251f,56.12f);
            Box(p,.153f,.441f,.147f,Iron);
            Box(p+Y*.935f,.16f,.129f,.172f,Steel);
            Box(p+Y*.871f-Z*.066f,.082f,.021f,.021f,Amber,i%2==0?2:.08f);
        }
        for (int i=-1;i<=1;i+=2)
        {
            Rail(P(i*4.5f,0,53.1f),P(i*4.5f,0,56.12f),1.18f,2);
            var x=i*4.26f;
            var p=P(x,0,55.56f);
            Mast(p,i);
            Wire(p+Y*6.4f,p-Z*10+Y*7.2f,.93f,.026f,Tar);
            Wire(p+Y*5.83f,p+X*i*13+Y*4.68f-Z*3.6f,2.27f,.042f,Tar);
            Trunk(P(i*3.92f,0,53.31f),1.07f,1.14f,1.04f,Metal(),4);
            Trunk(P(i*3.69f,0,52.39f),.75f,.66f,.74f,Metal(),22);
            Basket(P(i*3.16f,0,53.34f),Blue);
            Planter(P(i*3.22f,0,54.89f),1.26f);
            Planter(P(i*3.29f,0,54.31f),.88f);
            Planter(P(i*3.98f,1.18f,53.34f),.89f);
        }
        Flush("City rail");
        Chair(P(-2.03f,0,54.75f),-55);
        Chair(P(-2.53f,0,53.73f),-123);
        var table=P(-2.89f,.73f,54.65f);
        Rod(table-Y*.73f,table,.064f,Steel);
        Rod(table-Y*.73f,table-Y*.68f,.311f,Iron,20);
        Rod(table,table+Y*.055f,.425f,Brass,24);
        for (int i=-1;i<=1;i+=2)
        {
            var p=table+X*.14f*i+Y*.055f;
            Rod(p,p+Y*.12f,.05f,Bone,12);
            Rod(p+Y*.12f,p+Y*.121f,.042f,Tar,12);
        }
        Line(P(-1.61f,0,55.63f),P(-1.61f,3.41f,55.63f),.044f,Steel);
        Line(P(-1.61f,0,52.04f),P(-1.61f,3.41f,52.04f),.044f,Steel);
        Canopy(-1,4.78f,53.83f,3.91f,3.59f,3.17f,C(0xad301c));
        Line(P(-3.87f,3.32f,53.25f),P(-3.87f,3.32f,54.62f),.044f,Gold,7);
        Lamp(P(-3.6f,2.73f,54.61f),Amber,6.5f,5);
        Lamp(P(-2.12f,1.08f,55.48f),Gold,1.41f,2.64f);
        Lamp(P(3.94f,1.83f,55.37f),Pink,3.1f,3.5f);
        Lamp(P(1.15f,.43f,56.48f),Aqua,2.1f,3.61f);
        Grate(-.28f,52.19f,1.1f,1.42f);
        Grate(2.44f,54.15f,3.4f,.24f);
        Line(P(2.15f,0,55.87f),P(2.15f,1.21f,55.87f),.044f,Iron);
        Box(P(2.15f,.73f,55.83f),.64f,.33f,.048f,Iron);
        Box(P(2.15f,.73f,55.8f),.61f,.301f,.029f,Paint);
        Type(P(2.15f,.73f,55.773f),X,Y,"立入禁止",.126f,Bone,.32f,false);
        Wire(P(4.28f,3.42f,55.64f),P(2.16f,1.21f,55.87f),.47f,.019f,Tar);
        Wire(P(-4.28f,6.5f,55.47f),P(-1.61f,3.43f,55.63f),.64f,.023f,Tar);
        Wire(P(-1.61f,3.43f,55.63f),P(-3.73f,1.44f,55.63f),.46f,.014f,Tar);
        Lamp(P(-2.04f,1.15f,53.14f),Amber,2.22f,2.66f);
        Lamp(P(2.71f,1.11f,54.91f),Pink,1.21f,2.38f);
        Flush("Cafe terrace");
    }


    static void Cistern(V p,float radius,float height)
    {
        var tank=C(0x515560,.42f);
        Rod(p+Y*.77f,p+Y*(height-.22f),radius,tank,24);
        Rod(p+Y*(height-.22f),p+Y*height,radius,Steel,24,0,radius*.54f);
        Rod(p+Y*height,p+Y*(height+.1f),radius*.26f,Tar,16);
        for (int j=0;j<4;j++)
        {
            var q=p+Y*Mathf.Lerp(.78f,height-.21f,j/3f);
            Rod(q-Y*.05f,q+Y*.05f,radius+.044f,Iron,24);
            Rod(q+Y*.04f,q+Y*.064f,radius+.05f,Steel,24);
        }
        for (int j=0;j<12;j++)
        {
            float a=j*PI/6;
            var radial=P(Cos(a),0,Sin(a));
            var q=p+radial*radius;
            Line(q+Y*.75f,q+Y*(height-.22f),.023f,Iron);
            Line(q+Y*(height-.22f),q-radial*radius*.45f+Y*height,.022f,Iron);
            if (j%3==0)
            {
                var foot=q-radial*.11f;
                Box(foot+Y*.39f,.14f,.78f,.14f,Steel);
                Line(foot+Y*.06f,p+Y*.88f,.045f,Iron);
            }
        }
        var d=p-X*(radius+.19f);
        for (int j=-1;j<=1;j+=2)
        {
            Line(d+Z*j*.217f,d+Z*j*.217f+Y*(height+.48f),.029f,Tar);
            Line(d+Z*j*.217f+Y*(height+.48f),d+Z*j*.217f+Y*(height+.48f)+X*.48f,.025f,Tar);
        }
        for (float y=.15f;y<height+.51f;y+=.238f)
            Line(d+Y*y-Z*.217f,d+Y*y+Z*.217f,.029f,Steel);
        var pipe=p+Z*.3f;
        Pipe(.078f,Steel,pipe-Y*.22f,pipe+Y*.54f,pipe+X*1.49f+Y*.54f,pipe+X*1.49f+Y*1.21f);
    }

    static void Roofs()
    {
        StartGroup("14   Rooftops");
        _rng=new System.Random(2625);
        for (var i=0;i<9;i++)
        {
            int[] left={4,3,4,3,2,3,3,2,3};
            int[] right={4,4,3,2,3,2,3,3,2};
            for (int s=-1;s<=1;s+=2)
            {
                float y=(s==-1?left[i]:right[i])*3.18f;
                float z=i*5.8f+.3f+(s>0?-.65f:0);
                if (i==0) continue;
                var p=P(5.61f*s,y,z-.89f);
                if ((i*2+s)%5<2 || i==1 && s>0)
                    Cistern(p-X*s*.19f,.94f,R(2.94f,3.75f));
                else
                {
                    Box(p+Y*.69f,1.86f,1.38f,2.46f,Metal());
                    Box(p+Y*1.38f,2.05f,.117f,2.63f,Iron);
                    for (int k=0;k<9;k++)
                        Box(p-X*s*.94f+Y*(.21f+k*.091f),.062f,.054f,1.65f,Iron);
                    Pipe(.111f,Iron,p+Z*2.1f,p+Z*2.1f+Y*1.02f,p+Y*1.02f);
                }
                for (int k=0;k<3;k++)
                {
                    var a=p+X*s*(1.3f+.303f*k);
                    Pipe(.059f,k==0?Paint:Iron,a-Z*1.8f,a-Z*1.8f+Y*.35f,a+Z*3.3f+Y*.35f,a+Z*3.3f);
                }
                var mast=p+X*s*1.27f+Z*2.45f;
                var dish=mast+Y*1.46f;
                Line(mast,dish,.048f,Steel);
                var facing=P(-s,.53f,-.6f).normalized;
                Rod(dish,dish+facing*.23f,.071f,Iron,20,0,.55f);
                Rod(dish+facing*.23f,dish+facing*.252f,.56f,Steel,20);
                Line(dish,dish+facing*.68f,.029f,Tar);
                Rod(dish+facing*.64f,dish+facing*.75f,.056f,Iron,10);
                if (Chance(.7f))
                {
                    var a=p-X*s*.96f+Z*2.64f;
                    Box(a+Y*.28f,.23f,.53f,.19f,Iron);
                    Box(a+Y*.61f,.12f,.23f,.12f,Red,2.57f);
                }
            }
            Flush("Service roof "+i);
        }
        for (int i=0;i<4;i++)
        {
            var a=P(-4.2f,11.41f+R(-.4f,1.16f),12+i*9);
            var b=P(4.3f,10f+R(-.8f,1.72f),15+i*9);
            foreach (var top in new[]{a,b})
            {
                float baseY=top.x>0?6.1f:5.94f;
                var bottom=P(top.x,baseY,top.z);
                Line(bottom,top+Y*.41f,.056f,Steel);
                Line(top-Z*.26f,top+Z*.62f,.046f,Iron);
                Line(bottom,bottom+X*Mathf.Sign(top.x)*1.28f,.067f,Steel);
                Line(bottom+Y*.66f,bottom+X*Mathf.Sign(top.x)*1.24f,.051f,Iron);
                for (int j=0;j<3;j++) Rod(top+Z*j*.21f,top+Z*j*.21f+Y*.149f,.064f,Tar);
            }
            for (int k=0;k<3;k++)
                Wire(a+Y*k*.043f,b+Z*k*.21f,1.06f+.21f*k,.016f,Iron,18);
        }
        Flush("High voltage");
        var blade=P(3.93f,9.18f,11.63f);
        Box(blade,1.711f,1.97f,.31f,Iron);
        Box(blade-Z*.156f,1.56f,1.83f,.031f,C(0x16334b));
        Stencil(blade-Z*.197f,X*1.31f,Y*1.41f,Kana.IndexOf('空'),Aqua,4.95f);
        for (int k=-1;k<=1;k+=2)
        {
            var a=blade+X*k*.699f-Z*.203f;
            Line(a-Y*.813f,a+Y*.813f,.014f,Aqua,3.7f);
            var b=blade+Y*k*.813f-Z*.203f;
            Line(b-X*.7f,b+X*.7f,.014f,Aqua,3.7f);
            Line(b,b+X*1.29f,.046f,Iron);
            Box(a+X*k*.162f,.121f,2.28f,.272f,Steel);
        }
        Lamp(blade-Z*.53f,Aqua,7.28f,4.58f,.79f);
        Lamp(blade+Y*1.33f,Aqua,4.19f,3.11f);
        Wire(blade-Y*.81f,blade+X*1.12f-Y*.98f,.54f,.024f,Tar);
        var board=P(-3.52f,8.04f,10.24f);
        Box(board,1.46f,1.81f,.32f,Iron);
        Box(board-Z*.17f,1.26f,1.65f,.062f,Red,.24f);
        Stencil(board-Z*.21f,X*1.08f,Y*1.21f,Kana.IndexOf('酒'),C(0xff9d79),4.78f);
        Line(board-X*.561f-Y*.724f-Z*.233f,board-X*.561f+Y*.724f-Z*.233f,.018f,Red,4.1f);
        Line(board+X*.561f-Y*.724f-Z*.233f,board+X*.561f+Y*.724f-Z*.233f,.018f,Red,4.1f);
        for (int j=-1;j<=1;j+=2)
        {
            var p=board+Y*(j*.72f);
            Line(p,p-X*1.51f,.052f,Steel);
            Line(p-X*.31f,p-X*1.42f+Y*.32f*j,.036f,Iron);
        }
        Lamp(board-Z*.61f,Red,8,4.07f,.91f);
        Lamp(P(-3.22f,11.72f,3.86f),Ice,2.6f,3.91f);
        Flush("Sky bars");
        for (int j=-3;j<=3;j++)
        {
            var a=P(j*1.43f,5.47f+j*1.43f*.069f,10.75f);
            Cuboid(a+Y*.014f,P(1,.069f,0)*1.404f,Y*.027f,Z*1.94f,Metal());
            for (int k=-1;k<=1;k+=2)
                Box(a+Z*k*.78f+Y*.036f,.281f,.014f,.078f,Brass);
        }
        for (int i=-1;i<=1;i+=2)
        {
            var a=P(i*3.88f,5.47f+i*.268f,10.75f);
            Box(a+Y*.21f,.76f,.41f,2.22f,Iron);
            Line(a+Y*.41f-Z*.72f,a+Y*.41f+Z*.72f,.03f,Gold,3.11f);
            Lamp(a+Y*1.12f,Amber,3,3.6f);
        }
        Lamp(P(3.49f,9.02f,7.82f),Aqua,4.31f,3.89f);
        Lamp(P(-4.02f,8.65f,9.59f),Amber,6.1f,4.52f);
        Lamp(P(-3.2f,6.36f,16.28f),Red,5.4f,4.92f);
        Flush("Deck plates");
    }

    static void District()
    {
        for (int s=-1;s<=1;s+=2)
        {
            StartGroup(s<0?"02   West arcade":"03   East arcade");
            int[] heights=s<0?new[]{4,3,4,3,2,3,3,2,3,2}:new[]{4,4,3,2,3,2,3,3,2,2};
            for (int i=0;i<heights.Length;i++)
            {
                _rng=new System.Random(375+s*237+i*17);
                Block(s,i,i*5.8f+.3f+(s>0?-.65f:0),5.8f,heights[i]);
                Flush("Unit "+(i+1).ToString("00"));
            }
        }
        StartGroup("04   Footbridges");
        _rng=new System.Random(3);
        Approach(-1.68f,.92f,0,1.68f,18,-1);
        Box(P(-5.94f,5.61f,3.39f),3.38f,11.22f,.38f,Iron);
        for (int i=0;i<5;i++)
        {
            float x=-7.21f+.634f*i;
            Box(P(x,1.55f,3.15f),.61f,3.06f,.135f,Metal());
            Box(P(x,4.8f,3.15f),.61f,3.06f,.135f,Metal());
            Box(P(x,8,3.15f),.61f,3.16f,.135f,Metal());
            for (var j=0;j<5;j++)
                Box(P(x-.244f,.4f+.61f*j,3.066f),.042f,.081f,.061f,Iron);
        }
        Box(P(-5.91f,3.24f,2.78f),3.46f,.26f,1,Steel);
        Rail(P(-5.74f,3.37f,2.3f),P(-4.24f,3.37f,2.3f),1,2);
        Box(P(-5.94f,6.41f,2.33f),3.44f,.29f,2.13f,Iron);
        Box(P(-5.94f,6.48f,1.28f),3.48f,.106f,.16f,Steel);
        for (int i=-2;i<=2;i++)
            Box(P(-5.94f+.62f*i,6.24f,2.31f),.12f,.21f,1.97f,Steel);
        Box(P(-5.98f,4.71f,3.013f),2.41f,2.76f,.31f,Tar);
        for (int i=-2;i<=2;i++)
        {
            var panel=P(-5.98f+.446f*i,4.89f,2.831f);
            Box(panel,.411f,1.82f,.05f,Gold,R(.62f,2.1f));
            Box(panel-X*.207f-Z*.054f,.042f,1.88f,.092f,Iron);
            for (int j=-1;j<=1;j+=2)
                Box(panel+X*.114f*j-Z*.059f,.013f,1.88f,.039f,Brass);
            Box(panel-Y*.64f-Z*.086f,.41f,.55f,.08f,Paint);
            Box(panel-Y*.4f-Z*.158f,.446f,.061f,.221f,Iron);
            var sill=panel-Y*.37f-Z*.186f;
            float bh=i%2==0?.157f:.293f;
            Rod(sill,sill+Y*bh,.063f,C(0x343926));
            Rod(sill+Y*bh,sill+Y*(bh+.116f),.031f,Iron);
            Rod(sill+Y*.034f,sill+Y*.129f,.067f,Bone);
            for (int j=-2;j<=2;j++)
                Box(panel+Y*j*.348f-Z*.04f,.445f,.036f,.058f,Brass);
        }
        Box(P(-5.96f,5.71f,2.71f),2.45f,.33f,.221f,Paint);
        for (int i=0;i<6;i++)
        {
            var panel=P(-6.93f+.39f*i,5.45f,2.51f);
            Box(panel,.379f,i%2==0?.59f:.55f,.035f,Paint);
            if (i>0 && i<5) Stencil(panel-Z*.021f,X*.28f,Y*.284f,Kana.IndexOf("月見酒場"[i-1]),Bone,.39f);
        }
        Line(P(-6.78f,5.96f,2.55f),P(-4.94f,5.96f,2.55f),.057f,Gold,6);
        Lamp(P(-5.56f,4.69f,2.4f),Amber,8,4.21f);
        Riser(-1,4.55f,2.88f,8.4f,.111f,Paint);
        Riser(-1,4.52f,2.58f,8.4f,.06f,Iron);
        Lamp(P(-4.82f,4.41f,1.07f),Gold,8.4f,5.62f,.94f);
        Lamp(P(-1.74f,2.68f,1.8f),Amber,4.71f,4.38f,.89f);
        Lamp(P(-3.37f,1.16f,-1.38f),Ice,1.41f,3.65f,.78f);
        Lamp(P(3.27f,2.01f,.94f),Ice,1.83f,3.62f,.84f);
        Lamp(P(-2.59f,2.23f,-.34f),Gold,1.33f,2.51f,.64f);
        Flush("Fire escape");
        Bridge(10.75f,5.47f,1.97f,.069f);
        Flush("Market crossing");
        Bridge(24.2f,6.47f,1.7f,-.083f);
        Bridge(39.3f,5.56f,1.42f,.063f);
        Flush("Back bridges");
        StartGroup("05   Neon");
        Sign(1,3.51f,3.28f,4.38f,"夢じゃない",.811f,Pink);
        Flush("Dream");
        Sign(-1,3.07f,7.83f,3.09f,"",1.44f,Pink,true);
        Flush("Cat bar");
        Sign(-1,2.47f,15.4f,2.58f,"ここにいる",.84f,Aqua);
        Flush("Here");
        Sign(1,3.31f,17.72f,3.93f,"酒場",1.18f,Red);
        Sign(-1,3.86f,21.15f,9.21f,"夜の果て",1.06f,Red);
        Sign(1,3.13f,26.13f,2.33f,"湯",1.46f,Aqua);
        Sign(-1,2.88f,33.28f,3.31f,"電気街",1.33f,Pink);
        Sign(1,3.15f,44.76f,4.29f,"市場",1.6f,Red);
        Flush("Back streets");
        StartGroup("06   Utility lines");
        _rng=new System.Random(11);
        for (int i=0;i<9;i++)
        {
            var a=P(-4.15f,R(6.4f,9.7f),i*5.6f+.2f);
            var b=P(4.16f,R(5,8.3f),i*5.6f+R(.6f,3.8f));
            var sag=R(.9f,2.24f);
            if (i<2) continue;
            for (int k=0;k<3;k++)
                Wire(a+Y*k*.092f,b+Z*k*.168f,sag+R(-.27f,.32f),k==0?.027f:.012f,Tar,24);
        }
        Flush("Catenaries");
        StartGroup("07   Street");
        Panel(P(0,0,22.5f),X*21,Z*68,Steel);
        Flush("Wet flagstones",true);
    }

    static void Tower(float x,float z,float w,float h,float depth,bool hero=false)
    {
        var p=P(x,0,z);
        var c=Tint(Metal(),R(.47f,.91f));
        _mode=3;
        _key=R(1,242);
        Box(p+Y*h*.5f,w,h,depth,c);
        var tiers=hero?5:(z<103?1:I(3)+1);
        for (var i=0;i<tiers;i++)
        {
            var dh=hero?4:(z<103?R(.61f,1.73f):R(1,5));
            Box(p+Y*(h+dh*.5f),w*(1-i*.1f-.08f),dh,depth*(1-i*.1f-.08f),c);
            h+=dh;
        }
        _key=0;
        _mode=0;
        for (int i=0;i<(hero?12:4);i++)
        {
            var a=p+X*w*R(-.26f,.26f)+Z*depth*R(-.27f,.27f)+Y*h;
            var b=a+Y*R(.4f,hero?12:z<103?2:6);
            Line(a,b,.081f,Iron);
            if (Chance(.41f)) Box(b,.115f,.13f,.115f,Red,4.4f);
        }
        for (int i=-1;i<=1;i+=2)
        {
            var a=p+X*(w*.48f*i)-Z*depth*.5f;
            Box(a+Y*h*.45f,w*.072f,h*.91f,.62f,Iron);
            var neon=Chance(.41f)?Pink:Aqua;
            if (Chance(.36f))
                Box(a+Y*h*.712f-Z*.33f,.15f,h*.17f,.14f,neon,3);
        }
        var baseHeight=Max(1,h-tiers*(hero?4:z<103?1.1f:2.7f));
        var front=p-Z*(depth*.5f+.11f);
        var accent=Chance(.51f)?Aqua:Chance(.6f)?Pink:Red;
        var ribs=hero?12:4;
        for (int j=0;j<=ribs;j++)
        {
            float t=(float)j/ribs-.5f;
            var u=front+X*w*t;
            var length=baseHeight*R(.78f,1.08f);
            float size=R(.11f,.55f);
            Box(u+Y*length*.5f,size,length,size*1.47f,Tint(c,.53f));
            if (Chance(.34f))
                Box(u+Y*length*.85f-Z*size*.75f,.066f,R(.2f,2.3f),.09f,accent,2.9f);
            if (hero || (j%2==0 && Chance(.26f)))
            {
                Box(u+Y*(length+.7f),size*1.3f,1.44f,size*1.52f,Iron);
                Box(u+Y*(length+1.46f),.142f,.146f,.139f,Red,9);
            }
        }
        for (int k=0;k<(hero?12:3);k++)
        {
            float dy=R(0,baseHeight);
            Box(front+Y*dy,w+.16f,R(.08f,.46f),.457f,Iron);
            if (Chance(.31f))
                Box(front+Y*dy+X*R(-.4f,.4f)*w-Z*.249f,w*.27f,.063f,.079f,accent,3);
        }
        if (!hero && Chance(.35f) && baseHeight>5)
        {
            float height=Min(11,baseHeight*.6f);
            var board=front+Y*(baseHeight*.56f)+X*(w*.249f)-Z*.64f;
            Box(board,1.98f,height+.23f,.36f,Tar);
            Box(board-Z*.215f,1.8f,height,.15f,accent,.29f);
            if (height>5.8f)
                Type(board-Z*.324f,X,Y,new[]{"電気街","またどこかで","東口","音楽","月見","酒場"}[I(6)],1.22f,Color.Lerp(accent,Color.white,.54f),7);
            else
            {
                var glyph="月東空湯氷猫"[I(6)];
                if (x<0 && glyph=='猫') glyph=x< -16?'空':'月';
                Stencil(board-Z*.324f,X*1.7f,Y*1.7f,Kana.IndexOf(glyph),Color.Lerp(accent,Color.white,.61f),5);
            }
        }
        if (hero)
        {
            for (int j=-1;j<=1;j+=2)
            {
                var wing=p+X*(j*.46f*w)-Z*depth*.36f;
                _key=R(9,410);
                _mode=3;
                Box(wing+Y*27,4.2f,54,11,c);
                Box(wing+Y*55,2.89f,6,7,c);
                _key=0;
                _mode=0;
                for (int k=0;k<3;k++)
                    Box(wing+Y*33+X*(k-1)*1.3f-Z*5.66f,.43f,42,.49f,Iron);
                for (int k=0;k<9;k++)
                    Box(wing+Y*(25+k*3.42f)-Z*5.98f,1.66f,.134f,.21f,Amber,2.54f);
                Line(wing+Y*56,wing+Y*65,.133f,Iron);
                Box(wing+Y*65,.27f,.32f,.275f,Red,8);
            }
            var a=p+Y*(h-30)-Z*(depth*.5f+.48f);
            Box(a,w*.48f,17,.81f,Iron);
            a-=Z*.58f;
            Ring(a,X,Y*1.43f,3.21f,.115f,Amber,8);
            for (int i=-1;i<=1;i+=2)
            {
                Line(a+X*i*3.2f,a+Y*4.37f,.092f,Amber,7);
                Line(a+X*i*3.2f,a-Y*4.37f,.092f,Amber,7);
                Line(a+X*i*3.2f,a-Y*1.55f,.101f,Amber,6);
                Line(a+X*i*3.2f,a+Y*1.55f,.101f,Amber,6);
            }
            Line(a+Y*4.18f,a-Y*4.18f,.117f,Amber,8);
        }
    }

    static void Skyline()
    {
        StartGroup("08   The Sprawl");
        _rng=new System.Random(183);
        Tower(-4,147,23,68,21,true);
        Flush("Observatory");
        for (int i=0;i<6;i++)
        {
            float z=94+i*26;
            for (int j=-10;j<=10;j++)
            {
                if (i==2 && Abs(j)<=1) continue;
                float x=j*15+R(-4,4);
                float h=R(4,8+i*12);
                if (Abs(x)<10 && i<2) continue;
                if (i==3 && Abs(x)<24) h*=.38f;
                Tower(x,z+R(-6,6),R(7,16),h,R(9,18));
            }
            Flush("Layer "+i);
        }
        _rng=new System.Random(2138);
        for (int i=0;i<3;i++)
        {
            for (int j=-13;j<=13;j++)
            {
                float x=j*6.9f+R(-2,2);
                if (Abs(x)<6 && i==0) continue;
                float z=80+13*i+R(-3,3);
                var h=R(1.2f,4.1f+i*4.3f);
                Tower(x,z,R(4,8),h,R(5,9));
            }
            Flush("Low town "+i);
        }
        Tower(-28,121,7,32,8);
        Tower(-18,157,6,49,5);
        Tower(28,169,8,54,7);
        Tower(48,156,9,49,9);
        Tower(21,114,9,39,7);
        Tower(34,145,13,51,14);
        Tower(-46,143,12,46,12);
        Tower(12,138,4,34,5);
        Tower(-23,161,7,55,6);
        Tower(14,159,3.6f,53,4.9f);
        Tower(29,192,9,63,12);
        Tower(-38,177,11,58,11);
        for (int i=-1;i<=1;i+=2)
        {
            var p=P(-4+14.3f*i,38,142);
            Box(p,1.02f,49,1.21f,Iron);
            Box(p-Z*.69f,.211f,47,.185f,i<0?Aqua:Pink,3.55f);
            Box(p+Y*24.51f,.33f,.61f,.31f,Red,5.8f);
        }
        for (int i=0;i<15;i++)
        {
            var x=R(-74,74);
            if (Abs(x)<15) continue;
            var a=P(x,14,171+R(-27,36));
            var b=a+Y*R(18,51);
            var accent=Chance(.6f)?Pink:Aqua;
            Rod(a,b,1.42f,Iron,8,0,.61f);
            Box(b-Y*9-Z, .47f,15,.34f,accent,3.61f);
            Rod(b,b+Y*4.3f,.13f,Steel);
            Box(b+Y*4.31f,.27f,.32f,.28f,Red,6.43f);
            for (int j=0;j<6;j++)
            {
                var q=b-Y*(.53f*j+.13f);
                Rod(q,q+Y*.089f,.976f,accent,8,2.7f);
            }
        }
        Flush("Satellite towers");
        _mode=4;
        Panel(P(0,160,270),X*660,Y*320,Iron);
        Panel(P(-273,160,0),Z*580,Y*320,Iron);
        Panel(P(273,160,0),-Z*580,Y*320,Iron);
        Panel(P(0,160,-270),-X*660,Y*320,Iron);
        Panel(P(0,300,0),X*600,-Z*600,Iron);
        _mode=0;
        Flush("Cloud vault");
    }

    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if (scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
            return "Stop playback and save edits before regenerating.";
        if (scene.path!=ScenePath)
        {
            if (File.Exists(ScenePath)) scene=EditorSceneManager.OpenScene(ScenePath);
            else scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
        Array.Clear(Density,0,Density.Length);
        Positions.Clear();
        Intensities.Clear();
        Used.Clear();
        _tris=0;
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("After Rain");
        AssetDatabase.Refresh();
        Textures();
        var cam=Rig();
        District();
        Roofs();
        Terrace();
        Services();
        StreetLife();
        Skyline();
        Air();
        Illuminate();
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved=EditorSceneManager.SaveScene(scene,ScenePath);
        if (SceneView.lastActiveSceneView!=null)
        {
            var sv=SceneView.lastActiveSceneView;
            var ct=cam.transform;
            sv.LookAtDirect(ct.position+ct.forward*8,ct.rotation,8*Sin(sv.cameraSettings.fieldOfView*Deg2Rad*.5f));
            sv.sceneViewState.showImageEffects=true;
            sv.Repaint();
        }
        return $"Saved {saved} / {_tris} triangles / {Positions.Count} emitters / {Used.Count} groups";
    }
}

} // namespace AfterRain.Editor
