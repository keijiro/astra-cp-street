using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Sign(V p, V right, string text, float size, int color, bool vertical = true, float power = 8.4f)
    {
        var n = V.Cross(Y,right);
        var w = size*(vertical ? 1.29f : text.Length*.8f+.43f);
        var h = size*(vertical ? text.Length*.95f+.51f : 1.23f);
        Box(p-n*.145f,right*(w+.11f),Y*(h+.11f),n*.27f,Black);
        Face(p,right*w,Y*h,color,.068f);
        Letters(p+n*.016f,right,text,size,color,power,vertical);
        for (var j = -1; j <= 1; j += 2)
        {
            var a = p+right*(j*w*.5f);
            var b = p+Y*(j*h*.5f);
            Beam(a-Y*h*.5f,a+Y*h*.5f,.042f,Steel);
            Beam(b-right*w*.5f,b+right*w*.5f,.042f,Steel);
            var strip = a-right*(j*.039f)+n*.012f;
            Beam(strip-Y*(h*.5f-.04f),strip+Y*(h*.5f-.04f),.014f,color,.016f,.95f);
            strip = b-Y*(j*.04f)+n*.012f;
            Beam(strip-right*(w*.5f-.04f),strip+right*(w*.5f-.04f),.014f,color,.016f,.95f);
            for (var k = -1; k <= 1; k += 2)
                Box(a+Y*(k*h*.38f),right*.1f,Y*.14f,n*.34f,Ink);
        }
        Halo(p+n*.24f, w*2.4f+1, h*1.52f+.53f, color, .124f);
        if (p.z < 39) LightAt(p+n*.54f,color,size*4.8f,7.67f+size);
    }

    void Blade(int side, float z, float y, string text, float size, int color, float reach)
    {
        var p = new V(side*(3.95f-reach),y,z);
        var face = (X - side*Z*.21f).normalized;
        Sign(p,face,text,size,color);
        var h = size*(text.Length*.95f+.51f);
        for (var j = -1; j <= 1; j += 2)
        {
            var a = p+Y*(j*h*.39f)+Z*.2f;
            Beam(a,a+X*(side*(reach+.45f)),.085f,Steel);
            Beam(a+X*(side*.27f),a+X*(side*(reach+.16f))+Y*.49f,.047f,Ink);
            Tube(a,a+Y*.25f,.05f,Oxide);
        }
        Cable(p+Y*h*.5f,p+X*side*(.43f+reach)+Y*(h*.5f+.47f),.36f,.02f);
    }

    void Cat(V origin, float size, int color)
    {
        var r = (X+Z*.23f).normalized;
        var n = V.Cross(Y,r);
        Box(origin-n*.13f,r*size,Y*(size*.9f),n*.21f,Ink);
        Face(origin,r*size,Y*(size*.9f),color,.05f);
        V P(float x,float y) => origin+(r*x+Y*y)*size+n*.026f;
        void Stroke(float a,float b,float c,float d)
          => Beam(P(a,b),P(c,d),size*.021f,color,size*.018f,5.8f);
        for (var s = -1; s <= 1; s += 2)
        {
            Stroke(0,.205f,s*.14f,.196f);
            Stroke(s*.14f,.196f,s*.295f,.334f);
            Stroke(s*.295f,.334f,s*.336f,.09f);
            Stroke(s*.336f,.09f,s*.389f,-.022f);
            Stroke(s*.389f,-.022f,s*.33f,-.19f);
            Stroke(s*.33f,-.19f,s*.19f,-.283f);
            Stroke(s*.19f,-.283f,0,-.32f);
            Stroke(s*.05f,-.139f,0,-.106f);
            Stroke(s*.05f,-.139f,s*.091f,-.107f);
            Stroke(s*.298f,-.075f,s*.45f,-.034f);
            Stroke(s*.298f,-.123f,s*.437f,-.15f);
            for (var k = 0; k < 12; k++)
            {
                var a = PI*k/6;
                var b = PI*(k+1)/6;
                Stroke(s*.161f+Cos(a)*.035f,Sin(a)*.052f,s*.161f+Cos(b)*.035f,Sin(b)*.052f);
            }
        }
        Sign(origin-Y*size*.72f,r,"BAR",size*.35f,color,false);
        Halo(origin+n*.25f,size*2.31f,size*1.9f,color,.164f);
        LightAt(origin+n*.58f,color,3.5f,4);
    }

    void Signs()
    {
        Blade(1,7.2f,4.41f,"夢じゃない",.56f,Pink,1.06f);
        Blade(-1,9.72f,4.75f,"夜の果てで",.42f,Red,.69f);
        Blade(-1,17.9f,2.43f,"ここにいる",.61f,Cyan,2.35f);
        Cat(new V(-2.16f,3.23f,12.24f),1.19f,Pink);
        Blade(1,14.5f,4.77f,"湯",.92f,Red,.98f);
        Blade(1,23,3.54f,"またどこかで",.6f,Cyan,1.83f);
        Blade(-1,26,4.7f,"珈琲",.79f,Pink,1.21f);
        Blade(1,29.7f,5.2f,"電気街",.87f,Red,1.67f);
        Blade(-1,38,3.36f,"夜の街",.75f,Red,1.08f);
        Blade(1,41,5.5f,"月光",.95f,Violet,1.54f);
        Sign(new V(3.3f,3.49f,10.33f),-Z,"KAZE",.53f,Blue,false);
        Sign(new V(-3.33f,7.16f,8.2f),Z,"A7",.47f,Blue,false);
        Finish("Electric lettering");
    }
}

} // namespace AfterRain.Editor
