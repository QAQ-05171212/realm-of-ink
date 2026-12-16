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
        readonly Transform root;

        public SkyRiftView(Studio studio, Transform player)
        {
            art=studio;
            root=Joint(player,"Falling stars");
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
        public void Render(SkyRift rift,float time)
        {
            root.rotation=Quaternion.identity;
            for(int i=0;i<stars.Length;i++)
            {
                var star=stars[i];
                star.gameObject.SetActive(!rift.Clear && i>=rift.Broken);
                float x=i-2.5f;
                star.localPosition=new Vector3(x*1.7f,3.1f+Mathf.Sin(time*2+i)*.28f-rift.Age/rift.Window*2.5f,6+Mathf.Cos(x));
                star.localRotation=Quaternion.Euler(15,time*70,-x*9);
                shells[i].sharedMaterial=art.ColorOf(rift.Wave==3 ? Teal : rift.Wave==2 && i%3==0 ? Gold : Red);
            }
            lightning.enabled=rift.Flash>0 && !rift.Clear;
            if(lightning.enabled)
            {
                for(int i=0;i<13;i++)
                {
                    Vector3 p=Vector3.Lerp(new Vector3(.36f,1.5f,0),stars[rift.Last].localPosition,i/12f);
                    if(i>0 && i<12) p+=new Vector3(Mathf.Sin(i*11+time*40),Mathf.Cos(i*7+time*46),0)*.21f;
                    lightning.SetPosition(i,p);
                }
            }
            burst.Show(Vector3.forward*4,rift.Clear ? rift.Flash : 0);
            if(rift.Clear && rift.Flash<=0) root.gameObject.SetActive(false);
        }
    }
}
