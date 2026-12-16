using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void UpperArcade()
    {
        var a = new V(4.53f,9.36f,6.47f);
        WaterTank(a-X*.39f,1.03f,2.38f);
        var east = new V(5.8f,11.22f,8.49f);
        Panel(east,X,3.95f,3.68f,0x49537a,true);
        Panel(east+Y*3.76f,X,3.95f,3.76f,Metal(),true);
        Window(east+Y*3.67f-Z*.16f,X,1.64f,1.25f,Amber,2.1f);
        Vent(east+Y*2.04f-Z*.16f,X,.86f);
        Conduit(east-X*1.61f-Y*1.82f-Z*.11f,east-X*1.61f+Y*5.85f-Z*.11f,.104f,Ink);
        Conduit(east+X*1.23f-Y*1.82f-Z*.11f,east+X*1.23f+Y*5.85f-Z*.11f,.143f,Metal());
        Sign(new V(3.26f,11.93f,9.71f),(X-Z*.43f).normalized,"空",1.11f,Cyan);
        Vent(new V(4.08f,10.21f,11.01f),-Z,.84f);
        for (var j = 0; j < 2; j++)
            Beam(new V(3.29f,11.54f+j*.81f,9.94f),new V(4.54f,11.54f+j*.81f,9.94f),.1f,Ink);
        var west = new V(-5.62f,11.06f,8.51f);
        Panel(west,X,3.56f,3.38f,0x68595d,true);
        Window(west-Z*.11f,X,2.17f,1.41f,Amber,3.1f);
        LightAt(west-Z*.94f,Amber,2.45f,4.33f);
        Vent(west+X*1.38f-Y*.76f-Z*.15f,X,.57f);
        Case(west-X*.21f-Y*1.74f-Z*.71f,X,1.19f,1.14f,1,Teal);
        Conduit(west-X*1.46f-Z*.21f-Y*1.76f,west-X*1.46f-Z*.21f+Y*1.62f,.074f,Ink);
        var s = new V(-3.05f,8.71f,10.03f);
        Sign(s,(X+Z*.34f).normalized,"酒",1.02f,Red);
        Beam(s+Z*.16f,s+Z*.16f-X*1.19f,.113f,Ink);
        Canvas(west+X*1.29f+Y*1.14f,west+X*1.29f+Y*1.14f+Z*3.09f,
               west+X*2.91f+Z*3.09f+Y*.42f,west+X*2.91f+Y*.42f,.34f,0x853548);
        var top = new V(-4.15f,9.41f,6);
        for (var j = 0; j < 3; j++)
        {
            var p = top+Y*(j*.19f)-Z*1.76f;
            Conduit(p,p+Z*3.98f,.099f,Metal());
            Tube(p,p-X*2.21f,.094f,Teal);
        }
        Case(top-X*.97f,X,1.1f,.87f,1.62f,Metal());
        Vent(new V(-3.67f,10.48f,12.59f),Z,.76f);
        Sign(new V(-3.21f,10.61f,18.41f),(X+Z*.64f).normalized,"珈琲",.87f,Cyan);
        Finish("Cooling towers");

        for (var i = 0; i < 6; i++)
        {
            var z = 14.61f+i*5.59f;
            var side = i%2*2-1;
            var p = new V(side*4.05f,8.84f+R(.46f,2.98f),z);
            var o = p-X*side*.91f;
            Box(p,.99f,.36f,4.78f,Metal());
            Box(o,.86f,.16f,4.78f,Steel);
            Rail(o-X*side*.34f-Z*2.35f,o-X*side*.34f+Z*2.35f);
            var c = o+Y*2.23f;
            Canvas(c+X*side*.88f-Z*1.34f,c+X*side*.88f+Z*1.34f,
                   c-X*side*.37f+Z*1.34f-Y*.48f,c-X*side*.37f-Z*1.34f-Y*.48f,.24f,i%3==0 ? 0xaf3829 : Teal);
            LightAt(o+Y*1.24f,Amber,2.5f,3.21f);
            Window(p+Y*1.31f-X*side*.37f,-Z*side,1.69f,1.26f,Amber,2.1f);
            for (var j = -1; j <= 1; j += 2)
                Conduit(o+Z*j*1.34f,o+Y*1.79f+Z*j*1.34f,.023f,Steel);
            if (i%2==0)
                Rail(p-X*side*1.27f+Z*2.3f,p-X*side*1.27f+Z*3.38f);
        }
        Finish("Upper walkways");

        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 6; j++)
            {
                var p = new V(-12.77f-i*5.21f,R(10,17),8.51f+j*5.26f);
                RoofBlock(p,4.78f,5,true);
            }
            Finish($"West stacks {i}");
        }
    }
}

} // namespace AfterRain.Editor
