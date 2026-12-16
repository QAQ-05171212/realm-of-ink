using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    sealed class SkyRiftView
    {
        readonly Transform[] stars=new Transform[SkyRift.Count];
        readonly MeshRenderer[] shells=new MeshRenderer[SkyRift.Count];
        readonly DragonBurst burst;
        readonly LineRenderer lightning;
        readonly Studio art;
        readonly Transform root,tree,sun,crow,dial;
        public readonly StormView Storm;
        public Vector3 LocalDirection(Camera camera)=>root.InverseTransformDirection(camera.transform.forward);
        public Vector3 Eye(Camera camera)=>root.InverseTransformPoint(camera.transform.position);
        readonly StarShower shower;
        public readonly RainMirror Mirror;
        int progress;
        readonly Transform[] birds=new Transform[9];
        readonly MaterialPropertyBlock light=new();

        public SkyRiftView(Studio studio, Transform player, Echoes audio)
        {
            art=studio;
            root=Joint(player,"Falling stars");
            void Surface(Transform part,float kind)
            {
                var properties=new MaterialPropertyBlock();
                properties.SetFloat("_NightSurface",kind);
                string tile=kind==1?"brick_wall_001":kind==3?"stone_tiles_03":kind==5?"bark_brown_02":null;
                if(tile!=null)
                {
                    string prefix="Monsoon/"+tile;
                    properties.SetTexture("_Albedo",Resources.Load<Texture2D>(prefix+"_Diffuse"));
                    properties.SetTexture("_Relief",Resources.Load<Texture2D>(prefix+"_nor_gl"));
                    if(kind!=5) properties.SetTexture("_Occlusion",Resources.Load<Texture2D>(prefix+"_arm"));
                }
                part.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            }
            var school=art.Model(root,"Computer Science",11,new Vector3(0,0,18.8f));
            Surface(school,1);
            school.localScale=Vector3.one*.59f;
            var sign=art.Part(school,"FFFFFF",0,17.98f,-4.72f,12.6f,2.14f,.018f);
            sign.name="School mark";
            var badge=new MaterialPropertyBlock();
            badge.SetFloat("_NightSurface",7);
            badge.SetTexture("_Albedo",Resources.Load<Texture2D>("SchoolMark"));
            sign.GetComponent<MeshRenderer>().SetPropertyBlock(badge);
            var city=art.Model(root,"Guangzhou 2124",12,Vector3.zero);
            // Keep all towers inside the storm dome, even at the outer edge of the plaza.
            city.localScale=Vector3.one*.90f;
            city.localPosition=new Vector3(-16,0,0);
            Surface(city,2);
            var floor=art.Part(root,"111631",-1,-.11f,0,45,.21f,60);
            floor.name="Rain tiles";
            Surface(floor,3);
            Mirror=new RainMirror(floor);
            Surface(art.Part(root,"070A24",-20,8,0,170,110,170,48),4);
            for(int s=-1;s<=1;s+=2)
            {
                art.Part(root,s>0?"FF216C":Teal,s*3.68f,.008f,3,.028f,.012f,24);
                for(int i=0;i<4;i++)
                {
                    var kapok=art.Model(root,"Kapok",34,new Vector3(s*(i==0?7.36f:7.82f),0,2.37f+5.39f*i));
                    kapok.localScale=Vector3.one*(i==0?1.24f:.86f);
                    kapok.localRotation=Quaternion.Euler(0,83*i+34*s,0);
                    Surface(kapok,5);
                    art.Model(root,"Ferns",35,new Vector3(s*5.55f,0,1+5.56f*i));
                }
                for(int i=0;i<6;i++)
                {
                    var lamp=art.Model(root,"Silk lantern",36,new Vector3(s*(5.8f+.87f*Mathf.Sin(i*3.7f)),3.66f+1.1f*Mathf.Sin(i*2.5f+s),3.7f+i*1.84f));
                    lamp.localScale=Vector3.one*(.51f+.14f*(i%4));
                }
            }
            crow=art.Model(root,"Golden crow",37,new Vector3(0,2.96f,6.43f));
            crow.localScale=Vector3.one*.79f;
            Surface(crow,6);
            dial=art.Model(root,"Solar meridian",38,new Vector3(0,2.88f,6.76f));
            dial.localScale=Vector3.one*.84f;
            art.Model(root,"Bronze lotus",39,Vector3.forward*9.92f);
            tree=art.Model(root,"Three tiers",13,Vector3.forward*9.92f);
            tree.localScale=new Vector3(1,.762f,1);
            shower=new StarShower(art,root);
            Storm=new StormView(art,root,shower,audio);
            for(int i=0;i<9;i++)
            {
                int level=i/3;
                float a=i*Mathf.PI*2/3-.45f+level*.49f,r=(3.6f-level*.59f)*.86f;
                birds[i]=art.Model(tree,"Sunbird",14+i,new Vector3(r*Mathf.Cos(a),2.81f+level*1.81f,r*Mathf.Sin(a)));
                birds[i].localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            }
            sun=art.Model(tree,"Tenth sun",23,Vector3.up*7.58f);
            burst=new DragonBurst(art,root);
            for(int i=0;i<stars.Length;i++)
            {
                var star=stars[i]=Joint(root,"Meteor");
                shells[i]=art.Part(star,Red,0,0,0,.67f,1.3f,.67f,6,.09f,180).GetComponent<MeshRenderer>();
                art.Part(star,Pale,0,.65f,0,.42f,1.6f,.42f,5,.02f);
                art.Circle(star,Gold,.55f,.036f).transform.localRotation=Quaternion.Euler(35,0,25);
            }
            lightning=art.Circle(root,Teal,1,.012f,13);
            lightning.loop=false;
        }
        public void Travel(float dt,SkyRift rift,StormPack pack)=>Storm.Travel(dt,rift,pack,crow,stars);

        public void Render(SkyRift rift,float time,Vector3 travel,Camera camera,StormPack pack,float transit,Vector3 plaza,bool active)
        {
            if(!root.gameObject.activeSelf) return;
            root.SetPositionAndRotation(plaza,Quaternion.Euler(0,90,0));
            Shader.SetGlobalVector("_CampusBase",new Vector4(plaza.x,plaza.y,plaza.z,1));
            Storm.Tick(pack,travel,transit,Time.deltaTime,camera);
            tree.gameObject.SetActive(pack==null);
            crow.gameObject.SetActive(pack==null);
            dial.gameObject.SetActive(pack==null);
            float rise=rift.Clear?4*(1-rift.Flash/1.15f):0;
            crow.localPosition=new Vector3(0,2.96f+rise+.08f*Mathf.Sin(2.3f*time),6.43f);
            Shader.SetGlobalVector("_KangyuanSolarOrigin",crow.position);
            dial.localRotation=Quaternion.Euler(0,0,-11*time);
            int hits=(rift.Wave-1)*SkyRift.Count+rift.Broken;
            if(hits<progress) progress=hits;
            while(progress<hits)
            {
                int index=progress++%SkyRift.Count;
                shower.Emit(index,stars[index].localPosition);
            }
            tree.localRotation=Quaternion.Euler(0,time*6,0);
            sun.rotation=Quaternion.Euler(0,0,time*20);
            sun.localScale=Vector3.one*(rift.Clear?1.5f:.7f);
            for(int i=0;i<birds.Length;i++){
                bool lit=i<3*(rift.Wave-1);
                light.SetFloat("_Resonance",lit?1:0);
                birds[i].GetComponent<MeshRenderer>().SetPropertyBlock(light);
            }
            for(int i=0;i<stars.Length;i++)
            {
                var star=stars[i];
                star.gameObject.SetActive(!rift.Clear && i>=rift.Broken);
                float x=i-2.5f;
                star.localPosition=new Vector3(Mathf.Sign(x)*(2.71f+.74f*Mathf.Abs(x)),1.16f+Mathf.Abs(x)*1.27f-rift.Age/rift.Window,6.9f+.48f*Mathf.Cos(x));
                star.localScale=Vector3.one*.51f;
                star.localRotation=Quaternion.Euler(15,time*70,-x*9);
                shells[i].sharedMaterial=art.ColorOf(rift.Wave==3 ? Teal : rift.Wave==2 && i%3==0 ? Gold : Red);
            }
            lightning.enabled=rift.Flash>0 && !rift.Clear && !Storm.DrawnHit;
            if(lightning.enabled)
            {
                for(int i=0;i<13;i++)
                {
                    Vector3 p=Vector3.Lerp(travel+new Vector3(.36f,1.5f,.68f),stars[rift.Last].localPosition,i/12f);
                    if(i>0 && i<12) p+=new Vector3(Mathf.Sin(i*11+time*40),Mathf.Cos(i*7+time*46),0)*.21f;
                    lightning.SetPosition(i,p);
                }
            }
            var summoningPoint=new Vector3(0,1.5f,8.6f);
            burst.Show(summoningPoint,rift.Clear && Vector3.Distance(Eye(camera),summoningPoint)>4 ? rift.Flash : 0);
            if(active || travel.x>-26) Mirror.Draw(camera,shower.Step(Time.deltaTime));
            else Mirror.Dispose();
        }
    }
}
