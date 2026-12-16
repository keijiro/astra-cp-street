using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    // Sewn canvas hangs between four fixing points. The hems and stays are
    // geometry so they cast a silhouette from the upper streets too.
    void Canvas(V a, V b, V c, V d, float sag, int color)
    {
        const int U = 23, VCount = 12;
        var n = V.Cross(b-a,d-a).normalized;
        V Cloth(float u, float v)
        {
            var p = V.Lerp(V.Lerp(a,b,u),V.Lerp(d,c,u),v);
            var belly = Sin(u*PI)*(.41f+.59f*v)+Sin(v*PI)*.51f;
            var folds = Sin(u*27 + v*3.2f) + .4f*Sin(64*u-5*v);
            return p - Y*(belly*sag) + n*(.064f*folds + .11f*Sin(PI*u)*Sin(PI*v));
        }
        for (var i = 0; i < U; i++)
        {
            for (var j = 0; j < VCount; j++)
            {
                var u = i/(float)U;
                var v = j/(float)VCount;
                var p = Cloth(u,v);
                var q = Cloth(u+1f/U,v);
                var r = Cloth(u+1f/U,v+1f/VCount);
                var s = Cloth(u,v+1f/VCount);
                Quad(p,q,r,s,color,Pipe);
                if (j == VCount-1) Tube(r,s,.022f,Ink,5);
                if (i%8 == 0) Tube(p,s,.012f,0x411e34,4);
                if (i == U-1) Tube(q,r,.019f,Ink,4);
            }
        }
        Tube(a,b,.042f,Steel);
        for (var j = 0; j <= 4; j++)
        {
            var p = V.Lerp(a,b,j*.25f);
            Box(p,.068f,.124f,.094f,Brass);
        }
    }

    void Conduit(V a, V b, float r, int color)
    {
        var dir = (b-a).normalized;
        Tube(a,b,r,color,10);
        var count = CeilToInt(V.Distance(a,b)/1.29f);
        for (var i = 0; i <= count; i++)
        {
            var p = V.Lerp(a,b,i/(float)count);
            Tube(p-dir*r*.65f,p+dir*r*.65f,r*1.38f,Ink);
            Tube(p-dir*r*.42f,p+dir*r*.42f,r*1.43f,Steel);
            Tube(p+dir*r*.48f,p+dir*r*.56f,r*1.47f,Brass);
        }
    }

    void Switchboard(V p, V u, float width, float height)
    {
        var n = V.Cross(Y,u);
        Box(p,u*width,Y*height,n*.19f,Ink);
        var panel = p+n*.107f;
        Box(panel,u*(width-.06f),Y*(height-.069f),n*.058f,Steel);
        Box(panel+Y*(height*.5f),u*(width+.068f),Y*.054f,n*.19f,Ink);
        for (var j = 0; j < 6; j++)
            Box(panel+n*.03f+Y*(height*.28f-j*.034f),u*(width*.57f),Y*.019f,n*.048f,Ink);
        var tag = panel+n*.043f-Y*(height*.21f);
        Face(tag,u*.247f,Y*.115f,Black);
        Face(tag+n*.008f,u*.217f,Y*.084f,Oxide);
        Letters(tag+n*.016f,u,"高圧",.089f,Bone,.33f);
        for (var i = -1; i <= 1; i++)
        {
            var a = p+u*(i*.111f)-Y*(height*.5f);
            Tube(a,a-Y*.103f,.038f,Ink);
            Tube(a-Y*.074f,a-Y*.13f,.029f,Brass);
            Cable(a,a-u*.39f-Y*1.36f,.39f+i*.08f,.016f,Ink);
        }
    }

    void DetailStreet()
    {
        var wall = new V(-5.09f,4.41f,8.13f);
        Panel(wall,X,2.61f,3.11f,0x443444,true);
        Panel(wall+Y*3.11f,X,2.61f,3.11f,0x38415e,true);
        var lintel = wall+Y*1.07f-Z*.28f;
        Box(lintel,2.42f,.32f,.38f,Steel);
        Tube(lintel-X*.89f-Y*.17f,lintel+X*.88f-Y*.17f,.035f,Amber,8,13);
        Canvas(lintel-X*.86f,lintel+X*.87f,lintel+X*.87f-Y*1.25f-Z*.13f,
               lintel-X*.86f-Y*1.39f-Z*.12f,.28f,0xe83829);
        var post = new V(-3.91f,0,7.82f);
        Conduit(post,post+Y*10,.092f,0x4c4250);
        Conduit(post+X*.228f,post+X*.228f+Y*9.74f,.052f,Oxide);
        LightAt(wall-Z*1.15f+Y*.4f,0xff5525,2.1f,2.9f);
        Box(new V(-4.24f,6.21f,5.7f),3.92f,.23f,5.67f,Steel);
        for (var j = 0; j < 8; j++)
        {
            var p = new V(-4.24f,6.06f,3.1f+j*.7f);
            Box(p,4.04f,.18f,.114f,Ink);
            if (j%3==0) Beam(p-X*1.41f-Y*1.43f,p+X*.23f,.14f,Steel);
        }
        Conduit(new V(-2.34f,6,2.9f),new V(-2.34f,6,8.51f),.081f,Ink);
        Cable(new V(-3.9f,6.08f,6.5f),new V(3.95f,6.35f,8.67f),.92f,.024f);
        Cable(new V(-3.6f,6.19f,6.61f),new V(3.85f,6.54f,8.71f),.73f,.013f);
        var baseWall = new V(-4.09f,1.23f,4.57f);
        Panel(baseWall,X,2.41f,2.59f,0x45465c,true);
        Panel(baseWall-X*1.93f,X,1.19f,2.97f,Metal(),true);
        Switchboard(baseWall+X*.42f+Y*.53f-Z*.12f,X,.48f,.8f);
        Switchboard(baseWall-X*.24f+Y*.49f-Z*.12f,X,.69f,.97f);
        Conduit(new V(-5.38f,2.65f,4.73f),new V(-2.81f,2.65f,4.73f),.068f,Steel);
        Conduit(new V(-4.26f,0,4.49f),new V(-4.26f,3.14f,4.49f),.084f,Ink);
        for (var j = 0; j < 4; j++)
        {
            var a = new V(-3.34f+j*.139f,0,4.23f);
            Conduit(a,a+Y*(2.83f-j*.18f),.045f,Metal());
        }
        var corner = new V(3.54f,3.23f,7.95f);
        Panel(corner,X,1.71f,6.54f,0x423448,true);
        for (var j = 0; j < 4; j++)
        {
            var p = new V(3.49f+j*.18f,0,7.46f);
            Conduit(p,p+Y*(7.5f+j*.49f),j==2 ? .116f : .061f,Metal());
        }
        Conduit(new V(3.48f,0,7.92f),new V(3.48f,6.44f,7.92f),.071f,Ink);
        Switchboard(new V(3.14f,1.86f,7.14f),X,.78f,.82f);
        for (var j = 0; j < 3; j++)
        {
            var a = new V(3.83f-j*.21f,.3f,4.81f);
            Conduit(a,a+Y*4.04f,.079f,Teal);
            Cable(a+Y*3.52f,new V(3.63f,5.42f,7.53f),.87f,.02f);
        }
        Conduit(new V(2.88f,.13f,1),new V(2.88f,.13f,5.23f),.107f,Steel);
        Conduit(new V(-2.5f,.118f,1),new V(-2.5f,.118f,4.13f),.116f,Steel);
        for (var j = 0; j < 3; j++)
        {
            var a = new V(2.61f,.078f,2.14f+j*.16f);
            Cable(a,new V(1.94f,.069f,6.42f+j*.16f),.036f,.022f);
        }
        for (var i = 0; i < 8; i++)
        {
            var side = i%2*2-1;
            var a = new V(side*3.39f,3.08f,8.41f+4.62f*i);
            var outwards = -X*(side*1.06f)-Y*.57f;
            Canvas(a-Z*1.64f,a+Z*1.64f,a+Z*1.64f+outwards,a-Z*1.64f+outwards,
                   .27f,I(2)==0 ? 0x29405f : 0x95302e);
        }
        Finish("Service conduits and awnings");
    }
}

} // namespace AfterRain.Editor
