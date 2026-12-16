using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    // The stroke between the banks drives a second, distant layer of the scene.
    // Its lateral deviations are sampled in river coordinates, independent of drawing direction.
    sealed class SketchLandscape
    {
        readonly Mesh mesh;
        readonly Transform root;
        public SketchLandscape(Studio art,Scene courtyard)
        {
            root=new GameObject("Sketch horizon").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject,courtyard);
            mesh=new Mesh {name="Stroke ridgeline"};
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=art.ColorOf("32636A");
        }

        public void Rebuild(Vector3[] points)
        {
            const int n=96;
            var v=new Vector3[(n+1)*3];
            var indices=new int[n*12];
            for(int i=0;i<=n;i++)
            {
                float t=(float)i/n, z=Mathf.Lerp(-5.45f,-2.2f,t);
                float offset=0,weight=0;
                foreach(Vector3 p in points)
                {
                    float w=Mathf.Exp(-32*(z-p.z)*(z-p.z));
                    offset+=w*p.x;
                    weight+=w;
                }
                float h=12+Mathf.Abs(t-.5f)*22+Mathf.Sin(22*t)*2+Mathf.Sin(t*61);
                h+=Mathf.Clamp(offset/Mathf.Max(.01f,weight),-1.5f,1.5f)*5;
                float x=(t-.5f)*124;
                v[3*i]=new Vector3(x,-2,43);
                v[3*i+1]=new Vector3(x,h*.6f,50+Mathf.Sin(t*17)*4);
                v[3*i+2]=new Vector3(x,h,56+Mathf.Sin(t*27)*2);
                if(i==n) continue;
                for(int j=0;j<2;j++)
                {
                    int k=3*i+j, b=i*12+j*6;
                    indices[b]=k;indices[b+1]=k+1;indices[b+2]=k+3;
                    indices[b+3]=k+1;indices[b+4]=k+4;indices[b+5]=k+3;
                }
            }
            mesh.Clear();
            mesh.vertices=v;
            mesh.triangles=indices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
        public void Dispose()
        {
            if(mesh) Object.Destroy(mesh);
        }
    }
}
