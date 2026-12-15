using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

static class CampusBuilder
{
    const string Root = "Assets/RealmOfInk/Geometry/";
    static readonly Dictionary<Material,List<CombineInstance>> parts = new Dictionary<Material,List<CombineInstance>>();
    static Mesh cube, sphere;
    static Material Paint(string name,string color)
    {
        string path=Root+"Materials/M_"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) {
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m,path);
        }
        ColorUtility.TryParseHtmlString("#"+color,out var c);
        m.color=c;
        m.SetFloat("_Smoothness",.16f);
        EditorUtility.SetDirty(m);
        return m;
    }
    static void Add(Material m,Vector3 p,Vector3 size,Quaternion rotation,Mesh shape)
    {
        if(!parts.ContainsKey(m)) parts[m]=new List<CombineInstance>();
        parts[m].Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,rotation,size)});
    }
    static void Box(Material m,float x,float y,float z,float w,float h,float d,float angle=0)
    {
        Add(m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,angle),cube);
    }
    static void Beam(Material m,Vector3 a,Vector3 b,float size)
    {
        Add(m,(a+b)/2,new Vector3(size,size,(b-a).magnitude+size),Quaternion.LookRotation(b-a),cube);
    }
    static void Roof(Material tile,Material trim,float y,float z,float w,float d,float rise)
    {
        for(int i=0;i<36;i++){
            float t=i/36f;
            Box(tile,0,y+rise*t,z,w-d*t,rise/36+.004f,d*(1-t));
        }
        Box(trim,0,y+rise,z,w-d+.32f,.12f,.14f);
        foreach(int s in new[]{-1,1})
        foreach(int f in new[]{-1,1}){
            Beam(trim,new Vector3(s*w/2,y,z+f*d/2),new Vector3(s*(w-d)/2,y+rise,z),.075f);
            for(int j=0;j<18;j++){
                float x=w*.5f*j/18;
                float t=Mathf.Min(1,(w-2*x)/d);
                Beam(trim,new Vector3(s*x,y,z+f*d/2),new Vector3(s*x,y+rise*t,z+f*d/2*(1-t)),.027f);
            }
        }
    }
    static void Bake(Transform root,string name)
    {
        var groups=new List<CombineInstance>();
        foreach(var set in parts.Values){
            var sub=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            sub.CombineMeshes(set.ToArray());
            groups.Add(new CombineInstance{mesh=sub});
        }
        string path=Root+"Prefabs/"+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){
            mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            AssetDatabase.CreateAsset(mesh,path);
        }
        mesh.Clear();
        mesh.CombineMeshes(groups.ToArray(),false,false);
        EditorUtility.SetDirty(mesh);
        var obj=root.Find(name);
        if(!obj){
            obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            obj.SetParent(root,false);
        }
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterials=parts.Keys.ToArray();
        Debug.Log("CampusBake "+name+" "+mesh.vertexCount+" "+mesh.triangles.Length/3);
        foreach(var g in groups) Object.DestroyImmediate(g.mesh);
        parts.Clear();
    }
    [MenuItem("Realm of Ink/Geometry/Rebuild Campus Details")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        parts.Clear();
        string path=Root+"Prefabs/Courtyard.prefab";
        var obj=PrefabUtility.LoadPrefabContents(path);
        try{
            var root=obj.transform;
            root.Find("SealPlaceholder").GetComponent<Collider>().isTrigger=true;
            cube=root.Find("MainRoad").GetComponent<MeshFilter>().sharedMesh;
            sphere=root.Find("Tree_01/Crown").GetComponent<MeshFilter>().sharedMesh;
            var red=Paint("HuaishiBrick","AD4934");
            var dark=Paint("Gallery","452B28");
            var stone=Paint("Granite","E5CBA4");
            var jade=Paint("GreenTile","206052");
            var ridge=Paint("JadeRidge","38806B");
            var glass=Paint("Window","23404A");
            var gold=Paint("Brass","E7AA50");
            var green=Paint("Banyan","35704B");
            var light=Paint("NewLeaves","72A04F");
            var tree=Paint("Bark","694432");
            foreach(Transform child in root.Find("TeachingBuilding"))
                child.GetComponent<Renderer>().enabled=false;
            var brick=Paint("HallClay","B47A5D");
            var wine=Paint("HallJoinery","792434");
            var grey=Paint("HallStone","B4A697");
            var recess=Paint("HallShade","302C31");
            var ceramic=Paint("HallCeramic","427561");
            void Arch(float x,float y,float z,float r,Material mat)
            {
                for(int k=0;k<18;k++){
                    float angle=(k+.5f)*Mathf.PI/18;
                    Box(mat,x+r*Mathf.Cos(angle),y+r*Mathf.Sin(angle),z,r*.18f,.065f,.055f,angle*Mathf.Rad2Deg-90);
                }
            }
            void Window(float x,float y,float z,float h,bool rounded)
            {
                Box(wine,x,y,z,.52f,h,.072f);
                Box(glass,x,y,z-.04f,.418f,h-.10f,.024f);
                Box(wine,x,y,z-.06f,.037f,h,.034f);
                for(int k=-1;k<=1;k++) Box(wine,x,y+h*k*.22f,z-.06f,.45f,.026f,.03f);
                Box(grey,x,y-h/2,z-.02f,.61f,.055f,.13f);
                if(!rounded) return;
                Add(glass,new Vector3(x,y+h/2,z),new Vector3(.46f,.46f,.052f),Quaternion.identity,sphere);
                Arch(x,y+h/2,z-.044f,.247f,wine);
                Box(wine,x,y+h/2+.11f,z-.05f,.028f,.22f,.03f);
            }

            // Recessed two-storey portico, approached by a narrow central stair.
            Box(grey,0,.32f,8.97f,8.95f,.64f,2.35f);
            Box(recess,0,2.04f,9.19f,3.26f,2.84f,1.55f);
            Box(brick,0,1.41f,8.35f,3.15f,1.58f,.23f);
            Box(grey,0,.62f,7.91f,3.25f,.11f,1.05f);
            for(int i=0;i<8;i++) Box(grey,0,.04f+i*.08f,6.31f+i*.14f,1.33f,.08f,.15f);
            Box(wine,0,1.13f,8.17f,.73f,1.02f,.1f);
            Box(dark,0,1.13f,8.1f,.022f,1,.04f);
            Box(grey,0,1.65f,8.14f,.91f,.073f,.16f);
            Arch(0,1.66f,8.15f,.39f,grey);
            Box(ceramic,0,1.85f,8.1f,.15f,.15f,.04f,45);
            for(int i=0;i<4;i++){
                float x=(i-1.5f)*.98f;
                Box(brick,x,2.04f,7.59f,.21f,2.82f,.38f);
                Box(ceramic,x,1.98f,7.39f,.07f,2.39f,.028f);
                Box(grey,x,.78f,7.58f,.29f,.31f,.46f);
                for(int j=0;j<3;j++) Box(grey,x,3.27f+j*.09f,7.58f,.29f+j*.14f,.1f,.49f);
            }
            Box(grey,0,3.52f,7.61f,3.4f,.12f,.62f);
            Roof(jade,ridge,3.65f,8.92f,6.95f,3.28f,.63f);
            foreach(int side in new[]{-1,1}){
                float x=side*2.28f;
                Window(side*.98f,1.2f,8.17f,.94f,false);
                Window(side*.98f,2.76f,8.36f,.93f,true);
                Box(grey,side*.79f,.38f,6.85f,.21f,.76f,1.23f);
                Box(grey,side*.79f,.82f,7.34f,.28f,.24f,.29f);
                // Low flanking wings and projecting gabled towers.
                Box(brick,side*3.8f,1.42f,9.13f,1.36f,1.68f,2);
                Box(grey,side*3.8f,2.29f,9.1f,1.43f,.09f,2.15f);
                Box(jade,side*3.8f,2.38f,9.1f,1.48f,.1f,2.2f);
                Window(side*3.8f,1.31f,8.08f,.98f,true);
                Box(grey,x,.34f,8.57f,1.78f,.68f,2.95f);
                Box(brick,x,2.72f,8.57f,1.69f,4.16f,2.85f);
                for(int k=0;k<39;k++) Box(red,x,.78f+k*.102f,7.142f,1.68f,.009f,.01f);
                for(int k=0;k<22;k++) Box(brick,x,4.79f+k*.025f,8.57f,1.69f*(1-k/22f),.03f,2.85f);
                foreach(float y in new[]{.65f,4.26f,4.61f}) Box(grey,x,y,7.12f,1.74f,.066f,.13f);
                foreach(int sign in new[]{-1,1}){
                    float strip=x+sign*.641f;
                    foreach(float y in new[]{1.16f,2.64f,3.98f,4.43f}){
                        float h=y==2.64f?1.89f:y==1.16f?.61f:y==3.98f?.48f:.2f;
                        Box(ceramic,strip,y,7.117f,.17f,h,.05f);
                        for(int j=-1;j<=1;j++) Box(jade,strip+j*.045f,y,7.088f,.012f,h,.012f);
                    }
                    float angle=-sign*31;
                    Box(jade,x+sign*.54f,5.08f,8.51f,1.31f,.105f,3.43f,angle);
                    Box(wine,x+sign*.54f,5.045f,6.775f,1.32f,.108f,.088f,angle);
                    Box(grey,x+sign*.32f,4.82f,7.09f,.78f,.073f,.1f,angle);
                }
                Box(ridge,x,5.445f,8.5f,.085f,.10f,3.55f);
                Window(x,1.36f,7.055f,.76f,true);
                Window(x,2.71f,7.055f,.58f,false);
                Window(x,3.83f,7.055f,.61f,false);
                Arch(x,4.18f,7.054f,.37f,red);
                Add(stone,new Vector3(x,4.35f,7.035f),new Vector3(.205f,.205f,.06f),Quaternion.identity,sphere);
                foreach(float y in new[]{2.16f,3.28f,4.87f}) Box(stone,x,y,7.025f,.21f,.21f,.06f,45);
                Box(wine,x,.25f,7.07f,.38f,.47f,.06f);
            }
            Bake(root,"HuaishiHall");
            Roof(jade,ridge,2.55f,2.8f,3.95f,1.14f,.48f);
            foreach(int sign in new[]{-1,1}){
                Box(jade,sign*4.45f,1.54f,.45f,.52f,.1f,16.4f);
                Box(jade,sign*3.05f,1.89f,2.8f,3.1f,.12f,.68f);
                Box(stone,sign*1.61f,.2f,2.8f,.36f,.4f,.61f);
                for(int j=0;j<30;j++) Box(stone,sign*1.48f,.043f,-7.9f+j*.53f,.14f,.086f,.51f);
                for(int j=0;j<4;j++){
                    float z=-6+j*3.6f;
                    Box(stone,sign*3.96f,.28f,z,.33f,.56f,.33f);
                    Box(gold,sign*3.96f,.73f,z,.24f,.34f,.24f);
                    Box(jade,sign*3.96f,.94f,z,.43f,.1f,.43f);
                }
            }
            for(int j=0;j<31;j++) Box(dark,0,.052f,-8+j*.53f,2.8f,.004f,.015f);
            Bake(root,"GardenStonework");
            var rng=new System.Random(28);
            for(int i=1;i<=4;i++){
                var t=root.Find("Tree_0"+i);
                t.Find("Crown").GetComponent<Renderer>().enabled=false;
                for(int j=0;j<6;j++){
                    float a=j*2.4f+i;
                    var p=t.localPosition+new Vector3(Mathf.Cos(a)*.63f,2.1f+(float)rng.NextDouble()*.97f,Mathf.Sin(a)*.64f);
                    Beam(tree,t.localPosition+Vector3.up*1.05f,p,.12f);
                    Add(j%3==0?light:green,p,new Vector3(1.58f,1.16f,1.55f),Quaternion.identity,sphere);
                }
            }
            Bake(root,"BanyanCanopy");
            PrefabUtility.SaveAsPrefabAsset(obj,path);
            AssetDatabase.SaveAssets();
            Debug.Log("CampusBake saved");
        }finally{PrefabUtility.UnloadPrefabContents(obj);}
    }
}
