using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    sealed class Echoes
    {
        readonly Dictionary<string,AudioClip> clips=new();
        readonly AudioSource[] voices=new AudioSource[18];
        readonly AudioSource rain;
        int cursor,steps,bursts;
        float distance,nextStep,nextThunder,nextHit;
        bool mute;
        public Echoes(GameObject owner)
        {
            foreach(var clip in Resources.LoadAll<AudioClip>("Echo")) clips[clip.name]=clip;
            if(clips.Count!=15) throw new System.InvalidOperationException("Incomplete sound library");
            for(int i=0;i<voices.Length;i++) voices[i]=Source(owner);
            rain=Source(owner);
            rain.loop=true;
            rain.clip=clips["Rain"];
            rain.volume=.14f;
            rain.Play();
        }

        static AudioSource Source(GameObject owner)
        {
            var s=owner.AddComponent<AudioSource>();
            s.playOnAwake=false;
            s.spatialBlend=0;
            return s;
        }

        public void Tick(bool storm)
        {
            if(Input.GetKeyDown(KeyCode.M))
            {
                mute=!mute;
                rain.mute=mute;
                foreach(var v in voices) v.mute=mute;
            }
            rain.volume=Mathf.MoveTowards(rain.volume,storm?.14f:.06f,Time.deltaTime*.36f);
        }

        public void Play(string name,float gain=.45f,float pan=0)
        {
            var s=voices[cursor++%voices.Length];
            s.Stop();
            s.clip=clips[name];
            s.panStereo=Mathf.Clamp(pan,-.84f,.84f);
            s.volume=gain;
            s.Play();
        }

        public void Boom(float pan,bool heavy)
        {
            if(Time.time<nextHit) return;
            nextHit=Time.time+.22f;
            if(!heavy && Time.time>=nextThunder)
            {
                nextThunder=Time.time+.85f;
                Play("Rupture",.41f,pan);
                return;
            }
            int n=bursts++%4;
            Play(n==3?"Burst":"Crack"+n,heavy?.48f:.29f,pan);
        }

        public void Walk(float meters,bool stone)
        {
            if(meters>1 || meters<=0) return;
            distance+=meters;
            if(distance<.98f || Time.time<nextStep) return;
            distance=0;
            nextStep=Time.time+.226f;
            Play(stone?"Stone":"Wood"+(steps%3),stone?.36f:.24f,steps%2==0?-.17f:.17f);
            steps++;
        }
    }
}
