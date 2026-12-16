using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Spire(V p, float width, float height, int light, bool capital)
    {
        var w = width;
        var baseTint = Metal();
        var crown = p+Y*height;
        var flanks = w*.36f;
        Box(p+Y*height*.5f,w,height,w*.69f,baseTint,Glass);
        Box(p+Y*height*.5f,w*.67f,height,w,baseTint,Glass);
        for (var j = -1; j <= 1; j += 2)
        {
            var q = p+X*(j*w*.405f)-Z*(w*.411f);
            var u = (X+Z*j).normalized;
            var n = V.Cross(Y,u);
            Box(q+Y*height*.5f,u*(w*.26f),Y*height,n*(w*.095f),Steel,Glass);
            var t = capital ? .86f : R(.52f,.85f);
            var a = p+X*(j*w*.55f);
            Box(a+Y*(height*t*.5f),flanks,height*t,w*.7f,Metal(),Glass);
            Box(a+Y*(height*t),flanks*.67f,w*.66f,w*.57f,Metal(),Glass);
            for (var i = 0; i < 6; i++)
            {
                var h = R(.59f,.95f)*height;
                var strip = q+n*(w*.051f)+u*(w*R(-.119f,.119f));
                Box(strip+Y*(h*.5f),u*R(.08f,.24f),Y*h,n*.16f,Metal());
                Box(strip+Y*h,.175f,.24f,.175f,Red,6);
                if (i%2==0)
                    Box(strip+n*.115f+Y*(h*.84f),.09f,R(1,4),.09f,light,3);
            }
            for (var k = 0; k < 3; k++)
            {
                var tower = crown+X*(j*R(.17f,.41f)*w)+Z*R(-.22f,.2f)*w;
                var h = R(2,8);
                Tube(tower,tower+Y*h,.11f,Steel);
                Box(tower+Y*h,.16f,.21f,.16f,Red,9);
            }
        }
        var peak = crown;
        for (var j = 0; j < 5; j++)
        {
            var h = width*R(.078f,.2f);
            w *= R(.65f,.97f);
            Box(peak+Y*h*.5f,w,h,w*.82f,baseTint,Glass);
            if (j%2==0)
                Box(peak+Y*h-Z*(w*.416f),w*.83f,.078f,.088f,light,2.79f);
            peak += Y*h;
        }
        var tip = peak+Y*R(2,6);
        Tube(peak,tip,.16f,Steel);
        Box(tip,.31f,.26f,.31f,Red,7);
        if (capital)
        {
            var logo = crown - Z*(width*.515f)-Y*(width*.69f);
            Box(logo+Z*.08f,width*.56f,width*1.35f,.124f,Ink);
            Emblem(logo,width*.275f);
            Halo(logo-Z*3.8f,width*1.69f,width*1.97f,0xff481c,.31f);
        }
        else
        {
            var band = crown-Z*(width*.52f)-Y*(width*.77f);
            Box(band,width*.18f,width*1.48f,.16f,light,2.66f);
            Halo(band-Z*.67f,width*2.14f,width*3.56f,light,.18f);
        }
    }

    void Emblem(V center, float r)
    {
        V P(float x, float y) => center + (X*x*.72f+Y*y)*r;
        void Line(V a, V b) => Beam(a,b,r*.049f,0xff4916,r*.048f,8);
        for (var i = 0; i < 48; i++)
        {
            var t = PI*i/24;
            var t2 = PI*(i+1)/24;
            Line(P(Cos(t),Sin(t)),P(Cos(t2),Sin(t2)));
        }
        for (var s = -1; s <= 1; s += 2)
        {
            Line(P(0,.83f),P(s*.62f,0));
            Line(P(s*.62f,0),P(0,-.83f));
            Line(P(s*.57f,.82f),P(s*.29f,0));
            Line(P(s*.29f,0),P(s*.57f,-.82f));
            Line(P(s,.12f),P(0,0));
        }
        Line(P(0,1.22f),P(0,-1.22f));
    }

    void Heights()
    {
        Spire(new V(32,-5,95),14.7f,59,Amber,true);
        Spire(new V(66,-4,107),9.3f,54,Pink,false);
        Spire(new V(18,0,79),5.9f,39,Blue,false);
        Spire(new V(50,0,87),3.35f,34,Cyan,false);
        Spire(new V(77,0,82),6.41f,41,Red,false);
        Spire(new V(-4,-2,121),16,85,Pink,false);
        Finish("Orbital exchange");
        for (var layer = 0; layer < 3; layer++)
        {
            for (var i = 0; i < 25; i++)
            {
                var p = new V(-13+i*4.18f+R(-1,1),-3,R(42,56)+13*layer);
                if (Abs(p.x)<5.8f && layer==0) p.x -= 13;
                var w = R(2.14f,5.47f);
                var h = R(11,21+layer*6);
                Box(p+Y*h*.5f,w,h,w,Metal(),Glass);
                var top = p+Y*h;
                for (var j = 0; j < 4; j++)
                {
                    var q = top+new V(R(-w,w),0,R(-w,w))*.34f;
                    var height = R(.46f,3.5f);
                    Box(q+Y*height*.5f,w*.32f,height,w*.34f,Metal(),Glass);
                    if (j == 0)
                    {
                        Tube(q,q+Y*(height+1.89f),.053f,Steel);
                        Box(q+Y*(height+1.89f),.091f,.133f,.091f,Red,6);
                    }
                }
                if (i%3 == 1)
                {
                    var tint = I(2)==0 ? Pink : Cyan;
                    var a = top-Y*2.84f-Z*(w*.5f+.19f);
                    Sign(a,X,i%2==0 ? "空" : "花園",1.11f,tint,true,12);
                    Halo(a-Z*1.35f,6.64f,8.54f,tint,.147f);
                }
                if (layer == 2 && i%2==0)
                {
                    var tint = I(2)==0 ? Pink : Blue;
                    var a = top+Y*R(3,9);
                    Tube(top,a,.19f,Ink);
                    Box(a,.32f,4,.4f,tint,6);
                    Halo(a-Z*1.41f,5.35f,12.6f,tint,.39f);
                }
            }
            Finish($"Uptown {layer}");
        }
    }
}

} // namespace AfterRain.Editor
