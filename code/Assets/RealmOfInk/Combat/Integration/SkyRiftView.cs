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
        readonly Transform root,tree,sun;
        readonly Transform[] birds=new Transform[9];
        readonly MaterialPropertyBlock light=new();

        public SkyRiftView(Studio studio, Transform player, Font font)
        {
            art=studio;
            root=Joint(player,"Falling stars");
            void Surface(Transform part,float kind)
            {
                var properties=new MaterialPropertyBlock();
                properties.SetFloat("_NightSurface",kind);
                part.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            }
            var school=art.Model(root,"Computer Science",11,new Vector3(0,0,18.8f));
            Surface(school,1);
            school.localScale=Vector3.one*.59f;
            if(font)
            {
                var sign=Joint(school,"School sign",0,17.96f,-4.65f).gameObject.AddComponent<TextMesh>();
                sign.font=font;
                sign.GetComponent<MeshRenderer>().sharedMaterial=font.material;
                sign.anchor=TextAnchor.MiddleCenter;
                sign.fontSize=80;
                sign.characterSize=.2f;
                sign.color=new Color(1,.92f,.7f);
                sign.text="中山大学  计算机学院";
            }
            var city=art.Model(root,"Guangzhou 2124",12,Vector3.zero);
            // Keep all towers inside the storm dome, even at the outer edge of the plaza.
            city.localScale=Vector3.one*.625f;
            Surface(city,2);
            Surface(art.Part(root,"111631",0,-.11f,0,60,.21f,60),3);
            Surface(art.Part(root,"070A24",0,8,0,99,90,99,48),4);
            for(int i=-12;i<=12;i++){
                art.Part(root,"304459",i,-.003f,0,.018f,.018f,31);
                art.Part(root,"304459",0,-.003f,i,28,.018f,.018f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                art.Part(root,s>0?"FF216C":Teal,s*3.68f,.021f,3,.074f,.03f,24);
                for(int j=0;j<20;j++)
                    art.Part(root,s>0?"FF216C":Teal,s*(4+j*.15f),.021f,j*.65f,.45f,.024f,.095f);
            }
            tree=art.Model(root,"Three tiers",13,Vector3.forward*8);
            tree.localScale=new Vector3(1,.675f,1);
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
            lightning=art.Circle(root,Teal,1,.076f,13);
            lightning.loop=false;
        }
        public void Render(SkyRift rift,float time,Vector3 travel)
        {
            if(!root.gameObject.activeSelf) return;
            root.rotation=Quaternion.identity;
            root.position=root.parent.position-travel;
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
                star.localPosition=new Vector3(Mathf.Sign(x)*(3.74f+.57f*Mathf.Abs(x)),1.16f+Mathf.Abs(x)*1.37f-rift.Age/rift.Window,6+Mathf.Cos(x));
                star.localScale=Vector3.one*.51f;
                star.localRotation=Quaternion.Euler(15,time*70,-x*9);
                shells[i].sharedMaterial=art.ColorOf(rift.Wave==3 ? Teal : rift.Wave==2 && i%3==0 ? Gold : Red);
            }
            lightning.enabled=rift.Flash>0 && !rift.Clear;
            if(lightning.enabled)
            {
                for(int i=0;i<13;i++)
                {
                    Vector3 p=Vector3.Lerp(travel+new Vector3(.36f,1.5f,0),stars[rift.Last].localPosition,i/12f);
                    if(i>0 && i<12) p+=new Vector3(Mathf.Sin(i*11+time*40),Mathf.Cos(i*7+time*46),0)*.21f;
                    lightning.SetPosition(i,p);
                }
            }
            burst.Show(Vector3.forward*4,rift.Clear ? rift.Flash : 0);
            if(rift.Clear && rift.Flash<=0) root.gameObject.SetActive(false);
        }
    }
}
