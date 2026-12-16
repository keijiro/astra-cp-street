using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Landing()
    {
        Deck(1,10.7f,9,17,8,"Rain • station");
        Box(new V(17,4.2f,5.5f),9.88f,9,9.95f,Ink);
        var west = new V(13.47f,9,8.04f);
        Box(west-X*1.77f+Y*2.11f,3.47f,14.61f,11.4f,Ink);
        for (var j = 0; j < 3; j++)
        {
            for (var k = 0; k < 3; k++)
            {
                var p = west+Z*(k-1)*3.78f+Y*(1.54f+3.1f*j);
                Panel(p,Z,3.76f,3.08f,Metal(),true);
                if (k != 1 || j != 0)
                    Window(p+X*.12f,Z,2.34f,1.44f,Amber,I(2)==0 ? 0 : 3.7f);
                else Switchboard(p+X*.13f,Z,.54f,.83f);
                Conduit(p-Z*1.75f-Y*1.55f+X*.21f,p-Z*1.75f+Y*1.55f+X*.21f,.087f,Metal());
                Conduit(p-Z*1.88f+Y*1.42f+X*.17f,p+Z*1.88f+Y*1.42f+X*.17f,.057f,Metal());
                if (k==1 && j>0) Vent(p+X*.26f+Z*1.02f,Z,.89f);
            }
            Box(west+X*.71f+Y*(3.1f*j),1.44f,.186f,11.39f,Steel);
        }
        var baseStep = new V(17.34f,9,7.57f);
        var top = new V(14.86f,12.1f,10.17f);
        Stairs(baseStep,(top-baseStep)/15,15,1.72f);
        Box(top+Z*1.71f-X*.42f-Y*.114f,2.1f,.19f,1.72f,Metal());
        Box(top+new V(-.46f,-.112f,.48f),new V(1.31f,0,1.25f),Y*.175f,new V(-.94f,0,1),Steel);
        Rail(top+X*1.37f+Z*.82f,top+X*1.37f+Z*2.48f);
        Store(top+Z*2.31f+X*.19f,X,true);
        Box(top+Z*2.83f+X*.19f+Y*1.73f,4.04f,3.63f,.94f,Metal());
        Panel(top+Z*2.27f+X*1.96f+Y*1.59f,X,.54f,3.16f,Steel,true);
        Box(top+Z*2.81f+X*.19f+Y*4.93f,4.04f,2.85f,2.27f,Metal());
        Window(top+Z*1.66f+Y*5.17f,X,1.92f,1.16f,Gold,1.42f);
        Rail(top+Z*1.36f-X*1.82f+Y*3.61f,top+Z*1.36f+X*2.2f+Y*3.61f);
        Conduit(top+X*1.96f+Z*2-Y*3.1f,top+X*1.96f+Z*2+Y*6.41f,.092f,Ink);
        var sign = west+Y*3.19f+X*1.74f+Z*.07f;
        Sign(sign,(X+Z*.38f).normalized,"夜の果てで",.51f,Red);
        for (var j = -1; j <= 1; j += 2)
            Beam(sign+Y*j*1.21f+Z*.16f,sign+Y*j*1.21f+Z*.16f-X*2,.087f,Steel);
        Vent(west+X*.33f+Y*3.93f-Z*.84f,Z,.83f);
        Conduit(west+X*1.24f-Z*1.44f,west+X*1.24f-Z*1.44f+Y*7.19f,.083f,Ink);
        Rail(new V(17.08f,9,10.71f),new V(21.89f,9,10.71f));
        Rail(new V(21.89f,9,10.71f),new V(21.89f,9,3.3f));
        Case(west+X*1.39f-Z*1.67f,X,1.49f,1.45f,1.92f,Steel);
        Case(west+X*1.83f-Z*.18f,X,1.11f,.93f,1.14f,Teal);
        Plant(west+X*2.54f-Z*1.03f,.84f);
        Plant(west+X*2.34f-Z*1.63f,.41f);
        Plant(new V(20.93f,9,9.11f),1.07f);
        Case(new V(21.56f,9,6.69f),X,1.17f,1.25f,1.4f,Ink);
        Pole(new V(21.79f,9,6.22f),5.15f);
        Cable(west+Y*6.5f,new V(21.79f,14.15f,6.22f),1.06f,.022f);
        LightAt(new V(16.74f,11.49f,9.13f),Amber,1.8f,4);
        LightAt(new V(18.97f,9.91f,11.21f),Pink,2.71f,4);
        Finish("Night station");

        var p0 = new V(17.37f,12.09f,13.06f);
        var p1 = new V(27.7f,13.41f,17.21f);
        var u = (p1-p0).normalized;
        var n = V.Cross(Y,u).normalized;
        for (var j = -1; j <= 1; j += 2)
        {
            var offset = n*j*1.02f;
            Rail(p0+offset,p1+offset);
            Beam(p0+offset-Y*.44f,p1+offset-Y*.44f,.19f,Steel,.18f);
            Conduit(p0+offset-Y*.66f,p1+offset-Y*.66f,.09f,Oxide);
        }
        for (var i = 0; i < 13; i++)
        {
            var a = V.Lerp(p0,p1,(i+.5f)/13);
            Box(a-Y*.25f,u*.848f,Y*.48f,n*2.08f,Metal());
            Beam(a-n*1.16f-Y*.56f,a+n*1.16f-Y*.56f,.097f,Ink);
        }
        Cable(p0-Y*.36f,p1-Y*.52f,1.43f,.022f);
        RoofBlock(new V(28.87f,13.47f,18.2f),4.12f,5,true);
        Sign(new V(26.86f,11.75f,15.45f),X,"またどこかで",.59f,Cyan);
        Sign(new V(28.83f,15.14f,15.98f),X,"KAZE",.68f,Pink,false);
        Cat(new V(17.66f,15.12f,14.04f),1.47f,Pink);
        for (var j = -1; j <= 1; j += 2)
        {
            Beam(new V(28.83f+j*.92f,13.41f,16.25f),new V(28.83f+j*.92f,15.48f,16.25f),.097f,Ink);
            Beam(new V(17.27f,14.77f+j*.45f,14.25f),new V(16.4f,14.77f+j*.45f,13.4f),.097f,Ink);
        }
        Vent(new V(15.99f,14.62f,11.31f),X,.76f);
        Canvas(new V(16.88f,11.14f,11.8f),new V(18.86f,11.14f,11.8f),
               new V(18.86f,10.86f,10.94f),new V(16.88f,10.86f,10.94f),.19f,0xba2e26);
        Box(new V(17.87f,9.87f,11.91f),2.07f,2.44f,1.29f,Metal());
        Window(new V(17.87f,10.02f,11.23f),X,1.34f,1.18f,Amber,2.56f);
        Case(new V(18.68f,9,10.1f),X,.94f,.77f,.78f,Teal);
        Plant(new V(18.04f,9,9.94f),.79f);
        Cable(new V(16.61f,17.74f,12.63f),new V(29.76f,17.46f,17.46f),1.46f,.027f);
        Cable(new V(16.61f,17.74f,12.63f),new V(29.76f,17.46f,17.46f),1.36f,.016f);
        Pole(new V(29.76f,13.46f,17.46f),4.13f);
        Conduit(new V(16.61f,12.18f,12.63f),new V(16.61f,17.94f,12.63f),.094f,Steel);
        Beam(new V(26.9f,10.4f,15.83f),new V(28.72f,10.4f,16.45f),.088f,Steel);
        var arch = new V(22.88f,10.31f,18.5f);
        Box(arch-Y*2.3f,3.35f,7.64f,3.36f,Metal());
        Panel(arch-Z*1.71f,X,3.35f,3.28f,Metal(),true);
        Window(arch-Z*1.81f,X,1.74f,1.53f,Amber,3.11f);
        LightAt(arch-Z*2.51f,Amber,3.14f,4.21f);
        Vent(arch-Z*1.83f+X*1.07f+Y*1.11f,X,.56f);
        Conduit(arch-Z*1.9f-X*1.33f-Y*3.6f,arch-Z*1.9f-X*1.33f+Y*1.61f,.067f,Steel);
        Finish("Market crossing");
    }
}

} // namespace AfterRain.Editor
