using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Case(V p, V u, float w, float h, float d, int color)
    {
        var n = V.Cross(Y,u);
        p += Y*h*.5f;
        Box(p,u*w,Y*h,n*d,color);
        for (var j = -1; j <= 1; j += 2)
        {
            var a = p+u*(j*(w*.5f-.054f));
            var b = p+Y*(j*(h*.5f-.071f));
            Box(a,u*.086f,Y*(h+.022f),n*(d+.055f),Ink);
            Box(b,u*(w+.044f),Y*.089f,n*(d+.063f),Steel);
            for (var k = -1; k <= 1; k += 2)
            {
                var latch = a+Y*(k*(h*.5f-.137f))+n*(d*.5f+.037f);
                Box(latch,u*.124f,Y*.18f,n*.039f,Black);
                Box(latch+n*.026f,u*.068f,Y*.11f,n*.033f,Steel);
                Box(latch+n*.049f,u*.051f,Y*.025f,n*.02f,Brass);
            }
            var grip = p+n*j*(d*.5f+.02f)+Y*(h*.22f);
            Box(grip,u*(w*.35f),Y*.123f,n*.043f,Ink);
            Box(grip+Y*.028f,u*(w*.31f),Y*.032f,n*.083f,Zinc);
        }
        var tag = p+n*(d*.5f+.006f)-u*(w*.17f)-Y*(h*.13f);
        Face(tag,u*.164f,Y*.095f,Bone);
        for (var i = 0; i < 9; i++)
            Face(tag+n*.003f+u*(i-4)*.015f,u*R(.004f,.013f),Y*.071f,Ink);
    }

    void Plant(V basePos, float size)
    {
        var p = basePos+Y*(size*.53f);
        var pot = I(2)==0 ? Oxide : Steel;
        Tube(basePos,p,.214f*size,pot,12,Pipe,.32f*size);
        Tube(p-Y*.08f*size,p,.346f*size,pot,12);
        Tube(p,p-Y*.043f,.345f*size,Ink,12,Pipe,0);
        for (var i = 0; i < 23; i++)
        {
            var azimuth = R(0,PI*2);
            var side = new V(Cos(azimuth),0,Sin(azimuth))*size;
            var width = V.Cross(side,Y)*R(.032f,.076f);
            var tip = p+Y*R(.09f,.89f)*size+side*R(.26f,.63f);
            var mid = (p+tip)*.5f+Y*size*R(.16f,.46f);
            var leaf = I(3)==0 ? 0xa59a37 : I(2)==0 ? 0x51813a : 0x476e3b;
            V Stem(float k) => V.Lerp(V.Lerp(p,mid,k),V.Lerp(mid,tip,k),k);
            for (var j = 0; j < 6; j++)
            {
                var t = j/6f;
                var a = Stem(t);
                var b = Stem(t+1f/6);
                var w0 = width*Sin(PI*t);
                var w1 = width*Sin(PI*(t+1f/6));
                var ridge = Y*(size*.012f);
                Quad(a-w0,b-w1,b+ridge,a+ridge,leaf,Pipe);
                Quad(a+ridge,b+ridge,b+w1,a+w0,0x354b33,Pipe);
            }
        }
    }

    void Props()
    {
        Case(new V(-3.34f,0,4.35f),X,1.13f,1.42f,.95f,Steel);
        Case(new V(-4.38f,0,4.16f),X,.79f,1.92f,.96f,0x555272);
        Case(new V(-3.22f,0,3.48f),X,.82f,.78f,.71f,Teal);
        Plant(new V(-2.51f,.02f,4.48f),.79f);
        Plant(new V(-2.16f,.02f,4.7f),.44f);
        Case(new V(3.41f,0,5.36f),X,1.02f,1.42f,1.26f,Teal);
        Case(new V(3.44f,1.45f,5.39f),X,.93f,.52f,1.09f,Steel);
        Plant(new V(2.5f,0,6.88f),1.11f);
        for (var i = 0; i < 31; i++)
        {
            var side = I(2)==0 ? -1 : 1;
            var p = new V(side*R(2.41f,3.53f),.01f,R(8.47f,35));
            if (I(3)==0) Plant(p,R(.48f,1.04f));
            else Case(p,(X+Z*R(-.18f,.18f)).normalized,R(.46f,1),R(.45f,1.3f),R(.52f,1.27f),Metal());
        }
        for (var j = -1; j <= 1; j += 2)
        {
            for (var i = 0; i < 3; i++)
            {
                var a = new V(j*(2.97f+.23f*i),.118f+i*.046f,.5f);
                Tube(a,a+Z*22,.094f,Metal(),10);
                for (var k = 1; k < 21; k++)
                {
                    var b = a+Z*(k+.12f*i);
                    Tube(b,b+Z*.136f,.114f,Ink);
                    Tube(b+Z*.028f,b+Z*.091f,.117f,Steel);
                }
            }
        }
        Finish("Pots and freight");
    }
}

} // namespace AfterRain.Editor
