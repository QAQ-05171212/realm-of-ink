using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    sealed class StormView
    {
        readonly Transform root, effects;
        StarShower arenaDebris;
        Vector3 lastBoss;
        readonly Transform[] bodies=new Transform[5], markers=new Transform[5], bars=new Transform[5];
        readonly Transform[] wings=new Transform[2];
        readonly Transform guard,portal;
        readonly FaultTower[] towers=new FaultTower[2];
        readonly StormArc[] arcs=new StormArc[5];
        readonly StarShower shower;
        readonly Echoes sound;
        readonly InkRelief[] waves=new InkRelief[8];
        readonly Material waveMaterial=new Material(Resources.Load<Shader>("InkWave"));
        readonly Vector3[] last=new Vector3[StormPack.Count];
        StormPack tracked;
        int cursor;
        const int Crow=5, Meteor=6, Tower=12, School=28;
        public int Impacts { get; private set; }
        public bool DrawnHit { get; set; }
        public int LastTarget { get; private set; }=-1;
        readonly Material fire=new Material(Resources.Load<Shader>("Cinder"));
        float flash;
        Vector3 blast;
        int hits;
        public int Damage=>towers[0].Broken+towers[1].Broken;
        public int Triangles { get; private set; }

        public StormView(Studio art,Transform parent,StarShower debris,Echoes audio)
        {
            root=parent;shower=debris;sound=audio;
            effects=Joint(root,"Wave effects");
            for(int i=0;i<waves.Length;i++) waves[i]=new InkRelief(waveMaterial,effects);
            for(int i=0;i<2;i++) towers[i]=new FaultTower(art,parent,2*i-1);
            for(int i=0;i<5;i++)
            {
                arcs[i]=new StormArc(art,effects,fire);
                var body=bodies[i]=Joint(root,i==2?"Yinglong":i%2==0?"Wenyao":"Solar echo");
                if(i==2)
                {
                    var spine=Joint(body,"Dragon spine",-1.65f,-3.35f,2.2f);
                    spine.localScale=Vector3.one*.64f;
                    art.Model(spine,"Scales",40,Vector3.zero);
                    var head=art.Model(spine,"Crowned head",41,new Vector3(3,5,-3));
                    head.localRotation=Quaternion.LookRotation(new Vector3(-3,1.7f,-5));
                    for(int w=0;w<2;w++)
                        wings[w]=art.Model(spine,"Wing",42+w,new Vector3(1,4.6f,4.8f));
                    art.Model(spine,"Claws",44,Vector3.zero);
                }
                else
                {
                    var model=art.Model(body,"Avatar",i%2==0?45:37,Vector3.zero);
                    model.localScale=Vector3.one*(i%2==0?1.06f:.44f);
                    if(i%2==0) model.localRotation=Quaternion.Euler(0,180,0);
                    else
                    {
                        var color=new MaterialPropertyBlock();
                        color.SetFloat("_NightSurface",6);
                        model.GetComponent<MeshRenderer>().SetPropertyBlock(color);
                    }
                }
                var at=Joint(body,"Health",0,i==2?1.52f:1.02f,0);
                art.Part(at,Ink,0,0,0,1.28f,.085f,.06f);
                bars[i]=art.Part(at,i==2?"FF3164":Gold,0,0,-.045f,1.24f,.056f,.025f);
                body.gameObject.SetActive(false);
                markers[i]=art.Circle(root,"FF2156",1,.07f).transform;
                markers[i].gameObject.SetActive(false);
            }
            guard=art.Circle(root,Teal,1.36f,.08f).transform;
            guard.gameObject.SetActive(false);
            portal=Joint(root,"Avenue arch",-9,2.5f,0);
            for(int i=2;i<16;i++)
            {
                float z=3.25f*i;
                for(int side=-1;side<=1;side+=2)
                {
                    float lane=side*(i<7?3.08f:4.65f);
                    var post=Joint(root,"Signal beacon",-z,0,lane);
                    art.Part(post,Ink,0,.52f,0,.21f,1.04f,.21f,6);
                    art.Part(post,side<0?Teal:"FF347E",0,.74f,0,.23f,.46f,.23f,6);
                    art.Part(post,Gold,0,1.03f,0,.26f,.045f,.26f,6);
                    if(i==6 || i==8 || i==15)
                    {
                        var arch=art.Circle(post,side<0?Teal:Gold,.49f,.021f);
                        arch.transform.localPosition=Vector3.up*1.83f;
                        arch.transform.localRotation=Quaternion.Euler(0,0,90);
                        art.Part(post,Teal,0,1.83f,0,.18f,.42f,.18f,6,.09f);
                    }
                    if(i<7) art.Part(post,side<0?Teal:"FF347E",-1.62f,.019f,0,3.15f,.02f,.026f);
                }
            }
            for(int i=0;i<4;i++)
                art.Circle(portal,i%2==0?Teal:Gold,1.75f+.16f*i,.038f).transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<48;i++)
            {
                float a=Mathf.PI*i/24;
                art.Part(portal,i%2==0?Teal:Gold,2.38f*Mathf.Cos(a),2.38f*Mathf.Sin(a),0,.04f,i%4==0?.52f:.14f,.04f,4,1,a*Mathf.Rad2Deg-90);
            }
            portal.gameObject.SetActive(false);
        }

        public void Draw(SigilReader reader,Camera view)
        {
            for(int i=0;i<waves.Length && waves[cursor].Active;i++) cursor=(cursor+1)%waves.Length;
            var wave=waves[cursor];
            cursor=(cursor+1)%waves.Length;
            var eye=effects.InverseTransformPoint(view.transform.position);
            var facing=Quaternion.Inverse(effects.rotation)*view.transform.rotation;
            wave.Launch(reader,eye,facing);
            Triangles=wave.Triangles;
            sound.Play("Ink",.4f);
        }

        public void ResetWaves()
        {
            foreach(var wave in waves) wave.Stop();
            tracked=null;
        }

        public void Travel(float dt,SkyRift rift,StormPack pack,Transform crow,Transform[] stars)
        {
            if(pack!=tracked)
            {
                tracked=pack;
                if(pack!=null) pack.Position.CopyTo(last,0);
            }
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                if(pack==null && !rift.Clear)
                {
                    wave.Check(Crow,new Bounds(crow.localPosition,new Vector3(2.76f,2.48f,1.1f)));
                    for(int k=rift.Broken;k<stars.Length;k++)
                        wave.Check(Meteor+k,new Bounds(stars[k].localPosition,Vector3.one*.73f));
                }
                if(pack!=null && !pack.Failed)
                    for(int i=0;i<StormPack.Count;i++)
                        if(pack.Health[i]>0)
                            wave.Check(i,new Bounds(last[i],i==2?new Vector3(3.3f,3.2f,2.4f):Vector3.one*1.57f),
                                       pack.Position[i]-last[i]);
                for(int i=0;i<towers.Length;i++) towers[i].Check(wave,Tower+8*i);
                wave.Check(School,new Bounds(new Vector3(0,5.31f,21.16f),new Vector3(23.6f,10.62f,6.97f)));
                for(int side=-1;side<=1;side+=2)
                    wave.Check(School,new Bounds(new Vector3(side*9.38f,5.9f,17.92f),new Vector3(3.9f,11.8f,2.55f)));
                wave.FinishStep();
                int hit=wave.Target;
                if(hit<0) continue;
                LastTarget=hit;
                Impacts++;
                if(hit>=Tower && hit<School) towers[(hit-Tower)/8].BreakFloor((hit-Tower)%8);
                if(hit<Crow)
                {
                    pack.Cast(hit,false,false,wave.Lines,wave.Closed);
                    if(wave.Closed) sound.Play("Veil",.19f);
                }
                if(!rift.Clear && hit<School)
                {
                    DrawnHit=true;
                    rift.ClearDrawnWave();
                    if(rift.Clear) Debug.Log("Journey awakening complete");
                }
                Detonate(wave.Contact,true);
            }
            if(pack!=null) pack.Position.CopyTo(last,0);
        }

        public void EnterArena(Studio art,Transform arena,Vector3 boss)
        {
            ResetWaves();
            effects.SetParent(arena,false);
            if(arenaDebris==null) arenaDebris=new StarShower(art,effects);
            lastBoss=boss;
        }

        public void ArenaStep(Encounter fight,float dt)
        {
            foreach(var arc in arcs) arc.Tick(dt);
            arenaDebris.Step(dt);
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                wave.Check(0,new Bounds(lastBoss+Vector3.up*1.35f,new Vector3(2.75f,2.7f,2.6f)),fight.Boss-lastBoss);
                wave.FinishStep();
                if(wave.Target<0 || fight.Finished) continue;
                fight.InkImpact(wave.Closed);
                arcs[hits%5].Fire(wave.Contact,true);
                arenaDebris.Emit(hits++%6,wave.Contact);
                sound.Boom(0,true);
            }
            lastBoss=fight.Boss;
        }

        public void BreakTower(int index,bool heavy)
        {
            int side=index<3?0:1;
            Vector3 point=towers[side].Break();
            Detonate(point,heavy);
        }

        public void Detonate(Vector3 point,bool heavy)
        {
            blast=point;
            flash=heavy?.34f:.16f;
            arcs[hits%5].Fire(point,heavy);
            shower.Emit(hits++%6,point);
            sound.Boom(point.x*.11f,heavy);
        }

        public void Tick(StormPack pack,Vector3 travel,float transit,float dt,Camera camera)
        {
            foreach(var tower in towers) tower.Tick(dt);
            foreach(var arc in arcs) arc.Tick(dt);
            flash=Mathf.Max(0,flash-dt);
            Vector3 world=root.TransformPoint(blast);
            Shader.SetGlobalVector("_StormFlash",new Vector4(world.x,world.y,world.z,flash*flash*21));
            if(flash>0)
                camera.transform.position+=camera.transform.right*(.072f*flash*Mathf.Sin(95*flash))+Vector3.up*(.09f*flash*Mathf.Sin(153*flash));
            if(pack==null) return;
            portal.gameObject.SetActive(pack.Cleared);
            portal.localRotation=Quaternion.Euler(0,90,transit*94);
            portal.localScale=Vector3.one*Mathf.Min(1.25f,transit*1.76f);
            guard.gameObject.SetActive(pack.Guard>0);
            guard.localPosition=travel+Vector3.up*.35f;
            for(int i=0;i<5;i++)
            {
                var b=bodies[i];
                b.gameObject.SetActive(pack.Health[i]>0);
                b.localPosition=pack.Position[i];
                float tilt=Mathf.Sin(pack.Age*3+i);
                b.localRotation=Quaternion.Euler(tilt*5,tilt*14,tilt*8);
                b.localScale=Vector3.one*(1+.68f*pack.Hit[i]);
                bars[i].localScale=new Vector3(1.24f*pack.Health[i]/(i==2?24:i%2==0?6:8),.06f,.025f);
                var ring=markers[i];
                ring.gameObject.SetActive(pack.Warning[i]>0);
                ring.localPosition=pack.Target[i]+Vector3.up*.06f;
                ring.localScale=Vector3.one*pack.Radius(i)*(.93f+.07f*Mathf.Cos(36*pack.Warning[i]));
            }
            for(int w=0;w<2;w++) wings[w].localRotation=Quaternion.Euler(0,0,(2*w-1)*Mathf.Sin(pack.Age*3)*19);
        }
        public void Dispose()
        {
            foreach(var wave in waves) wave.Dispose();
            if(effects) Object.Destroy(effects.gameObject);
            Object.Destroy(waveMaterial);
            Object.Destroy(fire);
            Shader.SetGlobalVector("_StormFlash",Vector4.zero);
            Shader.SetGlobalVector("_CampusBase",Vector4.zero);
        }
    }
}
