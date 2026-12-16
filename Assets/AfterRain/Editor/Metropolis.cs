using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Terminal()
    {
        // A staggered sequence of lanterns and alleys behind the viaduct.
        for (var i = 0; i < 5; i++)
        {
            var s = i%2*2-1;
            var x = s * R(2.87f,4.26f);
            var p = new V(x,0,47+i*2.12f);
            Box(p+Y*6,3.64f,12,2.53f,Steel,Glass);
            for (var k = 0; k < 4; k++)
            {
                var a = p+Y*(2.82f*k+1.41f)-Z*1.38f;
                Window(a,X,2.56f,1.56f,I(4)==0 ? Blue : Amber,R(2,9));
                Box(a-Y*1.27f,3.66f,.18f,1.3f,Ink);
            }
            Sign(p-X*s*1.79f+Y*R(2,7)-Z*1.8f,X,i%2==0 ? "営業中" : "月光",.62f,i%2==0 ? Pink : Cyan,true,14);
        }
        for (var i = 0; i < 9; i++)
        {
            var a = new V(R(-.86f,.86f),R(.29f,5.96f),51);
            Box(a,R(.05f,.28f),R(.12f,.55f),.14f,I(3)==0 ? Red : Gold,10);
        }
        LightAt(new V(0,1.47f,44),Amber,10,7);
        LightAt(new V(.53f,1.78f,29),Pink,4.2f,5.2f);
        LightAt(new V(-.94f,1.56f,17.1f),Cyan,2.7f,4.84f);
        Finish("Night market");

        // High central towers visible above the arcade.
        for (var i = -3; i <= 3; i++)
        {
            var height = R(32,55);
            var p = new V(i*6.8f-6,0,R(60,80));
            Box(p+Y*(height*.5f),6.78f,height,7.8f,Metal(),Glass);
            for (var j = 0; j < 5; j++)
            {
                var h = R(1,4);
                Box(p+Y*(height+h*.5f),6.4f-j,h,6.4f-j,Metal(),Glass);
                height += h;
                Box(p+Y*height-Z*(3.22f-j*.5f),4.45f-j*.83f,.066f,.07f,i%2==0 ? Cyan : Pink,3.25f);
            }
            Tube(p+Y*height,p+Y*(height+5),.083f,Black);
            Box(p+Y*(height+5),.19f,.3f,.19f,Red,8);
            for (var j = 0; j < 12; j++)
            {
                var a = p+X*R(-3.16f,3.16f)+Y*R(8,height*.81f)-Z*4;
                Box(a,R(.08f,.21f),R(.4f,3.1f),.24f,I(2)==0 ? Gold : Pink,R(1,4));
            }
        }
        Finish("Meridian");
    }
}

} // namespace AfterRain.Editor
