using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Rail(V a, V b, float height = .99f, int color = Steel)
    {
        var count = CeilToInt(V.Distance(a,b)/1.42f);
        for (var j = 0; j <= count; j++)
        {
            var p = V.Lerp(a,b,j/(float)count);
            Tube(p,p+Y*height,.045f,color);
            Tube(p,p+Y*.15f,.076f,Ink);
            Tube(p+Y*(height-.09f),p+Y*(height+.05f),.065f,Oxide);
            Tube(p+Y*.38f,p+Y*.45f,.053f,Brass);
        }
        Beam(a+Y*.07f,b+Y*.07f,.085f,Ink);
        Tube(a+Y*.41f,b+Y*.41f,.023f,color);
        Tube(a+Y*height,b+Y*height,.058f,color);
        Tube(a+Y*(height+.043f),b+Y*(height+.043f),.018f,Zinc,5);
    }

    void Stairs(V bottom, V step, int count, float width)
    {
        var across = V.Cross(Y,step).normalized;
        var run = new V(step.x,0,step.z);
        var rise = Y*step.y;
        var top = bottom+step*count;
        for (var i = 0; i < count; i++)
        {
            var p = bottom+step*i;
            Box(p+rise*.5f,across*width,rise,run*.16f,0x43394b);
            Box(p+rise+run*.45f,across*width,Y*.065f,run*1.21f,Steel);
            Box(p+rise-run*.12f,across*(width+.045f),Y*.032f,run*.14f,0xff8644,.11f+.23f*Abs(Sin(i*2.3f)));
            for (var j = -1; j <= 1; j += 2)
                Box(p+rise*.56f+across*(j*(width*.5f-.11f)),across*.05f,Y*.05f,run*.25f,Black);
        }
        for (var j = -1; j <= 1; j += 2)
        {
            var a = bottom+across*(j*width*.5f);
            var b = top+across*(j*width*.5f);
            Beam(a-Y*.08f,b-Y*.08f,.115f,Ink,.23f);
            Beam(a+Y*.09f,b+Y*.09f,.13f,Steel,.038f);
            Rail(a,b,.89f);
            Beam(a+Y*.93f,b+Y*.93f,.078f,Brass,.048f,Pipe);
        }
    }

    void Bridge(float z, float y, float skew, float span, float width)
    {
        var dir = (X+Z*skew).normalized;
        var cross = V.Cross(dir,Y);
        var mid = Z*z+Y*y;
        var a = mid-dir*span*.5f;
        var b = mid+dir*span*.5f;
        Box(mid-Y*.18f,dir*span,Y*.32f,cross*width,0x453546);
        for (var i = -1; i <= 1; i += 2)
        {
            var d = cross*(i*width*.5f);
            Rail(a+d,b+d);
            Beam(a+d-Y*.06f,b+d-Y*.06f,.16f,Steel,.13f);
            Beam(a+d-Y*.52f,b+d-Y*.52f,.17f,Ink,.09f);
            Tube(a+d-Y*.67f,b+d-Y*.67f,.091f,Metal());
            for (var j = 0; j < 12; j++)
            {
                var p = V.Lerp(a,b,(j+.5f)/12);
                var w = span/12;
                Box(p+d-Y*.32f,dir*(w-.024f),Y*.39f,cross*.1f,Metal());
                Beam(p+d-dir*w*.48f,p+d-dir*w*.48f-Y*.64f,.075f,Ink);
                Beam(p+d-dir*w*.48f-Y*.51f,p-d-dir*w*.48f-Y*.51f,.115f,Steel);
                for (var k = -1; k <= 1; k += 2)
                    Box(p+d*1.067f-Y*.32f+dir*k*(w*.5f-.088f),.045f,.05f,.046f,Zinc,Pipe);
                if (j%4 == 1)
                    Box(p+d*1.09f-Y*.15f,dir*.21f,Y*.04f,cross*.05f,Amber,2);
            }
            var joint = mid+dir*(i*(span*.5f-1));
            Beam(joint-Y*.45f,joint-Y*2.4f+dir*i*2.45f,.28f,Steel,.24f);
            Beam(joint-Y*.52f,joint-Y*1.8f+dir*i*2.45f,.1f,Oxide);
            Tube(a+d+Y*.18f,b+d+Y*.18f,.052f,Oxide);
        }
        for (var j = -1; j <= 1; j += 2)
        {
            var p = mid+dir*(j*span*.31f);
            Box(p+Y*.031f,dir*.87f,Y*.06f,cross*.94f,Steel);
            for (var i = -2; i <= 2; i++)
                Box(p+Y*.071f+dir*(i*.14f),dir*.047f,Y*.019f,cross*.61f,Ink);
            var marker = p-cross*(width*.5f+.066f)+Y*.26f;
            Box(marker,.158f,.26f,.148f,Black);
            Box(marker+Y*.031f-Z*.072f,.11f,.072f,.071f,Amber,4);
            Halo(marker-Z*.19f,.88f,.77f,Amber,.21f);
            LightAt(marker+Y*.61f, j<0 ? Amber : Pink, .88f, 2.21f);
        }
        Cable(a-Y*.56f,b-Y*.64f,.59f,.026f);
        Cable(a-Y*.5f,b-Y*.6f,.76f,.015f);
        Finish($"Footbridge {z}");
    }

    void Deck(float start, float end, float y, float center, int columns, string name)
    {
        const float w = 1.24f, d = 1.03f;
        for (var z = start; z < end; z += d)
        {
            for (var i = 0; i < columns; i++)
            {
                var p = new V(center+(i-(columns-1)*.5f)*w,y+R(-.006f,.006f),z);
                Face(p,X*(w-.017f),Z*(d-.015f),Metal(),Wet);
                if (z > 18 || I(3) == 0) continue;
                for (var k = -1; k <= 1; k += 2)
                {
                    for (var j = -1; j <= 1; j += 2)
                    {
                        var a = p+X*(k*(w*.5f-.062f))+Z*(j*(d*.5f-.062f));
                        Face(a+Y*.004f,X*.057f,Z*.057f,Black);
                        Face(a+Y*.007f,X*.028f,Z*.028f,Steel,Pipe);
                    }
                    if (I(5) == 0)
                        for (var j = -4; j <= 4; j++)
                            Face(p+X*(k*.47f)+Z*(j*.045f)+Y*.009f,X*.15f,Z*.021f,Black);
                }
            }
        }
        Box(new V(center,y-.15f,(start+end)*.5f),columns*w,.26f,end-start+1.1f,Black);
        Finish(name);
    }

    void Pole(V p, float height)
    {
        var t = p+Y*height;
        Tube(p,t,.104f,Ink,10,Pipe,.076f);
        for (var j = 0; j < 3; j++)
        {
            var c = t-Y*j*.48f;
            Tube(c-Y*.18f,c+Y*.074f,.13f,Steel);
            Box(c,1.56f,.098f,.14f,Metal());
            for (var k = -1; k <= 1; k += 2)
            {
                var b = c+X*(k*.61f);
                Tube(b,b+Y*.23f,.045f,Steel);
                for (var m = 0; m < 3; m++)
                    Tube(b+Y*(.07f+m*.06f),b+Y*(.11f+m*.06f),.079f,Teal);
            }
        }
        Box(t-Y*1.8f,.53f,.9f,.45f,Steel);
        Box(t-Y*1.4f,.57f,.062f,.5f,Ink);
        Cable(t-X*.51f,t-Y*1.92f-X*.22f,1.13f,.022f);
    }
}

} // namespace AfterRain.Editor
