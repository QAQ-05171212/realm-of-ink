using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RealmOfInk.Geometry
{
    // Local courtyard coordinates. The facade faces -Z. Distances also drive UVs.
    internal sealed partial class HallGeometry
    {
        internal enum Finish { Brick, Stone, Wood, Glaze, Tile, Shadow, Glass, Cream, Clay, Brass, Slate }
        private readonly List<Vector3> points = new();
        private readonly List<Vector2> uv = new();
        private readonly List<int>[] indices = new List<int>[Enum.GetNames(typeof(Finish)).Length];

        private void Face(Finish m, Vector3 a, Vector3 b, Vector3 c, Vector3? d = null)
        {
            int start = points.Count;
            var ids = indices[(int)m] ??= new List<int>();
            var normal = Vector3.Cross(b-a,c-a).normalized;
            // Project each plane onto its dominant axes, keeping brick courses level.
            float period = m == Finish.Brick ? .64f : m == Finish.Glaze ? .16f : 1f;
            void Vertex(Vector3 p)
            {
                points.Add(p);
                var coord = Abs(normal.y) > .707f ? new Vector2(p.x,p.z) :
                    new Vector2(Abs(normal.x) > Abs(normal.z) ? p.z : p.x,p.y);
                uv.Add(coord/period);
            }
            Vertex(a); Vertex(b); Vertex(c);
            ids.Add(start); ids.Add(start+1); ids.Add(start+2);
            if (!d.HasValue) return;
            Vertex(d.Value);
            ids.Add(start); ids.Add(start+2); ids.Add(start+3);
        }

        // Extrude a convex clockwise profile, optionally chamfering its exposed rim.
        private void Extrude(Finish m, float z, float depth, Vector2[] outline, float bevel = 0)
        {
            var center = Vector2.zero;
            foreach (var p in outline) center += p/outline.Length;
            Vector3 At(int i, float offset, float inset = 0)
            {
                var p = Vector2.MoveTowards(outline[i],center,inset);
                return new Vector3(p.x,p.y,z+offset);
            }
            for (int i=0; i<outline.Length; i++)
            {
                int j = (i+1)%outline.Length;
                Face(m, At(i,bevel),At(i,depth),At(j,depth),At(j,bevel));
                if (bevel>0) Face(m,At(i,0,bevel),At(i,bevel),At(j,bevel),At(j,0,bevel));
                if (i<2) continue;
                Face(m,At(0,0,bevel),At(i-1,0,bevel),At(i,0,bevel));
                Face(m,At(0,depth),At(i,depth),At(i-1,depth));
            }
        }

        private void Box(Finish m,float x,float y,float z,float w,float h,float depth,float bevel=0,float tilt=0)
        {
            Vector2 P(float u,float v) => new Vector2(x,y) +
                new Vector2(u*Cos(tilt)-v*Sin(tilt),u*Sin(tilt)+v*Cos(tilt));
            w *= .5f; h *= .5f;
            Extrude(m,z,depth,new[]{P(-w,-h),P(-w,h),P(w,h),P(w,-h)},bevel);
        }

        private void Arch(Finish m,float x,float y,float z,float inner,float outer,int count,bool full=false)
        {
            float delta = (full ? 2 : 1)*PI/count;
            Vector2 P(float r,float a) => new Vector2(x+r*Cos(a),y+r*Sin(a));
            for (int i=0; i<count; i++)
            {
                float a=i*delta,b=a+delta;
                var material = m==Finish.Clay && i%3==1 ? Finish.Brick : m;
                Extrude(material,z,.047f,inner==0 ?
                    new[]{P(0,0),P(outer,b),P(outer,a)} :
                    new[]{P(inner,a),P(inner,b),P(outer,b),P(outer,a)});
            }
        }

        // Sweep a half-round roll along a roof slope. Cap the visible eave end.
        private void Roll(Vector3 start,Vector3 end,Vector3 across,float radius)
        {
            var up = Vector3.Cross(end-start,across).normalized;
            if (up.y<0) { across = -across; up = -up; }
            Vector3 Section(int i) => radius*(Cos(i*PI/6)*across+Sin(i*PI/6)*up);
            for (int i=0;i<6;i++)
            {
                var a=Section(i);
                var b=Section(i+1);
                Face(Finish.Tile,start+a,start+b,end+b,end+a);
                Face(Finish.Glaze,start,start+b,start+a);
            }
        }

        private static Texture2D Pattern(Finish m)
        {
            const int size=256;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true) { name=m.ToString(), anisoLevel=4 };
            var pixels=new Color32[size*size];
            var rng=new System.Random(501+(int)m);
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float noise=(float)rng.NextDouble()-.5f;
                float v;
                if (m==Finish.Wood)
                    v=.81f+.09f*Sin(x*.83f+Sin(y*PI/64+x*.2f))+.13f*noise;
                else
                {
                    bool tile=m==Finish.Glaze;
                    int h=m==Finish.Brick?16:tile?64:32;
                    int w=tile?64:h*2, row=y/h, u=(x+(tile?0:row%2*w/2))%size;
                    float shade=((row*47+(u/w)*73+row*(u/w)*19)%29)/29f;
                    bool seam=u%w<2 || y%h<2;
                    v=seam ? (tile ? 1f : .53f) : .68f+.27f*shade+.13f*noise;
                    if (tile && Abs(u%w-32)+Abs(y%h-32)<16) v*=.56f;
                    if (m==Finish.Brick && seam)
                    {
                        pixels[y*size+x]=new Color(.95f,1f,1f);
                        continue;
                    }
                }
                pixels[y*size+x]=new Color(v,v,v);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        public Mesh Build(out Material[] materials)
        {
            Model();
            string[] colors={"D18C68","D9CBB5","493630","508D78","467B6D","302827",
                "293944","E5D7BA","B5633E","D6AA61","363C42"};
            var mesh = new Mesh { name="Huaishi · detailed",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=indices.Length;
            materials=new Material[indices.Length];
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            for (int i=0;i<indices.Length;i++)
            {
                mesh.SetTriangles(indices[i],i);
                var m=(Finish)i;
                ColorUtility.TryParseHtmlString("#"+colors[i],out var color);
                var mat=new Material(shader){name="Hall "+m,color=color};
                mat.SetFloat("_Smoothness",m==Finish.Glass?.72f:m==Finish.Tile?.42f:.14f);
                if (i<4) mat.mainTexture=Pattern(m);
                materials[i]=mat;
            }
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
