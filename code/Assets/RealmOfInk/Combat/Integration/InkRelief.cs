using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmOfInk.Combat.Integration
{
    sealed class InkRelief
    {
        readonly Transform root;
        readonly Mesh mesh;
        readonly MeshRenderer front;
        readonly List<(Vector3 a,Vector3 b)> edges=new();
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        Vector3 step,forward;
        Bounds swept;
        float travelled,earliest;
        public int Target { get; private set; }
        public int Lines { get; private set; }
        public bool Closed { get; private set; }
        public int Triangles=>triangles.Count/3;
        public Vector3 Contact { get; private set; }
        public bool Active=>root.gameObject.activeSelf;

        public InkRelief(Material material,Transform parent)
        {
            root=Studio.Joint(parent,"Ink wave");
            mesh=new Mesh {name="Handwritten wave"};
            mesh.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            front=root.gameObject.AddComponent<MeshRenderer>();
            front.sharedMaterial=material;
            Stop();
        }

        public void Launch(SigilReader reader,Vector3 eye,Quaternion facing)
        {
            var paths=reader.Paths;
            Lines=paths.Count;
            Closed=reader.Closed;
            Vector2 lo=paths[0][0],hi=lo;
            foreach(var path in paths) foreach(var p in path){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
            var center=(lo+hi)*.5f;
            float scale=2.35f/Mathf.Max(1,hi.x-lo.x,hi.y-lo.y);
            edges.Clear();vertices.Clear();uv.Clear();triangles.Clear();
            foreach(var path in paths) Trace(path,center,scale,facing);
            mesh.Clear();
            mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            forward=facing*Vector3.forward;
            travelled=0;
            front.enabled=false;
            root.SetLocalPositionAndRotation(eye+forward*.32f,facing);
            root.gameObject.SetActive(true);
        }

        void Trace(Vector2[] path,Vector2 center,float scale,Quaternion facing)
        {
            const int sides=8,stride=sides+2;
            Vector3 last=default;
            float length=0;
            for(int i=0;i<path.Length;i++)
            {
                Vector2 p=(path[i]-center)*scale;
                var at=new Vector3(p.x,-p.y,0);
                var t=path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(i-1,0)];
                var normal=t.sqrMagnitude<.001f?Vector3.up:new Vector3(t.y,t.x,0).normalized;
                float radius=.032f+.021f*Mathf.Sin(Mathf.PI*i/(path.Length-1));
                int first=vertices.Count;
                for(int j=0;j<sides;j++)
                {
                    float a=j*Mathf.PI*2/sides;
                    vertices.Add(at+radius*(Mathf.Cos(a)*normal+Mathf.Sin(a)*Vector3.forward));
                    uv.Add(new Vector2(0,-1));
                    if(i>0) Quad(first+j,first+(j+1)%sides,stride);
                }
                if(i>0)
                {
                    edges.Add((facing*last,facing*at));
                    length+=Vector3.Distance(last,at);
                    Quad(first+sides,first+sides+1,stride);
                }
                vertices.Add(at);
                vertices.Add(at*1.035f-Vector3.forward*.86f);
                uv.Add(new Vector2(length,0));
                uv.Add(new Vector2(length,1));
                last=at;
            }
        }

        void Quad(int x,int y,int stride)
        {
            triangles.Add(x-stride);triangles.Add(y-stride);triangles.Add(x);
            triangles.Add(y-stride);triangles.Add(y);triangles.Add(x);
        }

        public void BeginStep(float dt)
        {
            earliest=2;
            Target=-1;
            // Let the complete outline appear in front of the brush before cruising.
            float distance=Mathf.Min(48-travelled,dt*(travelled<2.6f?15:11));
            step=forward*distance;
            travelled+=distance;
            swept=new Bounds(root.localPosition+step*.5f,
                new Vector3(Mathf.Abs(step.x),Mathf.Abs(step.y),Mathf.Abs(step.z))+Vector3.one*3.6f);
        }

        public void Check(int id,Bounds box,Vector3 drift=default)
        {
            box.Expand(.104f);
            var broad=box;
            broad.Encapsulate(new Bounds(box.center+drift,box.size));
            if(!swept.Intersects(broad)) return;
            Vector3 pos=root.localPosition;
            foreach(var edge in edges)
            {
                if(!StrokeSweep.Contact(pos+edge.a,pos+edge.b,step,box,drift,out float t,out var point)
                   || t>=earliest) continue;
                earliest=t;
                Target=id;
                Contact=point;
            }
        }

        public void FinishStep()
        {
            front.enabled=travelled>1.6f;
            root.localPosition+=step*Mathf.Min(1,earliest);
            if(Target>=0 || travelled>=48) Stop();
        }

        public void Stop()=>root.gameObject.SetActive(false);
        public void Dispose()=>Object.Destroy(mesh);
    }
}
