using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    readonly System.Collections.Generic.List<(V position, float width, float height, int tint, float power)> _mist = new();

    void Halo(V p, float w, float h, int color, float power) => _mist.Add((p,w,h,color,power));

    void Scatter()
    {
        Halo(new V(0,1.8f,46),9,13,0xff7d48,.32f);
        Halo(new V(-1,5.4f,33),10,14,0xf24799,.125f);
        Halo(new V(-.62f,11,33),12,17,Blue,.081f);
        Halo(new V(-.1f,.96f,18),4.7f,1.52f,Cyan,-.071f);
        Halo(new V(-1.91f,.89f,10.9f),1.45f,2.08f,0xff9b67,-.4f);
        Halo(new V(2.02f,1.19f,14),1.36f,2.87f,0xff9758,-.35f);
        Halo(new V(.47f,1.63f,35.4f),4.7f,4.58f,Amber,-.33f);
        Halo(new V(2.27f,3.21f,7.71f),1.67f,3.55f,Pink,-.17f);
        foreach (var (p,w,h,color,power) in _mist)
        {
            Face(p,X*w,Y*h,color,w);
            var c = Tint(color);
            c.a = (byte)RoundToInt(Clamp01(.5f+.5f*power)*255);
            for (var i = _vertices.Count-4; i < _vertices.Count; i++)
            {
                _colors[i] = c;
                var panel = _panels[i];
                panel.w = h;
                _panels[i] = panel;
            }
        }
        Finish("Steam and halos",UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/AfterRain/Air.mat"));
    }
}

} // namespace AfterRain.Editor
