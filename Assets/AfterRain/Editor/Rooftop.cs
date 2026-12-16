using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void WaterTank(V p, float r, float h)
    {
        for (var i = 0; i < 8; i++)
        {
            var t = PI*i/4;
            var dir = X*Cos(t)+Z*Sin(t);
            var foot = p+dir*r*.72f;
            Beam(foot,foot+Y*.62f,.149f,Steel);
            var strut = p+dir*r;
            Tube(strut+Y*.6f,strut+Y*(h+.6f),.036f,Ink);
        }
        p += Y*.6f;
        Tube(p,p+Y*h,r,0x454058,24);
        for (var i = 0; i <= 4; i++)
        {
            var a = p+Y*h*i*.25f;
            Tube(a-Y*.042f,a+Y*.042f,r+.045f,Ink,24);
            Tube(a+Y*.023f,a+Y*.034f,r+.055f,Zinc,24);
        }
        var top = p+Y*h;
        Tube(top,top+Y*(.38f*r),r+.07f,Steel,24,Pipe,.21f*r);
        Tube(top+Y*(.38f*r),top+Y*(.44f*r),.25f*r,Ink,16);
        Tube(top+Y*(.44f*r),top+Y*(.46f*r),.25f*r,Steel,16,Pipe,0);
        for (var i = -1; i <= 1; i += 2)
            Conduit(p-Z*(r+.13f)+X*i*.28f-Y*.59f,top-Z*(r+.13f)+X*i*.28f+Y*.31f,.028f,Steel);
        for (var j = 0; j < 11; j++)
            Box(p-Z*(r+.13f)+Y*(h+.9f)*j/11-Y*.49f,.57f,.043f,.056f,Steel);
    }

    void Chair(V p)
    {
        var u = (X*.68f+Z*.74f).normalized;
        var n = V.Cross(Y,u);
        var seat = p+Y*.53f;
        Box(seat,u*.66f,Y*.081f,n*.6f,Bone);
        for (var j = -1; j <= 1; j += 2)
        {
            for (var k = -1; k <= 1; k += 2)
            {
                var d = u*j*.29f+n*k*.251f;
                Beam(p+d*1.14f,seat+d*.94f,.069f,Bone);
                Beam(seat+d*.94f,seat+d+Y*.214f,.048f,Bone);
            }
            Box(seat+u*j*.29f+Y*.238f,u*.084f,Y*.051f,n*.64f,Bone);
        }
        for (var i = -3; i <= 3; i++)
        {
            var a = seat-n*.28f+u*i*.086f;
            Beam(a,a+Y*.62f-n*.14f,.052f,Bone);
        }
        Box(seat-n*.42f+Y*.62f,u*.643f,Y*.099f,n*.059f,Bone);
    }

    void RoofBlock(V p, float width, int floors, bool lit)
    {
        Box(p-Y*(floors*1.55f),width,floors*3.1f,width,Metal());
        for (var j = 0; j < floors; j++)
        {
            var a = p-Y*(j*3.1f+1.58f)-Z*(width*.5f+.07f);
            Panel(a,X,width,3.1f,Metal(),false);
            var light = lit && I(3)!=1;
            Window(a+X*(width*.083f)+Z*-.044f,X,width*.49f,1.28f,light ? Amber : Ink,light ? R(1,6) : 0);
            Box(a+Y*1.43f,width,.16f,.44f,Ink);
            if (j==0) Conduit(a-X*width*.39f,a-X*width*.39f+Y*2.19f,.078f,Steel);
        }
        Box(p,width+.14f,.134f,width+.16f,Steel);
        Rail(p-X*width*.49f-Z*width*.46f,p+X*width*.49f-Z*width*.46f);
        if (I(2)==0) Pole(p+X*width*.31f,R(2,4));
        if (I(3)==0) WaterTank(p-Z*.22f,.71f,1.77f);
        else Box(p+Y*.69f,width*.46f,1.38f,width*.47f,Metal());
    }

    void Rooftop()
    {
        var o = new V(35,13,2);
        Deck(.2f,9,13,35,9,"Rain • terrace");
        Box(o+Z*3-Y*6.68f,11.14f,13,8.86f,Ink);
        Rail(o+Z*6.28f-X*5.48f,o+Z*6.28f+X*5.48f,1.03f);
        var left = o-X*3.69f+Z*4.46f;
        Box(left-X*.94f+Y*1.34f,1.93f,2.68f,4.39f,Metal());
        Panel(left+Y*1.33f,Z,4.24f,2.62f,Steel,true);
        Window(left+Y*1.64f+Z*.67f,Z,1.54f,1.34f,Amber,3.3f);
        LightAt(left+Y*1.58f+X*.71f+Z*.47f,Amber,2.89f,4.2f);
        Conduit(left-Z*1.24f+X*.18f,left-Z*1.24f+X*.18f+Y*4.45f,.076f,Ink);
        Pole(left+Z*1.43f+X*.23f,5.73f);
        var h = left+Y*3.12f-Z*2.07f;
        var corner = h+X*2.05f+Z*2.71f-Y*.43f;
        Canvas(h,h+Z*3.69f,corner,h+X*1.64f-Y*.56f,.32f,0xca3930);
        Cable(corner,left+Z*1.43f+Y*3.6f,.067f,.024f);
        Cable(corner,corner-Y*1.08f+X*.48f,.157f,.012f);
        Case(left+X*.55f-Z*1.14f,X,1.14f,1.11f,1.32f,Steel);
        Case(left+X*1.11f-Z*1.54f,X,.83f,.58f,.69f,Oxide);
        Chair(left+X*1.43f+Z*.08f);
        Plant(left+X*1.25f+Z*1.36f,1.05f);
        Plant(left+X*1.75f+Z*1.42f,.61f);
        var right = o+X*3.69f+Z*4.43f;
        Box(right+X*.94f+Y*1.7f,1.93f,3.4f,4.42f,Metal());
        Panel(right+Y*1.7f,-Z,4.41f,3.4f,0x545467,true);
        Letters(right+Y*2.15f-X*.05f+Z*1.63f,-Z,"A7",.72f,Ink,.31f);
        Conduit(right-Z*1.33f-X*.15f,right-Z*1.33f-X*.15f+Y*4,.115f,Steel);
        Conduit(right-X*.161f+Y*1.16f-Z*2,right-X*.161f+Y*1.16f+Z*2,.094f,Steel);
        Switchboard(right+Y*1.77f-Z*.85f-X*.13f,-Z,.64f,.71f);
        Plant(right-X*1.24f+Z*.72f,.97f);
        Case(right-X*.71f,X,.87f,.86f,.97f,Teal);
        Case(right-X*1.11f-Z*1.04f,X,.94f,.49f,.97f,Oxide);
        Pole(right+Z*.48f-X*.26f,5.46f);
        Cable(left+Y*5.61f+Z*1.47f,right+Z*.48f+Y*5.39f,.32f,.024f);
        Cable(right+Z*.48f+Y*4.6f,new V(44.8f,16.3f,21.3f),1.66f,.031f);
        LightAt(right-X*1.37f+Y*1.93f+Z*1.5f,Blue,1.26f,4.1f);
        Finish("A7 • tea terrace");

        for (var row = 0; row < 4; row++)
        {
            for (var i = 0; i < 12; i++)
            {
                if (row == 0 && i <= 3) continue;
                var x = 11.9f+4.68f*i;
                var y = R(7,13+row*1.1f);
                if (Abs(x-35) < 4) y -= 4.2f;
                var p = new V(x,y,15.5f+row*6.66f+R(-.74f,.75f));
                RoofBlock(p,R(3.79f,4.59f),4,true);
            }
            Finish($"Tea district {row}");
        }
    }
}

} // namespace AfterRain.Editor
