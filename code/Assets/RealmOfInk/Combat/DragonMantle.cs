using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat
{
    // Wings are articulated independently of the attack arm and the leg IK reference points.
    sealed class DragonMantle
    {
        readonly Transform[] wings = new Transform[2];
        readonly Transform halo;
        readonly Transform cape;
        public DragonMantle(Studio art, Transform trunk)
        {
            cape=art.Model(trunk,"Silk",7,new Vector3(0,.53f,-.245f));
            halo=art.Model(trunk,"Solar seal",8,new Vector3(0,.42f,-.53f));
            for(int i=0;i<2;i++)
                wings[i]=art.Model(trunk,"Cloud wing",9+i,new Vector3((2*i-1)*.185f,.33f,-.31f));
        }

        public void Pose(float time,float power)
        {
            cape.localRotation=Quaternion.Euler(9+power*32+Mathf.Sin(time*3)*4,0,0);
            halo.localRotation=Quaternion.Euler(0,0,time*15+power*65);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                wings[i].localRotation=Quaternion.Euler(0,side*(32+Mathf.Sin(time*3)*7-28*power),side*(power*26-9));
                wings[i].localScale=Vector3.one*(.72f+power*.44f);

            }
        }
    }

    // One pooled spiral and a ring of descending rays for the courtyard and the fight.
    public sealed class DragonBurst
    {
        readonly Transform root, ring, crown;
        readonly LineRenderer[] coils=new LineRenderer[3];
        readonly Transform[] scales=new Transform[20];
        public DragonBurst(Studio art,Transform parent)
        {
            root=Joint(parent,"Yinglong");
            ring=Joint(root,"Sky seal");
            art.Circle(ring,Gold,1,.055f);
            art.Circle(ring,Teal,.87f,.04f);
            for(int i=0;i<12;i++)
            {
                var beam=Joint(ring,"Bolt");
                beam.localRotation=Quaternion.Euler(0,i*30,0);
                art.Part(beam,i%2==0?Pale:Teal,0,.8f,.95f,.025f,1.6f,.035f,5,.01f);
            }
            for(int i=0;i<3;i++)
            {
                var line=coils[i]=art.Circle(root,i==0?Jade:i==1?Gold:Teal,1,i==0?.31f:.057f,64);
                line.loop=false;
                line.startWidth=i==0?.035f:.01f;
                line.endWidth=i==0?.45f:.06f;
                line.widthMultiplier=1;
            }
            for(int i=0;i<scales.Length;i++)
                scales[i]=art.Part(root,Gold,0,0,0,.16f,.46f,.17f,6,.01f);
            crown=Joint(root,"Dragon head");
            art.Part(crown,Jade,0,0,.11f,.67f,.56f,1.1f,8,.77f);
            for(int side=-1;side<=1;side+=2)
            {
                art.Part(crown,Gold,side*.29f,.36f,-.22f,.17f,.94f,.14f,6,.01f,-side*23,-37);
                art.Part(crown,Pale,side*.25f,.15f,.47f,.14f,.14f,.32f);
            }
            root.gameObject.SetActive(false);
        }
        static Vector3 Orbit(float u,float t)
        {
            float a=u*9+t*10, r=1.25f+u*.91f;
            return new Vector3(Mathf.Sin(a)*r, .4f+u*2.5f+Mathf.Sin(a*2)*.33f, Mathf.Cos(a)*r);
        }
        public void Show(Vector3 center,float remaining)
        {
            root.gameObject.SetActive(remaining>0);
            if(remaining<=0) return;
            root.localPosition=center;
            float t=1-remaining/1.15f;
            root.localScale=Vector3.one*Mathf.Clamp01(remaining*4);
            ring.localPosition=Vector3.up*.19f;
            ring.localScale=new Vector3(1+3*t,1,1+3*t);
            ring.localRotation=Quaternion.Euler(0,t*180,0);
            for(int j=0;j<64;j++)
            {
                var p=Orbit(j/63f,t);
                for(int i=0;i<3;i++) coils[i].SetPosition(j,p+Vector3.up*(i==0?0:i==1?.19f:-.16f)*j/63f);
                if(j%3==0 && j<60) scales[j/3].localPosition=p+Vector3.up*.18f;
            }
            crown.localPosition=Orbit(1,t);
            crown.localRotation=Quaternion.LookRotation(crown.localPosition-Orbit(.99f,t));
        }
    }
}
