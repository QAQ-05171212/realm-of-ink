using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RealmOfInk.Geometry
{
    // All coordinates are local to the courtyard. No decorative colliders.
    public sealed class CampusLandscape : MonoBehaviour
    {
        private enum Tone { Bark, Pine, Leaf, Lime, Grass, Plum, Petal, Gold, Stone, Sand, Slate, Jade, Brick, Light }
        private static readonly string[] Palette = {
            "664839","244E40","497E44","8EAD50","69924F","803C53","DB5042","E4AC4F",
            "A59F8E","CEC5AE","475553","346D62","A9664A","FFE4A1"
        };
        private Mesh mesh, doorMesh;
        private GameObject door;
        private Material[] materials;
        private Texture2D lawn;
        private Renderer oldCrown;
        private bool wasVisible;
        private GameObject garden;

        private void Awake()
        {
            bool main = gameObject.scene.path == "Assets/RealmOfInk/Scenes/MainGame.unity";
            garden = new GameObject(main ? "南庭花木" : "岭南庭院",typeof(MeshFilter),typeof(MeshRenderer));
            garden.transform.SetParent(transform,false);
            var builder = new Builder();
            mesh = builder.Build(transform,main);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            materials = new Material[builder.Used.Count];
            for (int i=0;i<materials.Length;i++)
            {
                var tone = builder.Used[i];
                ColorUtility.TryParseHtmlString("#"+Palette[(int)tone], out var color);
                var mat = new Material(shader) { name="Garden "+tone, color=color };
                mat.SetFloat("_Smoothness",.16f);
                if (tone==Tone.Light)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",color*.65f);
                }
                materials[i]=mat;
            }
            garden.GetComponent<MeshFilter>().sharedMesh=mesh;
            garden.GetComponent<MeshRenderer>().sharedMaterials=materials;
            if (main)
            {
                // Replace the primitive trees only in the gameplay instance.
                foreach (Transform child in transform)
                    if (child.name == "BanyanCanopy" || child.name.StartsWith("Tree_"))
                        child.gameObject.SetActive(false);

                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    if (root.name != "GateStub") continue;
                    var panels = new Builder();
                    panels.Door();
                    doorMesh = panels.Finish();
                    door = new GameObject("朱门铜环", typeof(MeshFilter), typeof(MeshRenderer));
                    // Author in courtyard units before the optional preview scales both roots.
                    door.transform.SetParent(transform, false);
                    door.transform.SetParent(root.transform, true);
                    door.layer = root.layer;
                    door.GetComponent<MeshFilter>().sharedMesh = doorMesh;
                    door.GetComponent<MeshRenderer>().sharedMaterials =
                        panels.Used.ConvertAll(t => materials[builder.Used.IndexOf(t)]).ToArray();
                    break;
                }
                return;
            }

            lawn=new Texture2D(128,128,TextureFormat.RGBA32,true) { name="Lawn · 5502" };
            var pixels=new Color32[128*128];
            var noise=new System.Random(5502);
            for(int y=0;y<128;y++)
            for(int x=0;x<128;x++)
            {
                float shade=.74f+.16f*(float)noise.NextDouble()+.08f*(PerlinNoise(x*.078f,y*.078f)-.5f);
                pixels[y*128+x]=new Color(shade,shade,shade);
            }
            lawn.SetPixels32(pixels);
            lawn.Apply(true,true);
            materials[builder.Used.IndexOf(Tone.Grass)].mainTexture=lawn;
            oldCrown=transform.Find("BanyanCanopy")?.GetComponent<Renderer>();
            if (oldCrown)
            {
                wasVisible=oldCrown.enabled;
                oldCrown.enabled=false;
            }
        }

        private void OnDestroy()
        {
            if (oldCrown) oldCrown.enabled=wasVisible;
            if (garden) Destroy(garden);
            if (door) Destroy(door);
            if (doorMesh) Destroy(doorMesh);
            if (mesh) Destroy(mesh);
            if (lawn) Destroy(lawn);
            if (materials!=null) foreach (var mat in materials) if (mat) Destroy(mat);
        }

        private sealed class Builder
        {
            private readonly System.Random rng=new(5502);
            private readonly List<Vector3> vertices=new();
            private readonly List<int>[] triangles=new List<int>[Palette.Length];
            private float Rand(float min,float max) => Lerp(min,max,(float)rng.NextDouble());
            private static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));

            // Flat faces keep the foliage facets readable from the overview camera.
            private void Face(Tone tone,Vector3 a,Vector3 b,Vector3 c,Vector3? d=null)
            {
                int i=vertices.Count;
                var t=triangles[(int)tone] ??= new List<int>();
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                t.Add(i); t.Add(i+1); t.Add(i+2);
                if (!d.HasValue) return;
                vertices.Add(d.Value);
                t.Add(i); t.Add(i+2); t.Add(i+3);
            }

            private void Block(Tone tone,float x,float y,float z,float w,float h,float length)
            {
                var p=new Vector3(x-w/2,y-h/2,z-length/2);
                var a=right*w; var b=up*h; var c=forward*length;
                Face(tone,p,p+b,p+b+a,p+a);
                Face(tone,p+c,p+c+a,p+c+a+b,p+c+b);
                Face(tone,p,p+c,p+c+b,p+b);
                Face(tone,p+a,p+a+b,p+a+b+c,p+a+c);
                Face(tone,p+b,p+b+c,p+b+c+a,p+b+a);
                Face(tone,p,p+a,p+a+c,p+c);
            }

            private void Branch(Vector3 a,Vector3 b,float r,float tip)
            {
                var axis=(b-a).normalized;
                var u=Cross(axis,Abs(axis.y)>.94f?right:up).normalized;
                var v=Cross(axis,u);
                Vector3 Ring(int i) => u*Cos(i*PI/3)+v*Sin(i*PI/3);
                for(int j=0;j<6;j++)
                {
                    var p=Ring(j); var q=Ring(j+1);
                    Face(Tone.Bark,a+r*p,a+r*q,b+tip*q,b+tip*p);
                }
            }

            private void Bush(Vector3 p,float r,float h,Tone shade,Tone sun,int sides=7)
            {
                var ring=new Vector3[sides];
                var upper=new Vector3[sides];
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*PI/sides;
                    ring[i]=p+Radial(a)*r*Rand(.85f,1.11f)+up*h*Rand(-.28f,.04f);
                    upper[i]=p+Radial(a+.14f)*r*Rand(.58f,.87f)+up*h*Rand(.43f,.83f);
                }
                for(int i=0;i<sides;i++)
                {
                    int j=(i+1)%sides;
                    Face(shade,p-up*h,ring[i],ring[j]);
                    Face(shade,ring[i],upper[i],ring[j]);
                    Face(Rand(0,1)<.28f?sun:shade,ring[j],upper[i],upper[j]);
                    Face(sun,p+up*h,upper[j],upper[i]);
                }
            }

            private void Banyan(Vector3 root,float scale)
            {
                var fork=root+up*1.25f*scale;
                Branch(root,fork,.18f*scale,.114f*scale);
                for(int j=0;j<8;j++)
                {
                    var dir=Radial(j*2.4f);
                    Branch(root+dir*.39f*scale,root+up*.53f*scale,.045f*scale,.088f*scale);
                    var elbow=fork+(dir*.54f+up*Rand(.32f,.7f))*scale;
                    var end=elbow+(dir*Rand(.2f,.62f)+up*Rand(.48f,1.27f))*scale;
                    Branch(fork,elbow,.092f*scale,.066f*scale);
                    Branch(elbow,end,.067f*scale,.026f*scale);
                    if (j%2==0)
                        Branch(elbow,elbow+down*Rand(.55f,1.12f)*scale,.013f,.006f);
                    for(int i=0;i<4;i++)
                    {
                        var p=end+Radial(i*1.57f)*.34f*scale+up*Rand(-.14f,.19f)*scale;
                        Bush(p,Rand(.43f,.68f)*scale,Rand(.31f,.6f)*scale,
                            i==0?Tone.Leaf:Tone.Pine,i==0?Tone.Lime:Tone.Leaf);
                    }
                }
                Bush(fork+up*1.85f*scale,1.04f*scale,.68f*scale,Tone.Pine,Tone.Leaf,10);
            }

            private void Palm(Vector3 root,float height)
            {
                var top=root+up*height+right*.14f;
                Branch(root,top,.131f,.074f);
                for(int j=0;j<14;j++)
                {
                    var dir=Radial(j*2.4f);
                    var across=Cross(up,dir);
                    float rise=Rand(.6f,1.9f);
                    Vector3 At(float t) => top+dir*(1.52f*t)+up*(rise*t-1.57f*t*t);
                    for(int k=0;k<10;k++)
                    {
                        float t=k*.1f;
                        var a=At(t); var b=At(t+.1f);
                        float width=.048f+.185f*Sin(PI*t);
                        foreach(int sign in new[]{-1,1})
                        {
                            var tip=b+sign*across*width+dir*.13f+down*.13f;
                            var tone=j%3==0?Tone.Leaf:Tone.Pine;
                            Face(tone,a,b,tip);
                            Face(tone,a,tip,b);
                        }
                    }
                }
            }

            private void Border(int side,float z)
            {
                float x=side*2.05f;
                Block(Tone.Stone,x,.074f,z,.89f,.146f,1.92f);
                Block(Tone.Pine,x,.153f,z,.79f,.025f,1.82f);
                for(int j=0;j<6;j++)
                {
                    float dz=z-.76f+j*.3f;
                    Bush(new Vector3(x+.16f*side,.325f,dz),.249f,Rand(.18f,.31f),Tone.Pine,Tone.Leaf);
                    Bush(new Vector3(x-.18f*side,.226f,dz),.154f,.117f,Tone.Plum,Tone.Plum,5);
                    for(int k=0;k<3;k++)
                        Bush(new Vector3(x-side*Rand(.095f,.29f),Rand(.32f,.406f),dz+Rand(-.11f,.11f)),
                            .046f,.035f,k==0?Tone.Gold:Tone.Petal,Tone.Petal,4);
                }
            }

            // The front wall has a raised circular lattice; the gate opening stays clear.
            private void Gate(int side)
            {
                float x=side*2.94f;
                Block(Tone.Brick,x,.18f,2.544f,2.87f,.36f,.078f);
                Block(Tone.Stone,x,.393f,2.524f,2.89f,.068f,.115f);
                Block(Tone.Sand,x,1.749f,2.514f,2.89f,.089f,.135f);
                var center=new Vector3(x,1.071f,2.505f);
                Vector3 Arc(int i) => new Vector3(Cos(i*PI/16),Sin(i*PI/16),0);
                for(int i=0;i<32;i++)
                {
                    var a=Arc(i); var b=Arc(i+1);
                    Face(Tone.Slate,center,center+b*.415f,center+a*.415f);
                    Face(Tone.Brick,center+a*.419f,center+b*.419f,center+b*.493f,center+a*.493f);
                    Face(Tone.Jade,center+a*.398f,center+b*.398f,center+b*.419f,center+a*.419f);
                }
                for(int i=-3;i<=3;i++)
                {
                    float offset=i*.101f, chord=2*Sqrt(.16f-offset*offset);
                    Block(Tone.Sand,x+offset,center.y,2.486f,.02f,chord,.025f);
                    Block(Tone.Sand,x,center.y+offset,2.481f,chord,.02f,.025f);
                }
                for(int j=0;j<19;j++)
                    Block(Tone.Jade,x-1.38f+j*.153f,1.966f,2.8f,.057f,.067f,.739f);
                foreach(float sign in new[]{-1,1})
                    Block(Tone.Brick,x+sign*1.225f,1.06f,2.513f,.083f,1.29f,.139f);
            }

            private void Wall(int side)
            {
                float x=side*4.246f;
                for(int i=0;i<10;i++)
                {
                    float z=-6.83f+i*1.56f;
                    Block(Tone.Sand,x,.784f,z,.055f,1.38f,1.54f);
                    Block(Tone.Brick,x,.231f,z,.083f,.421f,1.55f);
                    Block(Tone.Stone,x,.452f,z,.103f,.065f,1.55f);
                    Block(Tone.Brick,x,.79f,z-.77f,.165f,1.52f,.135f);
                    Block(Tone.Jade,x,1.574f,z-.77f,.298f,.122f,.218f);
                    for(int k=0;k<5;k++)
                        Block(Tone.Jade,x-side*.048f,.941f,z+(k-2)*.106f,.05f,.434f,.028f);
                    foreach(float y in new[]{.715f,.94f,1.165f})
                        Block(Tone.Jade,x-side*.052f,y,z,.052f,.028f,.47f);
                }
                for(int j=0;j<4;j++)
                {
                    float z=-6+j*3.6f;
                    float lamp=side*3.96f;
                    Block(Tone.Light,lamp,.73f,z,.259f,.337f,.259f);
                    foreach(int a in new[]{-1,1})
                    foreach(int b in new[]{-1,1})
                        Block(Tone.Slate,lamp+a*.132f,.734f,z+b*.132f,.026f,.361f,.026f);
                    Block(Tone.Slate,lamp,.568f,z,.332f,.049f,.332f);
                    Block(Tone.Jade,lamp,1.017f,z,.252f,.068f,.252f);
                    Block(Tone.Gold,lamp,1.087f,z,.074f,.093f,.074f);
                }
            }

            public readonly List<Tone> Used = new();

            public void Door()
            {
                foreach (int side in new[]{-1,1})
                {
                    for (int i=0;i<7;i++)
                        Block(Tone.Brick,side*(.115f+i*.2f),1.13f,2.618f,.19f,2.18f,.038f);
                    foreach (float y in new[]{.2f,1.14f,2.07f})
                    {
                        Block(Tone.Bark,side*.71f,y,2.58f,1.39f,.115f,.05f);
                        for(int i=0;i<5;i++)
                            Bush(new Vector3(side*(.18f+i*.26f),y,2.543f),.032f,.032f,Tone.Gold,Tone.Gold,5);
                    }
                    Block(Tone.Bark,side*.055f,1.13f,2.585f,.08f,2.22f,.05f);
                    float x=side*.245f;
                    Block(Tone.Gold,x,1.24f,2.54f,.11f,.13f,.045f);
                    var center=new Vector3(x,1.115f,2.50f);
                    Vector3 Arc(int i) => new Vector3(Cos(i*PI/12),Sin(i*PI/12),0);
                    for(int i=0;i<24;i++)
                    {
                        var a=Arc(i); var b=Arc(i+1);
                        Face(Tone.Gold,center+a*.095f,center+b*.095f,center+b*.122f,center+a*.122f);
                    }
                }
            }

            private void Portal()
            {
                for(int i=-15;i<=15;i++)
                {
                    float lift=.19f*Pow(Abs(i)/15f,4);
                    for(int j=-3;j<=3;j++)
                    {
                        float y=2.79f+lift-.065f*Abs(j);
                        Block(Tone.Jade,i*.13f,y,2.8f+j*.17f,.131f,.115f,.18f);
                        Block(Tone.Pine,i*.13f,y+.065f,2.8f+j*.17f,.046f,.05f,.19f);
                    }
                    Block(Tone.Slate,i*.13f,2.84f+lift,2.8f,.132f,.19f,.14f);
                }
                Block(Tone.Gold,0,2.416f,2.395f,1.07f,.34f,.06f);
                Block(Tone.Pine,0,2.416f,2.355f,1.014f,.29f,.04f);
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.23f;
                    Block(Tone.Gold,x,2.41f,2.32f,.035f,i==0?.19f:.115f,.04f);
                    Block(Tone.Gold,x,2.357f,2.32f,.166f,.028f,.04f);
                }
                foreach(int side in new[]{-1,1})
                {
                    float x=side*1.59f;
                    Block(Tone.Stone,x,.15f,2.8f,.43f,.3f,.69f);
                    Block(Tone.Bark,x,2.19f,2.55f,.49f,.15f,.53f);
                    Block(Tone.Gold,x,2.03f,2.18f,.025f,.48f,.025f);
                    Bush(new Vector3(x,1.84f,2.18f),.155f,.217f,Tone.Petal,Tone.Light,10);
                    foreach(float y in new[]{1.65f,2.03f})
                        Block(Tone.Gold,x,y,2.18f,.149f,.045f,.149f);
                }
            }

            // Leave the full central road and both drawing pads clear.
            private void Bank(int side,float edge,int inland)
            {
                for(int i=0;i<9;i++)
                {
                    float x=side*(1.6f+.31f*i);
                    Block(i%3==0?Tone.Sand:Tone.Stone,x,.074f,edge+inland*.064f,.304f,.148f,.19f);
                    if(i<2) continue;
                    var p=new Vector3(x,.078f,edge-inland*Rand(.08f,.24f));
                    Bush(p,Rand(.08f,.17f),Rand(.07f,.15f),Tone.Slate,Tone.Stone,6);
                    for(int k=0;k<6;k++)
                    {
                        var dir=Radial(k*1.05f);
                        var basePoint=p+dir*.065f;
                        var tip=basePoint+dir*.105f+up*Rand(.14f,.43f);
                        var w=Cross(dir,up)*.022f;
                        Face(Tone.Grass,basePoint-w,basePoint+w,tip);
                        Face(Tone.Leaf,basePoint+w,basePoint-w,tip);
                    }
                    if(i%2==0) continue;
                    var pad=p-inland*forward*Rand(.29f,.58f);
                    Bush(pad,.143f,.012f,Tone.Pine,Tone.Leaf,9);
                    if(i==5) Bush(pad+up*.047f,.062f,.055f,Tone.Petal,Tone.Light,7);
                }
            }

            private void MainGarden()
            {
                Portal();
                foreach (int side in new[]{-1,1})
                {
                    Gate(side);
                    Wall(side);
                    Bank(side,-5.1f,-1);
                    Bank(side,-2.55f,1);
                    foreach(float z in new[]{-6.4f,-1.18f,1.01f,4.72f}) Border(side,z);
                    foreach(float z in new[]{-6.24f,.32f})
                        Banyan(new Vector3(side*3.29f,0,z),Rand(.91f,1.07f));
                    foreach(float z in new[]{-5.4f,-1.6f,2.9f,6.2f})
                        Banyan(new Vector3(side*6.45f,0,z),Rand(1.16f,1.47f));
                    Block(Tone.Slate,side*4.42f,1.53f,.45f,.49f,.083f,16.23f);
                    for(int i=0;i<90;i++)
                        Block(Tone.Jade,side*4.42f,1.59f,-7.55f+i*.18f,.55f,.073f,.12f);
                    Palm(new Vector3(side*4.96f,0,5.76f),5.03f);
                    for (int k=0;k<7;k++)
                        Bush(new Vector3(side*(1.98f+.336f*k),.216f,6.67f+Rand(-.13f,.13f)),
                            Rand(.23f,.33f),Rand(.19f,.4f),Tone.Pine,Tone.Leaf);
                }
            }

            private void LabGarden(Transform yard)
            {
                for(int i=1;i<=4;i++)
                    Banyan(yard.Find("Tree_0"+i).localPosition,1);
                var road=yard.Find("MainRoad");
                Block(Tone.Grass,0,.001f,-9.24f,2.93f,.006f,1.48f);
                float roadTop=road.localPosition.y+road.localScale.y*road.GetComponent<Renderer>().localBounds.max.y;
                for(int j=0;j<29;j++)
                for(int k=0;k<5;k++)
                {
                    float x=(k-2)*.554f, z=-8.2f+j*.51f;
                    Block(Rand(0,1)<.22f?Tone.Stone:Tone.Sand,x,roadTop+.002f,z,.546f,.004f,.502f);
                }
                foreach(int side in new[]{-1,1})
                {
                    Wall(side);
                    Gate(side);
                    Block(Tone.Grass,side*5.73f,.001f,0,8.53f,.006f,19.96f);
                    foreach(float z in new[]{-6.74f,-3.55f,.75f,4.63f}) Border(side,z);
                    foreach(float z in new[]{-6f,-2.6f,1.24f,5.74f,8.8f})
                        Banyan(new Vector3(side*Rand(6.3f,7.9f),0,z),Rand(1.02f,1.55f));
                    Palm(new Vector3(side*4.96f,0,5.76f),5.03f);
                    Palm(new Vector3(side*5.72f,0,7.48f),5.84f);
                    for(int k=0;k<9;k++)
                        Bush(new Vector3(side*(1.37f+.332f*k),.216f,6.67f+Rand(-.13f,.13f)),
                            Rand(.23f,.353f),Rand(.19f,.4f),Tone.Pine,Tone.Leaf);
                    for(int i=0;i<460;i++)
                    {
                        float x=Rand(1.63f,4.12f), z=Rand(-7.82f,6.22f);
                        if (Abs(z-2.8f)<.42f) continue;
                        var p=new Vector3(x*side,.006f,z);
                        for(int j=0;j<3;j++)
                        {
                            var offset=Radial(j*2.1f)*.025f;
                            var tip=p+up*Rand(.054f,.149f)+offset*2;
                            Face(Tone.Grass,p-offset,p+offset,tip);
                            Face(Tone.Grass,p+offset,p-offset,tip);
                        }
                    }
                }
            }

            public Mesh Build(Transform yard, bool main)
            {
                if (main) MainGarden();
                else LabGarden(yard);
                return Finish();
            }

            public Mesh Finish()
            {
                var result=new Mesh { name="Garden · 5502",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                result.SetVertices(vertices);
                result.SetUVs(0,vertices.ConvertAll(p => new Vector2(p.x,p.z)*.42f));
                for (int i=0;i<triangles.Length;i++)
                    if (triangles[i]!=null) Used.Add((Tone)i);
                result.subMeshCount=Used.Count;
                for (int i=0;i<Used.Count;i++) result.SetTriangles(triangles[(int)Used[i]],i);
                result.RecalculateNormals();
                result.RecalculateBounds();
                return result;
            }
        }
    }
}
