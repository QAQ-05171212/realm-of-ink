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
        Transform trunk, arm, wrist, mask, flower, flash, shadow;
        readonly Transform[] legs = new Transform[4];
        float pulse;
        DragonMantle mantle;
        public void Build(Studio art)
        {
            if(guardian) trunk=art.Model(transform,"Spine",24,Vector3.up*1.35f);
            float r=guardian?2.54f:1.05f;
            shadow=art.Part(transform,"1D303F",0,.036f,0,r,.012f,r,32);
            flash=art.Circle(transform,Pale,r*.5f,.12f).transform;
            flash.localPosition=Vector3.up*.09f;
            if(guardian) Lion(art); else Student(art);
        }

        public void SetFirstPerson(bool active)
        {
            if (guardian || !trunk) return;
            trunk.gameObject.SetActive(!active);
            for (int i=0;i<2;i++) legs[i].gameObject.SetActive(!active);
        }

        void Student(Studio art)
        {
            trunk=art.Model(transform,"Spine",0,Vector3.up*1.025f);
            var head=art.Model(trunk,"Head",1,Vector3.up*.763f);
            head.localScale=Vector3.one*.788f;
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                legs[i]=art.Model(transform,"Hip",2+i,new Vector3(s*.137f,.855f,0));
                var shoulder=art.Model(trunk,"Shoulder",4+i,new Vector3(s*.29f,.44f,0));
                if(i==0) shoulder.localRotation=Quaternion.Euler(-16,0,-18);
                else arm=shoulder;
            }
            wrist=art.Model(arm,"Wrist",6,new Vector3(.04f,-.55f,.04f));
            mantle=new DragonMantle(art,trunk);
        }

        void Lion(Studio art)
        {
            mask=art.Model(trunk,"Skull",25,new Vector3(0,.53f,1));
            flower=art.Model(mask,"Kapok",26,Vector3.zero);
            for(int i=0;i<4;i++)
                legs[i]=art.Model(trunk,"Paw",27+i,new Vector3((i%2==0?-1:1)*.75f,-.3f,i<2?.59f:-1.18f));
        }

        public void Flash() { pulse=.17f; }

        public void Travel(Vector3 point, Vector3 direction, float seconds, float dt, float power=0)
        {
            transform.position=point;
            mantle.Pose(seconds,power);
            trunk.localPosition=Vector3.up*(1.025f+.46f*power);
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
            transform.localPosition=guardian?e.Boss:e.Body;
            if(!guardian) shadow.gameObject.SetActive(e.Altitude<.1f);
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
            float y=down?(guardian?.72f:.21f):(guardian?1.36f:1.025f)+Mathf.Abs(step)*.07f+.025f*Mathf.Sin(time*4);
            if(!guardian && !down) y+=.64f*Mathf.Sin(Mathf.PI*e.Descent/1.15f)+.34f*Mathf.Sin(Mathf.PI*e.Ascent/.46f);
            trunk.localPosition=Vector3.Lerp(trunk.localPosition,Vector3.up*y,blend);
            trunk.localRotation=Rotation.ShortArc(trunk.localRotation,pose,down?blend*.23f:blend);
        }
    }
}
