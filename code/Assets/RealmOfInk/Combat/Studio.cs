using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RealmOfInk.Combat
{
    // Flat-faced tapered prisms. Cached meshes/materials are owned by the scene instance.
    public sealed class Studio
    {
        public const string Ink="152437", Jade="18786F", Pale="FFEDC0", Gold="F5B451",
            Red="DC3826", Dark="471C2B", Stone="40546A", Teal="55FBDD";
        readonly Dictionary<string, Material> paint = new();
        readonly Dictionary<(int,float), Mesh> solids = new();
        readonly Shader shader;
        Mesh[] parts;
        Material vertexPaint;
        public Transform Model(Transform parent,string name,int index,Vector3 local)
        {
            if(parts==null) ReadModels();
            var t=Joint(parent,name);
            t.localPosition=local;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=parts[index];
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=vertexPaint;
            return t;
        }

        // The artist source and joint ordering live in site/art/pack-unity.mjs.
        void ReadModels()
        {
            var data=Resources.Load<TextAsset>("Kangyuan");
            if(!data) throw new InvalidDataException("Kangyuan model pack missing");
            using var input=new BinaryReader(new MemoryStream(data.bytes));
            if(input.ReadUInt32()!=0x3347594b || input.ReadInt32()!=40)
                throw new InvalidDataException("Unexpected Kangyuan model version");
            vertexPaint=new Material(shader);
            vertexPaint.SetFloat("_VertexPigment",1);
            parts=new Mesh[40];
            for(int k=0;k<parts.Length;k++)
            {
                int n=input.ReadInt32(),count=input.ReadInt32();
                if(n<1 || n>65535 || count<3 || count%3!=0 || count>400000)
                    throw new InvalidDataException("Invalid joint mesh");
                Vector3 ReadVector()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                var positions=new Vector3[n];
                var normals=new Vector3[n];
                var colors=new Color32[n];
                for(int i=0;i<n;i++)
                {
                    positions[i]=ReadVector();
                    normals[i]=ReadVector();
                    colors[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),input.ReadByte());
                }
                var indices=new int[count];
                for(int j=0;j<count;j++) indices[j]=input.ReadUInt16();
                parts[k]=new Mesh {name="Kangyuan "+k,vertices=positions,normals=normals,colors32=colors,triangles=indices};
            }
        }
        public Studio(Shader pigment) { shader = pigment; }
        public void Dispose()
        {
            if(parts!=null) foreach(var part in parts) Object.Destroy(part);
            if(vertexPaint) Object.Destroy(vertexPaint);
            foreach (var item in paint.Values) Object.Destroy(item);
            foreach (var item in solids.Values) Object.Destroy(item);
        }

        public Material ColorOf(string hex)
        {
            if (!paint.TryGetValue(hex, out Material m))
            {
                ColorUtility.TryParseHtmlString("#" + hex, out Color c);
                paint.Add(hex, m = new Material(shader) { color = c });
            }
            return m;
        }

        public static Transform Joint(Transform parent, string name, float x=0, float y=0, float z=0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x,y,z);
            return t;
        }

        Mesh Solid(int n, float taper)
        {
            if (solids.TryGetValue((n,taper),out var result)) return result;
            var vertices = new List<Vector3>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { vertices.Add(a); vertices.Add(b); vertices.Add(c); }
            Vector3 Ring(int i) => Quaternion.Euler(0, (i+.5f)*360/n, 0) * Vector3.forward * (.5f / Mathf.Cos(Mathf.PI/n));
            Vector3 h = Vector3.up * .5f;
            for (int i=0; i<n; ++i)
            {
                Vector3 a = Ring(i), b = Ring(i+1), u = a*taper+h, v = b*taper+h;
                Tri(a-h,b-h,u);
                Tri(u,b-h,v);
                Tri(h,u,v);
                Tri(-h,b-h,a-h);
            }
            var ids = new int[vertices.Count];
            for (int i=0;i<ids.Length;++i) ids[i]=i;
            result = new Mesh { name="Faceted " + n, vertices=vertices.ToArray(), triangles=ids };
            result.RecalculateNormals();
            solids.Add((n,taper),result);
            return result;
        }

        public Transform Part(Transform parent,string color,float x,float y,float z,float w,float h,float d,
            int sides=4,float taper=1,float roll=0,float pitch=0)
        {
            Transform t=Joint(parent,"Pigment",x,y,z);
            t.localScale=new Vector3(w,h,d);
            t.localRotation=Quaternion.Euler(pitch,0,roll);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Solid(sides,taper);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ColorOf(color);
            return t;
        }

        public LineRenderer Circle(Transform parent,string color,float r,float width,int segments=80)
        {
            var line = Joint(parent,"Circle").gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.loop=true;
            line.positionCount=segments;
            line.widthMultiplier=width;
            line.sharedMaterial=ColorOf(color);
            for (int i=0;i<segments;i++)
                line.SetPosition(i, Quaternion.Euler(0,360f*i/segments,0)*Vector3.forward*r);
            return line;
        }

        public void Court(Transform parent)
        {
            Part(parent,"324858",0,-.28f,0,23,.55f,23,64);
            for(int i=1; i<=5; i++)
                Circle(parent,i==5 ? Gold : "587077",i*2.2f,.035f).transform.localPosition=Vector3.up*.015f;
            Circle(parent,Gold,10.8f,.07f).transform.localPosition=Vector3.up*.02f;
            var rng=new System.Random(612);
            for(int i=0;i<48;i++)
            {
                var pivot=Joint(parent,"Radial");
                pivot.localRotation=Quaternion.Euler(0,i*7.5f,0);
                Part(pivot, i%3==0 ? Gold : "99774E",0,.015f,10.4f,.07f,.02f,i%3==0?.68f:.25f);
                if(i%3==0)
                {
                    Part(pivot,Ink,0,.37f,11.6f,.68f,.8f,.68f,6,.8f);
                    Part(pivot,Gold,0,.99f,11.6f,.42f,.49f,.42f,6);
                    Part(pivot,Dark,0,1.36f,11.6f,.85f,.32f,.85f,6,.12f);
                    Part(pivot,"6F3831",2.28f,.46f,11.6f,4.1f,.11f,.16f);
                }
                float distance=28+rng.Next(20);
                float height=rng.Next(8,28);
                Part(pivot,i%2==0?"526771":"344B58",0,height*.5f-6,distance,14,height,12,7,.16f,rng.Next(-19,19));
                if(i%8==3 || i%8==5)
                {
                    // Keep the canopy outside the maximum third-person camera orbit.
                    var tree=Joint(pivot,"Kapok",0,0,6);
                    Part(tree,Dark,0,2.5f,15,.86f,6,1,7,.5f,10);
                    for(int k=-2;k<=2;k++)
                    {
                        Part(tree,Dark,k*.6f,4.1f,15,.38f,3.9f,.42f,6,.6f,-k*25);
                        Part(tree,k%2==0?Red:"A52B2A",k*1.5f,6-Mathf.Abs(k)*.72f,15,3.8f,2.2f,4,7,.59f,k*12);
                    }
                }
                for(int k=0;k<3;k++)
                    Part(pivot,k==0?Red:"A44535",rng.Next(-30,30)*.1f,.024f,rng.Next(18,106)*.1f,.09f,.018f,.16f,5);
            }
            for(int i=0;i<4;i++)
            {
                var gate=Joint(parent,"Gate");
                gate.localRotation=Quaternion.Euler(0,i*90,0);
                gate.localPosition=gate.localRotation*Vector3.forward*5;
                for(int side=-1;side<=1;side+=2)
                {
                    Part(gate,"962D26",side*3,2.96f,14,.62f,6,.62f,8);
                    Part(gate,Ink,side*3,.54f,14,1,1,1,8,.81f);
                    Part(gate,Gold,side*3,4.7f,14,.73f,.2f,.73f,8);
                    Part(gate,Red,side*2.15f,4.15f,14,.53f,.86f,.53f,8);
                    Part(gate,Gold,side*2.15f,3.61f,14,.1f,.32f,.1f);
                    Part(gate,Ink,side*4.55f,6.38f,14,2.6f,.28f,2.7f,4,1,side*15);
                }
                Part(gate,Dark,0,5.23f,14,9,.69f,.89f);
                Part(gate,Gold,0,5.66f,14,9.4f,.13f,1);
                Part(gate,Ink,0,6.23f,14,10,1.14f,3,4,.49f);
                Part(gate,Jade,0,6.84f,14,6,.17f,.5f);
            }
            Part(parent,"FFF7C1",9,10,26,6,.25f,6,48,1,0,90);
        }
    }
}
