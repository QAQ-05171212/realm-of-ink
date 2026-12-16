using UnityEngine;
using static UnityEngine.Mathf;
using static RealmOfInk.Geometry.HallGeometry.Finish;

namespace RealmOfInk.Geometry
{
    internal sealed partial class HallGeometry
    {
        // z is the front of the surrounding masonry. Glazing sits behind the reveal.
        private void Window(float x,float y,float z,float w,float h,bool arch)
        {
            float top=y+h/2, r=w/2;
            Box(Shadow,x,y,z-.012f,w+.08f,h+.06f,.025f);
            Box(Glass,x,y,z-.025f,w,h,.018f);
            foreach (int s in new[]{-1,1})
            {
                Box(Wood,x+s*r,y,z-.067f,.038f,h+.04f,.062f,.004f);
                Box(Brick,x+s*(r+.06f),y,z-.095f,.075f,h+.02f,.11f);
            }
            for (int i=-1;i<=1;i++) Box(Slate,x+i*w/4,y,z-.049f,.014f,h,.027f);
            for (int i=-2;i<=2;i++) Box(Slate,x,y+i*h/4,z-.05f,w,.017f,.03f);
            Box(Stone,x,y-h/2-.04f,z-.145f,w+.21f,.074f,.16f,.012f);
            if (!arch)
            {
                Box(Clay,x,top+.053f,z-.084f,w+.19f,.082f,.094f,.007f);
                for (int i=-5;i<=5;i++) Box(Brick,x+i*w/10,top+.053f,z-.09f,.037f,.08f,.02f);
                return;
            }
            Arch(Glass,x,top,z-.024f,0,r,16);
            Arch(Wood,x,top,z-.065f,r-.018f,r+.021f,16);
            Arch(Clay,x,top,z-.092f,r+.021f,r+.099f,18);
            for(int i=-1;i<=1;i++)
                Box(Slate,x,top,z-.053f,.016f,r*1.92f,.021f,0,i*PI/4);
        }

        private void Tower(int side)
        {
            float x=side*2.28f;
            Box(Stone,x,.32f,7.06f,1.83f,.64f,3.04f,.019f);
            Box(Cream,x,.63f,7.015f,1.86f,.12f,3.12f,.015f);
            // Set the glazing plane back and build the reveals out to the facade.
            Box(Brick,x,2.735f,7.23f,1.72f,4.11f,2.795f);
            foreach (int edge in new[]{-1,1})
                Box(Brick,x+edge*.575f,2.735f,7.145f,.57f,4.11f,.09f);
            foreach (var band in new[]{(.68f,.916f),(1.948f,2.458f),(2.979f,3.56f),(4.08f,4.79f)})
                Box(Brick,x,(band.Item1+band.Item2)/2,7.145f,.58f,band.Item2-band.Item1,.09f);
            Extrude(Brick,7.145f,2.88f,new[]{new Vector2(x-.86f,4.79f),
                new Vector2(x,5.33f),new Vector2(x+.86f,4.79f)});
            Window(x,.295f,7.05f,.41f,.44f,false);
            Window(x,1.31f,7.229f,.47f,.74f,true);
            Window(x,2.72f,7.229f,.47f,.51f,false);
            Window(x,3.82f,7.229f,.47f,.51f,false);
            foreach(float y in new[]{2.14f,3.28f,4.88f})
            {
                Box(Clay,x,y,7.06f,.53f,.19f,.1f);
                Extrude(Cream,7.012f,.06f,new[]{new Vector2(x-.21f,y),new Vector2(x,y+.134f),
                    new Vector2(x+.21f,y),new Vector2(x,y-.134f)});
            }
            Arch(Clay,x,4.22f,7.049f,.337f,.42f,22);
            Arch(Cream,x,4.393f,7.04f,0,.129f,20,true);
            Arch(Clay,x,4.393f,7.03f,.129f,.205f,24,true);
            foreach(int s in new[]{-1,1})
            {
                float strip=x+s*.648f;
                Box(Brick,strip,2.69f,7.075f,.324f,4.02f,.09f);
                foreach(var band in new[]{(.84f,1.52f),(1.64f,3.34f),(3.46f,4.13f),(4.27f,4.47f)})
                {
                    float mid=(band.Item1+band.Item2)/2, h=band.Item2-band.Item1;
                    Box(Glaze,strip,mid,7.054f,.157f,h,.034f);
                    Box(Clay,strip,band.Item1-.024f,7.036f,.245f,.045f,.05f);
                }
                foreach(float y in new[]{4.21f,4.55f})
                    Box(Stone,strip,y,7.015f,.466f,.071f,.085f,.006f);
                float angle=-s*.557f;
                Box(Stone,x+s*.316f,4.76f,7.023f,.766f,.086f,.13f,.009f,angle);
                Box(Cream,x+s*.545f,5.005f,6.79f,1.315f,.094f,3.53f,0,angle);
                Box(Tile,x+s*.545f,5.077f,6.76f,1.331f,.071f,3.59f,0,angle);
                Box(Slate,x+s*.545f,5.037f,6.727f,1.35f,.127f,.075f,.01f,angle);
                for (int j=0;j<32;j++)
                {
                    float z=6.816f+j*.111f;
                    Roll(new Vector3(x+s*1.114f,4.768f,z),new Vector3(x,5.46f,z),Vector3.forward,.038f);
                }
                for(int j=0;j<5;j++)
                    Box(Cream,x+s*.886f,4.705f,6.91f+j*.717f,.114f,.225f,.086f,.008f,angle);
            }
            Box(Glaze,x,5.49f,6.729f,.114f,.122f,3.65f,.011f);
            Box(Tile,x,5.578f,6.74f,.064f,.085f,.076f,.01f);
            // Rotate a pair of window bays onto the exposed lateral wall.
            int first=points.Count;
            foreach(float offset in new[]{-.63f,.63f})
            {
                Window(offset,2.96f,0,.48f,.74f,true);
                Window(offset,4.08f,0,.48f,.49f,false);
            }
            var rotation=Quaternion.Euler(0,-90*side,0);
            for(int i=first;i<points.Count;i++)
                points[i]=new Vector3(x+.86f*side,0,8.57f)+rotation*points[i];
            for(int i=0;i<19;i++)
                Box(Tile,x,5.556f,6.76f+i*.184f,.075f,.037f,.146f,.005f);
            // Narrow lateral wing and basement.
            float wing=3.82f*side;
            Box(Stone,wing,.31f,7.98f,1.45f,.62f,2.16f);
            Box(Brick,wing,1.47f,8.085f,1.44f,1.74f,2.01f);
            Window(wing,1.33f,8.085f,.49f,.85f,true);
            Box(Cream,wing,2.355f,7.933f,1.53f,.091f,2.27f,.01f);
            Box(Tile,wing,2.448f,7.91f,1.55f,.11f,2.3f);
            for(int i=0;i<15;i++)
                Roll(new Vector3(wing-.703f+i*.1f,2.5f,7.89f),new Vector3(wing-.703f+i*.1f,2.5f,10.2f),Vector3.right,.034f);
        }

        private void Model()
        {
            Tower(-1);
            Tower(1);
            Box(Stone,0,.32f,7.34f,3.13f,.64f,2.79f);
            Box(Brick,0,2.1f,8.21f,3.22f,2.92f,1.88f);
            Box(Shadow,0,2.916f,8.16f,3.12f,1.265f,.08f);
            Box(Clay,0,2.247f,8.094f,3.2f,.087f,.13f);
            Box(Cream,0,.64f,7.28f,3.16f,.063f,1.01f,.009f);
            Window(0,2.78f,8.158f,.445f,.72f,true);
            Box(Wood,0,1.16f,8.095f,.72f,1.023f,.14f,.012f);
            Arch(Stone,0,1.676f,8.1f,0,.366f,22);
            Arch(Clay,0,1.676f,8.048f,.366f,.455f,24);
            Arch(Glaze,0,1.854f,8.04f,0,.118f,18,true);
            Arch(Cream,0,1.854f,8.011f,.09f,.116f,18,true);
            Box(Cream,0,1.662f,7.99f,.908f,.067f,.2f,.008f);
            for (int i=0;i<8;i++)
            {
                float h=(i+1)*.084f;
                Box(Stone,0,h/2,6.23f+i*.139f,1.35f,h,.14f,.005f);
                Box(Cream,0,h-.013f,6.212f+i*.139f,1.359f,.026f,.145f,.004f);
            }
            foreach(int s in new[]{-1,1})
            {
                Window(s*1.087f,2.78f,8.158f,.46f,.705f,true);
                Window(s*1.083f,1.17f,8.21f,.412f,.89f,false);
                Box(Stone,s*1.083f,1.93f,8.128f,.348f,.45f,.091f,.012f);
                Box(Slate,s*.354f,1.17f,8.012f,.054f,1.02f,.132f,.006f);
                Box(Glass,s*.174f,1.426f,8.074f,.24f,.321f,.035f);
                for(int k=0;k<4;k++) Box(Slate,s*(.058f+k*.076f),1.147f,8.045f,.02f,.91f,.045f);
                Box(Brass,s*.047f,1.161f,8.008f,.018f,.139f,.048f,.004f);
                Box(Glaze,s*1.094f,.801f,7.452f,.649f,.231f,.077f);
                Box(Stone,s*1.094f,.944f,7.415f,.68f,.058f,.157f,.009f);
                for(int k=0;k<3;k++) Box(Clay,s*(.801f+k*.287f),.811f,7.412f,.046f,.23f,.115f);
                float rail=s*.791f;
                Box(Stone,rail,.215f,6.195f,.228f,.43f,1.22f,.014f);
                // Sloping stone cheek and coping along both sides of the stairs.
                foreach (float lip in new[]{0f,.057f})
                {
                    var m=lip==0?Stone:Cream;
                    float w=lip==0?.108f:.126f;
                    Vector3 a=new(rail-w,.48f+lip,6.22f), b=new(rail-w,1.029f+lip,7.415f);
                    var across=Vector3.right*(2*w);
                    var down=Vector3.down*(lip==0?.65f:.059f);
                    Face(m,a,b,b+across,a+across);
                    Face(m,a+down,b+down,b,a);
                    Face(m,a+across,b+across,b+across+down,a+across+down);
                    Face(m,a,a+across,a+across+down,a+down);
                }
                Box(Stone,rail,.263f,6.111f,.296f,.526f,.287f,.023f);
                Box(Cream,rail,.53f,6.089f,.325f,.077f,.328f,.013f);
                foreach(float offset in new[]{.642f,1.553f})
                {
                    float x=s*offset;
                    Box(Brick,x,2.036f,7.324f,.268f,2.776f,.383f,.012f);
                    Box(Glaze,x,2.059f,7.303f,.079f,2.17f,.038f);
                    Box(Stone,x,.791f,7.262f,.344f,.296f,.493f,.015f);
                    for(int j=0;j<4;j++)
                        Box(Cream,x,3.259f+j*.067f,7.26f-j*.025f,.31f+.035f*j*j,.074f,.512f+.041f*j,.011f);
                }
            }
            Box(Cream,0,3.535f,7.138f,3.35f,.103f,.818f,.012f);
            Box(Glaze,0,3.627f,7.115f,3.41f,.094f,.89f);
            for(int side=-1;side<=1;side+=2)
            {
                float edge=8.83f+side*1.79f;
                var a=new Vector3(-1.68f,3.69f,edge);
                var b=new Vector3(-1.68f,4.657f,8.83f);
                var span=Vector3.right*3.36f;
                if(side<0) Face(Tile,a,b,b+span,a+span);
                else Face(Tile,a+span,b+span,b,a);
                for(int i=0;i<34;i++)
                {
                    var offset=Vector3.right*(.03f+i*.1f);
                    Roll(a+offset,b+offset,Vector3.right,.034f);
                    if (side<0) Arch(Glaze,a.x+offset.x,3.684f,edge-.027f,0,.036f,10,true);
                }
            }
            Box(Glaze,0,4.699f,8.759f,3.394f,.119f,.142f,.012f);
        }
    }
}
