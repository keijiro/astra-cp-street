using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    public void Build()
    {
        Deck(-3,51,0,0,7,"Rain • arcade");
        for (var i = 0; i < 11; i++)
        {
            Building(-1,i);
            Building(1,i);
        }
        Stairs(new V(-1.23f,0,5.94f),new V(-.22f,3.1f/15,.094f),15,1.88f);
        Box(new V(-5.35f,2.98f,6.1f),2.13f,.24f,4.76f,Metal());
        Box(new V(-5.39f,1.45f,6.1f),2.11f,2.91f,4.75f,Metal());
        Rail(new V(-4.45f,3.1f,3.81f),new V(-4.45f,3.1f,6.46f));
        LightAt(new V(-3.74f,4.53f,6.34f),0xff822f,6.6f,4.2f);
        LightAt(new V(-1.09f,1.54f,5.02f),0xff9645,1.57f,3.3f);
        Finish("West stair");
        Bridge(11.16f,5.77f,-.29f,9.22f,1.69f);
        Bridge(24.9f,7.45f,.36f,9.51f,1.87f);
        Bridge(36.4f,5.4f,-.22f,8.9f,1.59f);
        Signs();
        for (var i = 0; i < 14; i++)
        {
            var z = R(5,36);
            var y = R(7.7f,15.7f);
            var a = new V(-6.35f, Min(y,9.17f), z);
            var b = new V(5.47f,Min(9.1f,y+R(-2,1.7f)),z+R(-3,4));
            var sag = R(.57f,1.42f);
            for (var k = 0; k < 3; k++)
                Cable(a+Y*.11f*k,b+Z*.14f*k,sag+R(-.24f,.24f),R(.013f,.04f));
        }
        Finish("Power network");
        Skyline();
        Props();
        Terminal();
        DetailStreet();
        Heights();
        Rooftop();
        Landing();
        UpperArcade();
        Details();
        Scatter();
    }

    void Skyline()
    {
        for (var layer = 0; layer < 6; layer++)
        {
            var width = 4 + layer*1.55f;
            for (var j = -23; j <= 23; j++)
            {
                var z = 58 + layer*24 + R(0,16);
                var x = (j+R(-.5f,.5f))*width;
                var p = new V(x,-14,z);
                var height = 15+R(3,12+layer*16);
                var w = R(.61f,1.21f)*width;
                var color = Metal();
                Box(p+Y*height*.5f,w,height,w,color,Glass);
                var top = p+Y*height;
                for (var k = 0; k < 3; k++)
                {
                    var h = R(.34f,1)*width*.38f;
                    w *= R(.51f,.91f);
                    Box(top+Y*h*.5f,w,h,w,color,Glass);
                    top += Y*h;
                }
                Tube(top,top+Y*3,.098f,Steel);
                Box(top+Y*3,.16f,.22f,.16f,Red,5);
            }
            Finish($"Skyline {layer}");
        }
        Box(new V(0,0,40),660,510,620,Black,Sky);
        Finish("Sky");
    }
}

} // namespace AfterRain.Editor
