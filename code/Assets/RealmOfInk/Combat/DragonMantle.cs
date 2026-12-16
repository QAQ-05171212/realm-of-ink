using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat
{
    // Wings are articulated independently of the attack arm and the leg IK reference points.
    sealed class DragonMantle
    {
        readonly Transform[] wings = new Transform[2];
        readonly Transform halo;
        readonly Transform[] ribbons = new Transform[2];
        public DragonMantle(Studio art, Transform trunk, Transform head)
        {
            halo = Joint(trunk, "Solar seal", 0, .5f, -.38f);
            art.Circle(halo, Gold, .49f, .017f).transform.localRotation = Quaternion.Euler(90,0,0);
            art.Circle(halo, Teal, .43f, .009f).transform.localRotation = Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++)
            {
                var spoke=Joint(halo,"Sun ray");
                spoke.localRotation=Quaternion.Euler(0,0,i*30);
                art.Part(spoke, i%3==0 ? Pale : Gold,0,.5f,0,.048f,i%3==0?.21f:.08f,.04f,4,.03f);
            }
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                art.Part(head,Gold,side*.18f,.25f,-.04f,.095f,.46f,.1f,7,.04f,-side*34,-24);
                art.Part(head,Pale,side*.21f,.33f,-.08f,.055f,.24f,.055f,6,.02f,-side*7);
                art.Part(head,Ink,side*.09f,.018f,.211f,.15f,.055f,.024f,4,.8f,side*15);
                art.Part(head,Teal,side*.09f,.021f,.225f,.09f,.018f,.012f,4,1,side*15);
                art.Part(trunk,Gold,side*.32f,.47f,0,.44f,.14f,.52f,8,.44f,side*18);
                for(int row=0;row<3;row++)
                    art.Part(trunk,row==0?Gold:Ink,side*.135f,.31f-row*.11f,.202f,.31f,.102f,.08f,6,.83f,side*23);
                var wing=wings[i]=Joint(trunk,"Cloud wing",side*.17f,.39f,-.31f);
                for(int j=0;j<10;j++)
                {
                    float length=1.62f-.093f*j;
                    var quill=Joint(wing,"Jade plume",side*.035f*j,.019f*j,-.025f*j);
                    quill.localRotation=Quaternion.Euler(-17,0,-side*(48+8*j));
                    art.Part(quill,j%3==0?Jade:Ink,0,length*.5f,0,.225f,length,.09f,6,.025f);
                    art.Part(quill,j%3==0?Teal:Gold,0,length*.47f,-.044f,.038f,length*.94f,.025f,5,.01f);
                    art.Part(quill,Gold,0,length*.88f,0,.072f,length*.27f,.048f,5,.02f);
                }
                ribbons[i]=Joint(trunk,"Kapok silk",side*.19f,.08f,-.26f);
                art.Part(ribbons[i],Red,0,-.55f,0,.16f,1.1f,.035f,4,.44f);
                art.Part(ribbons[i],Gold,0,-1.04f,0,.16f,.048f,.04f);
            }
            art.Part(head,Gold,0,.136f,.196f,.09f,.16f,.045f,4,.02f,180);
            art.Part(trunk,Teal,0,.32f,.254f,.102f,.18f,.072f,5,.04f,180);
        }

        public void Pose(float time,float power)
        {
            halo.localRotation=Quaternion.Euler(0,0,time*15+power*65);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                wings[i].localRotation=Quaternion.Euler(0,side*(32+Mathf.Sin(time*3)*7-28*power),side*(power*26-9));
                wings[i].localScale=Vector3.one*(.72f+power*.44f);
                ribbons[i].localRotation=Quaternion.Euler(28+power*30+Mathf.Sin(time*5+i)*9,0,side*19);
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
