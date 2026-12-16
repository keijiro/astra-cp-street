using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace AfterRain.Editor {

sealed partial class Quarter
{
    void Dish(V p, float radius)
    {
        var axis = new V(-.5f,.66f,-.89f).normalized;
        var u = V.Cross(Y,axis).normalized;
        var v = V.Cross(axis,u);
        var o = p+Y*radius*1.58f;
        var focus = o+axis*radius*1.16f;
        Tube(p,o,.088f,Steel);
        Box(p,.72f,.19f,.52f,Ink);
        Tube(focus,focus+axis*.15f,.093f,Steel);
        V Rim(int i) => o + (u*Cos(PI*i/10)+v*Sin(PI*i/10)+axis*.34f)*radius;
        for (var i = 0; i < 20; i++)
        {
            var a = Rim(i);
            var b = Rim(i+1);
            Quad(o,a,b,o,0x7a7487,Pipe);
            Tube(a,b,.025f,Ink,5);
            if (i%5!=0) continue;
            Tube(a,focus,.018f,Ink,5);
            Tube(a,o,.014f,Ink,5);
        }
    }

    void Grating(V p, float w, float d)
    {
        Face(p,X*w,Z*d,Black);
        for (var j = 0; j <= 12; j++)
            Box(p+Z*d*(j/12f-.5f)+Y*.008f,w,.016f,.014f,Zinc,Pipe);
        for (var j = 0; j <= 36; j++)
            Box(p+X*w*(j/36f-.5f)+Y*.012f,.016f,.021f,d,Ink,Pipe);
        for (var j = -1; j <= 1; j += 2)
        {
            Box(p+Z*j*d*.5f+Y*.018f,w+.082f,.028f,.061f,Steel);
            Box(p+X*j*w*.5f+Y*.018f,.062f,.027f,d,Steel);
        }
    }

    void Details()
    {
        // Lower roof line, cables and shop lights behind the tea terrace.
        var a = new V(28.94f,14.06f,26);
        var b = new V(41.74f,13.83f,29.4f);
        Rail(a,b,.83f);
        Beam(a-Y*.21f,b-Y*.21f,1.27f,Ink,.412f);
        Conduit(a-Y*.41f-Z*.61f,b-Y*.41f-Z*.61f,.073f,Steel);
        Cable(a-Y*.44f,b-Y*.48f,.96f,.026f);
        for (var i = 0; i <= 18; i++)
        {
            var p = V.Lerp(a,b,i/18f);
            Box(p-Y*.2f,.072f,.58f,1.41f,Steel);
            if (i%3==0) Box(p-Z*.74f-Y*.163f,.16f,.09f,.062f,Amber,5);
        }
        for (var j = -1; j <= 1; j += 2)
        {
            var p = new V(35+j*3.57f,12,19.71f);
            Box(p-Y*2.49f,3.24f,8,4.14f,Metal());
            Panel(p-Z*2.09f,X,3.21f,3.08f,Steel,true);
            Window(p-Z*2.21f,X,1.86f,1.19f,Amber,2.47f);
            Conduit(p+X*j*1.39f-Z*2.28f-Y*2.83f,p+X*j*1.39f-Z*2.28f+Y*1.79f,.079f,Steel);
            Rail(p+Y*1.56f-Z*1.87f-X*1.55f,p+Y*1.56f-Z*1.87f+X*1.55f);
            LightAt(p-Z*2.77f,Amber,3.27f,4.83f);
        }
        for (var i = 0; i < 6; i++)
        {
            var p = new V(33.8f+i*.61f,12.19f,22.8f);
            Box(p,.53f,1.02f,.43f,Ink);
            Face(p-Z*.22f,X*.29f,Y*.49f,i%3==0 ? Pink : Amber,.95f);
            Box(p+Y*.63f,.62f,.32f,.83f,Steel);
            Box(p-Y*.92f,.61f,1.04f,.62f,Ink);
            Box(p+Z*.71f-Y*2.88f,.61f,7.38f,1.29f,Metal());
        }
        Dish(new V(38.21f,13.52f,19.11f),.64f);
        var c = new V(31.54f,18.01f,7.88f);
        Cable(c,new V(29.76f,17.46f,17.46f),.91f,.021f);
        Cable(c,new V(29.76f,17.46f,17.46f),1.21f,.031f);
        Cable(new V(38.4f,18.36f,6.9f),new V(44.8f,16.3f,21.3f),1.24f,.034f);
        Pole(new V(44.8f,10,21.3f),6.31f);
        Conduit(new V(38.47f,13.46f,4.43f),new V(38.47f,13.46f,8.6f),.072f,Steel);
        Case(new V(32.82f,13,4.56f),X,.68f,.51f,.58f,Oxide);
        Grating(new V(34.83f,13.014f,5.79f),1.71f,.47f);
        Grating(new V(36.62f,13.014f,5.79f),1.72f,.47f);
        for (var j = -1; j <= 1; j += 2)
        {
            var start = new V(35+j*2.8f,13.17f,8.08f);
            Case(start,X,.54f,.5f,.54f,Metal());
            Cable(start+Y*.14f,start-X*j*1.69f+Y*.79f,.44f,.019f);
        }
        Finish("Tea district • wires");

        // Yard furniture and extra silhouettes at the arcade.
        Dish(new V(-5.74f,12.69f,10.24f),.83f);
        Conduit(new V(3.69f,9.44f,5.93f),new V(3.69f,11.92f,5.93f),.094f,Oxide);
        for (var j = -1; j <= 1; j += 2)
        {
            var p = new V(-5.03f+j*.12f,12.64f,12.04f);
            Conduit(p,p+Z*3.25f,.076f,Steel);
            Cable(p+Z*3.26f,new V(4.29f,12.91f,18.71f),1.17f+j*.14f,.015f);
        }
        Case(new V(2.81f,.01f,4.28f),X,.72f,.69f,.65f,Steel);
        Plant(new V(2.44f,.03f,4.87f),.49f);
        Plant(new V(-1.94f,.01f,4.52f),.43f);
        for (var i = 0; i < 4; i++)
        {
            var q = new V(-2.71f,.01f,6.51f+i*.093f);
            Cable(q,new V(-2.89f,2.26f,8.6f+i*.08f),.41f,.016f);
        }
        var top = new V(-3.92f,5.89f,7.54f);
        Cable(top,top-X*1.8f,.52f,.019f);
        Cable(top,top-X*1.76f,.44f,.016f);
        for (var j = 0; j < 2; j++)
        {
            var p = new V(3.21f,2.69f,7.16f)+Y*j*.21f;
            Conduit(p,p+X*1.77f,.079f,Ink);
        }
        Grating(new V(1.88f,.014f,4.03f),.44f,.68f);
        Finish("Arcade • rooftop equipment");
    }
}

} // namespace AfterRain.Editor
