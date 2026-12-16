using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Window(V p, V u, float w, float h, int tint, float radiance)
    {
        var n = V.Cross(Y,u);
        Box(p,u*(w+.19f),Y*(h+.19f),n*.17f,Ink);
        Face(p+n*.095f,u*w,Y*h,tint,radiance);
        if (radiance > 0) Halo(p+n*.32f,w*1.91f,h*2.32f,tint,radiance*.031f);
        var count = Max(2,RoundToInt(w/.6f));
        for (var j = 0; j <= count; j++)
        {
            var a = p+u*(w*(j/(float)count-.5f));
            Box(a+n*.118f,u*.063f,Y*(h+.16f),n*.09f,Metal());
            if (j == count) continue;
            var blind = R(.08f,.55f)*h;
            Box(a+u*(w/count*.5f)+Y*((h-blind)*.5f)+n*.109f,u*(w/count),Y*blind,n*.02f,Metal());
        }
        foreach (var j in new[]{-.5f,.22f,.5f})
            Box(p+n*.13f+Y*(h*j),u*(w+.18f),Y*.073f,n*.145f,Steel);
        Box(p+n*.14f-Y*(h*.5f+.09f),u*(w+.31f),Y*.082f,n*.41f,Metal());
    }

    void Vent(V p, V u, float size)
    {
        var n = V.Cross(Y,u);
        Box(p+n*size*.19f,u*size*1.42f,Y*size,n*size*.38f,Metal());
        var center = p+n*size*.396f;
        var fan = center-u*size*.18f;
        Tube(fan,fan+n*.058f,size*.423f,Zinc,16);
        Tube(fan+n*.046f,fan+n*.052f,size*.413f,Black,16,Pipe,0);
        for (var j = 0; j < 7; j++)
        {
            var t = j*PI*2/7;
            var dir = (u*Cos(t)+Y*Sin(t))*size;
            var perp = V.Cross(dir,n);
            Quad(fan+n*.054f,fan+dir*.38f+n*.054f,fan+dir*.34f+perp*.16f+n*.054f,fan+perp*.085f+n*.054f,Steel,Pipe);
        }
        for (var j = -4; j <= 4; j++)
        {
            var h = j*.085f;
            var w = Sqrt(.42f*.42f-h*h);
            Box(fan+n*.074f+Y*(h*size),u*(2*w*size),Y*.014f,n*.016f,Ink,Pipe);
            Box(center+u*size*.49f+Y*(h*size*.82f),u*size*.25f,Y*(.04f*size),n*.04f,Black);
        }
        for (var j = -1; j <= 1; j += 2)
            Box(p+u*(j*size*.57f)-Y*(size*.54f)+n*size*.25f,u*.077f,Y*.069f,n*size*.56f,Ink);
        Cable(p+u*size*.65f,p+u*size*.93f-Y*.31f,.6f,.025f);
    }

    void Panel(V p, V u, float w, float h, int color, bool detailed)
    {
        var n = V.Cross(Y,u);
        Box(p-n*.049f,u*(w-.028f),Y*(h-.025f),n*.098f,color);
        for (var j = -1; j <= 1; j += 2)
        {
            var a = p+u*(j*(w*.5f-.047f));
            Box(a,u*.066f,Y*h,n*.081f,Ink);
            if (!detailed) continue;
            for (var k = -1; k <= 1; k += 2)
            {
                var b = a+Y*(k*(h*.5f-.165f));
                Box(b,u*.215f,Y*.19f,n*.111f,Steel);
                for (var m = -1; m <= 1; m += 2)
                    Box(b+u*m*.063f+n*.06f,u*.038f,Y*.048f,n*.027f,Black);
            }
        }
        if (!detailed) return;
        var tag = p+Y*(h*.5f-.37f)+u*(w*.5f-.31f);
        Face(tag+n*.007f,u*.27f,Y*.146f,Ink);
        Face(tag+n*.011f,u*.18f,Y*.063f,I(3)==1 ? Oxide : Zinc);
        for (var j = 0; j < 4; j++)
            Face(tag+n*.012f-Y*(.012f*j)+u*.012f,u*.135f,Y*.007f,Ink);
    }

    void Store(V p, V u, bool hero)
    {
        var n = V.Cross(Y,u);
        var tint = hero ? 0xff5c34 : I(3)==0 ? 0xff6737 : 0xff6b35;
        Box(p+Y*1.34f,u*3.65f,Y*2.68f,n*.21f,Ink);
        Window(p+Y*1.32f+n*.1f+u*.51f,u,2.18f,1.76f,tint,R(1.74f,3.9f));
        var door = p-u*1.15f+n*.18f;
        Box(door+Y*1.21f,u*1.15f,Y*2.42f,n*.12f,Metal());
        Face(door+Y*1.45f+n*.071f,u*.88f,Y*1.71f,tint,hero ? 3.2f : .72f);
        for (var j = 0; j < 4; j++)
            Box(door+n*.081f+Y*(.73f+.41f*j),u*.91f,Y*.045f,n*.04f,Steel);
        Tube(door+n*.16f+u*.36f+Y*.76f,door+n*.16f+u*.36f+Y*1.29f,.029f,Brass);
        for (var j = -1; j <= 1; j += 2)
        {
            var post = p+u*(j*1.84f)+n*.19f;
            Box(post+Y*1.36f,u*.16f,Y*2.72f,n*.25f,Metal());
            Beam(post+Y*1.81f,post+Y*2.72f+n*.99f,.087f,Steel);
            Box(post+Y*2.63f+n*.56f,u*.094f,Y*.087f,n*1.19f,Ink);
        }
        var roof = p+Y*2.81f+n*.68f;
        Box(roof,u*4.05f,Y*.14f,n*1.54f,Metal());
        for (var j = -7; j <= 7; j++)
            Box(roof+u*(j*.26f),u*.05f,Y*.18f,n*1.56f,Ink);
        Box(roof-Y*.145f,u*2.28f,Y*.13f,n*.29f,Ink);
        Tube(roof-u*.98f-Y*.24f,roof+u*.98f-Y*.24f,.044f,0xffb652,8,9.9f);
        Halo(roof-Y*.34f,3.43f,.97f,Amber,.26f);
        LightAt(p+Y*1.72f+n*.96f,tint,hero ? 6.5f : 3.45f,6.4f);
    }

    void Building(int side, int bay)
    {
        var z = 1.5f + bay*4.62f;
        var u = Z*(-side);
        var n = X*(-side);
        var near = bay < 5;
        var x = side*(4.02f + R(-.19f,.26f));
        if (side < 0 && bay < 2) x -= 2.13f;
        if (side > 0 && bay == 1) x += .85f;
        var count = 3 + I(4);
        var basePos = new V(x,0,z);
        Box(basePos-n*3.18f+Y*(count*1.55f),6,3.1f*count,4.59f,Ink);
        for (var floor = 0; floor < count; floor++)
        {
            var a = basePos+Y*(floor*3.1f)+n*R(-.13f,floor>1 ? .54f : .08f);
            var c = a+Y*1.55f;
            Box(c-n*.56f,u*4.58f,Y*3.07f,n*.91f,Metal());
            var detail = near && floor < 3;
            if (near)
            {
                for (var j = -1; j <= 1; j++)
                    Panel(c+u*(j*1.52f),u,1.52f,3.02f,Metal(),detail);
            }
            Box(a,u*4.6f,Y*.15f,n*.32f,Ink);
            Box(a+Y*.12f,u*4.58f,Y*.06f,n*.27f,Steel);
            var hero = side == -1 && bay == 1 && floor == 1;
            if (hero || (floor == 0 && bay > 0 && (bay > 1 || side == 1) && I(5) != 1))
            {
                Store(a+n*.08f,u,hero);
            }
            else
            {
                var lit = I(3) != 0;
                var tint = lit ? (I(6)==0 ? 0x76cfff : I(2)==1 ? Amber : Gold) : Ink;
                if (floor > 0 || I(2)==0)
                    Window(c+u*.42f+n*.045f,u,R(1.22f,2.75f),R(.84f,1.62f),tint,lit ? R(.7f,3.9f) : 0);
                if (lit && z < 26 && floor > 0)
                    LightAt(c+n*.87f+u*.4f,tint,1.46f,3.56f);
                if (detail && I(3)!=1) Vent(c-u*1.44f+n*.083f,u,R(.53f,.81f));
                if (floor > 0 && I(3)==1)
                {
                    Box(a+n*.54f,u*4.59f,Y*.17f,n*1.23f,Metal());
                    Rail(a+n*1.1f-u*2.24f,a+n*1.1f+u*2.24f,.93f);
                }
            }
            Tube(a+Y*2.91f-u*2.31f+n*.21f,a+Y*2.91f+u*2.31f+n*.21f,.074f,Metal());
            if (!near) continue;
            for (var j = 0; j < 2; j++)
            {
                var pole = a+u*(1.96f+j*.18f)+n*.23f;
                Tube(pole,pole+Y*3.1f,.056f+j*.026f,Metal());
                for (var k = 0; k < 4; k++)
                    Tube(pole+Y*(k*.87f),pole+Y*(k*.87f+.082f),.078f+j*.026f,Steel);
                Cable(a+u*2.08f+n*.24f+Y*2.92f,a-u*2.2f+n*.26f+Y*2.95f,R(.16f,.74f),.013f+j*.005f);
            }
        }
        var roof = basePos + Y*(count*3.1f);
        Box(roof-n*2.5f,5.6f,.18f,4.59f,Metal());
        Rail(roof-u*2.25f,roof+u*2.25f);
        Pole(roof-n*R(.44f,2.54f),R(1.5f,4));
        Finish($"{(side < 0 ? "West" : "East")} • {bay:00}");
    }
}

} // namespace AfterRain.Editor
