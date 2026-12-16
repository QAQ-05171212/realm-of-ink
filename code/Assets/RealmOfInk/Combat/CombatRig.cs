using UnityEngine;
using RealmOfInk.Shared;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat
{
    public sealed class CombatRig : MonoBehaviour, ILockTarget
    {
        public bool guardian;
        public bool IsAvailable { get; private set; }
        public Vector3 WorldPosition => transform.position + Vector3.up * (guardian ? 1.5f : 1);
        Transform trunk, arm, wrist, mask, flower, flash;
        readonly Transform[] legs = new Transform[4];
        float pulse;
        DragonMantle mantle;
        public void Build(Studio art)
        {
            trunk=Joint(transform,"Spine",0,guardian?1.36f:.94f);
            float r=guardian?2.54f:1.05f;
            art.Part(transform,"1D303F",0,.036f,0,r,.012f,r,32);
            flash=art.Circle(transform,Pale,r*.5f,.12f).transform;
            flash.localPosition=Vector3.up*.09f;
            if(guardian) Lion(art); else Student(art);
        }

        void Student(Studio art)
        {
            art.Part(trunk,Ink,0,-.16f,0,.83f,.57f,.56f,8,.55f);
            art.Part(trunk,Jade,0,.26f,0,.43f,.65f,.37f,8,1.5f);
            art.Part(trunk,Gold,0,.03f,0,.53f,.1f,.46f,8);
            art.Part(trunk,Pale,0,.49f,0,.8f,.19f,.5f,8,.73f);
            var head=Joint(trunk,"Head",0,.79f,0);
            mantle=new DragonMantle(art,trunk,head);
            art.Part(head,"F4B07D",0,0,0,.38f,.41f,.4f,8);
            art.Part(head,Ink,0,.11f,-.046f,.47f,.34f,.46f,8,.85f);
            art.Part(head,Ink,0,.32f,-.06f,.2f,.16f,.22f,7);
            art.Part(head,Red,0,.26f,-.06f,.23f,.08f,.24f,7);
            art.Part(head,Ink,0,-.1f,-.24f,.16f,.78f,.17f,6,1.35f,0,-22);
            art.Part(trunk,Red,0,.61f,0,.52f,.15f,.46f,8);
            art.Part(trunk,Red,-.29f,.2f,-.48f,.16f,1.08f,.05f,4,.52f,-29,20);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                legs[i]=Joint(transform,"Hip",side*.16f,.83f,0);
                art.Part(legs[i],Ink,0,-.36f,0,.19f,.77f,.21f,6,1.35f);
                art.Part(legs[i],Dark,0,-.74f,.06f,.22f,.16f,.34f);
                var shoulder=Joint(trunk,"Shoulder",side*.36f,.47f,0);
                art.Part(shoulder,Jade,0,-.24f,0,.34f,.56f,.32f,7,.69f);
                art.Part(shoulder,Gold,0,-.51f,0,.35f,.08f,.33f,7);
                if(i==0) shoulder.localRotation=Quaternion.Euler(-21,0,-21);
                else arm=shoulder;
            }
            wrist=Joint(arm,"Wrist",0,-.58f,0);
            art.Part(wrist,Dark,0,0,.38f,.085f,1.64f,.085f,8,1,0,90);
            art.Part(wrist,Gold,0,0,1.1f,.15f,.23f,.15f,8,1,0,90);
            art.Part(wrist,Pale,0,0,1.46f,.23f,.54f,.23f,8,.04f,0,90);
        }

        void Lion(Studio art)
        {
            art.Part(trunk,Stone,0,0,-.25f,2.28f,1.75f,2.62f,8,.8f);
            mask=Joint(trunk,"Skull",0,.6f,1);
            art.Part(mask,Ink,0,0,0,2,1.76f,1.43f,8,.91f);
            art.Part(mask,"AD8061",0,-.32f,.65f,1.21f,.72f,.79f,7,.86f);
            art.Part(mask,Ink,0,-.12f,1,.58f,.26f,.23f,6,1.34f);
            flower=Joint(mask,"Kapok");
            for(int i=0;i<14;i++)
            {
                var petal=Joint(flower,"Petal");
                petal.localRotation=Quaternion.Euler(0,0,i*360f/14);
                art.Part(petal,i%2==0?Red:"9A2521",0,1.03f,-.14f,.88f,1.3f,.65f,6,.12f,0,-20);
                art.Part(petal,Gold,0,1.03f,.22f,.16f,.59f,.14f,5,.12f);
            }
            art.Part(mask,Gold,0,.55f,.74f,.32f,.32f,.13f,4,1,45);
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;
                legs[i]=Joint(trunk,"Paw",side*.79f,-.27f,i<2?.55f:-1.08f);
                art.Part(legs[i],Stone,0,-.35f,0,.7f,1.3f,.72f,7,1.19f);
                art.Part(legs[i],Gold,0,-.63f,0,.83f,.16f,.88f,7);
                art.Part(legs[i],Ink,0,-.88f,.13f,.86f,.38f,1.17f,7,.8f);
                if(i>=2) continue;
                art.Part(mask,Pale,side*.51f,.96f,-.03f,.46f,1.25f,.42f,6,.01f,-side*24,-9);
                art.Part(mask,Gold,side*.46f,.15f,.78f,.59f,.17f,.21f,4,1,side*23);
                art.Part(mask,Teal,side*.46f,.005f,.77f,.33f,.12f,.15f,6,1,side*19);
                art.Part(mask,Pale,side*.42f,-.67f,.91f,.04f,.49f,.12f,5,4);
            }
        }

        public void Flash() { pulse=.17f; }

        public void Travel(Vector3 point, Vector3 direction, float seconds, float dt, float power=0)
        {
            transform.position=point;
            mantle.Pose(seconds,power);
            trunk.localPosition=Vector3.up*(.94f+.46f*power);
            trunk.localRotation=Quaternion.Euler(-power*12,0,0);
            bool moving=direction.sqrMagnitude>.000001f;
            if(moving) transform.rotation=Rotation.ShortArc(transform.rotation,
                Quaternion.LookRotation(direction),1-Mathf.Exp(-18*dt));
            float stride=moving?Mathf.Sin(seconds*12):0;
            legs[0].localRotation=Quaternion.Euler(34*stride,0,0);
            legs[1].localRotation=Quaternion.Euler(-34*stride,0,0);
            arm.localRotation=Quaternion.Euler(stride*25-80*power,0,14+40*power);
            wrist.localRotation=Quaternion.Euler(-36,15,0);
            flash.gameObject.SetActive(false);
        }

        public void Animate(Encounter e,float dt)
        {
            IsAvailable=!e.Finished;
            transform.localPosition=guardian?e.Boss:e.Player;
            Vector3 dir=guardian?(e.Player-e.Boss).normalized:e.Facing;
            float blend=1-Mathf.Exp(-22*dt);
            transform.localRotation=Rotation.ShortArc(transform.localRotation,Quaternion.LookRotation(dir),blend);
            pulse-=dt;
            flash.gameObject.SetActive(pulse>0);
            float time=guardian?e.Clock:e.Motion;
            bool walking=guardian?e.State==Beast.Pursue:e.Action==Move.Run;
            float step=walking?Mathf.Sin(time*13):0;
            for(int i=0;i<legs.Length;i++)
                if(legs[i]) legs[i].localRotation=Rotation.ShortArc(legs[i].localRotation,
                    Quaternion.Euler(step*(i==0||i==3?32:-32),0,0),blend);
            Quaternion pose=Quaternion.identity;
            if(guardian)
            {
                float tilt=e.State switch
                {
                    Beast.Warn => -24 * Mathf.Clamp01(time/e.Warning),
                    Beast.Strike => 24,
                    Beast.Stagger => 31,
                    Beast.Transform => -28,
                    _ => step*3
                };
                mask.localRotation=Rotation.ShortArc(mask.localRotation,Quaternion.Euler(tilt,0,0),blend);
                flower.localScale=Vector3.one*(e.Second?1.21f:.92f);
                if(e.Second) flower.Rotate(0,0,dt*32);
                pose=Quaternion.Euler(tilt*.38f,0,0);
                if(e.State==Beast.Dead) pose=Quaternion.Euler(0,0,93);
            }
            else
            {
                float power=Mathf.Clamp01(Mathf.Max(e.Ascent,e.Descent)*4);
                mantle.Pose(Time.time,power);
                Quaternion shoulder=Quaternion.Euler(step*31-65*power,0,16+power*55);
                Quaternion hand=Quaternion.Euler(-32,14,0);
                if(e.Swing)
                {
                    float u=time/e.Duration;
                    shoulder=Rotation.Key(new Vector3(-18,0,62),new Vector3(-48,0,21),new Vector3(-12,0,10),u,.44f);
                    hand=Rotation.Key(new Vector3(-44,67,0),new Vector3(33,-18,0),new Vector3(15,-93,0),u,.43f);
                    pose=Rotation.Key(new Vector3(0,48,0),new Vector3(17,-12,0),new Vector3(0,-33,0),u,.44f);
                }
                if(e.Action==Move.Charge) shoulder=Quaternion.Euler(-74,0,110);
                if(e.Action==Move.Dodge) pose=Quaternion.Euler(61,0,14);
                if(e.Action==Move.Hurt) pose=Quaternion.Euler(-34,0,0);
                if(e.Action==Move.Dead) pose=Quaternion.Euler(-88,0,0);
                arm.localRotation=Rotation.ShortArc(arm.localRotation,shoulder,blend);
                wrist.localRotation=Rotation.ShortArc(wrist.localRotation,hand,blend);
            }
            bool down=guardian?e.State==Beast.Dead:e.Action==Move.Dead;
            float y=down?(guardian?.72f:.21f):(guardian?1.36f:.94f)+Mathf.Abs(step)*.07f+.025f*Mathf.Sin(time*4);
            if(!guardian && !down) y+=.64f*Mathf.Sin(Mathf.PI*e.Descent/1.15f)+.34f*Mathf.Sin(Mathf.PI*e.Ascent/.46f);
            trunk.localPosition=Vector3.Lerp(trunk.localPosition,Vector3.up*y,blend);
            trunk.localRotation=Rotation.ShortArc(trunk.localRotation,pose,down?blend*.23f:blend);
        }
    }
}
