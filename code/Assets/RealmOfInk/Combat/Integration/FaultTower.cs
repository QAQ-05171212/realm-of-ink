using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    // Separately animated facade cells. Test intact floors independently so a second wave can cross a gap.
    sealed class FaultTower
    {
        readonly Transform[] cells=new Transform[48];
        readonly Vector3[] basePoint=new Vector3[48];
        readonly float[] age=new float[48];
        readonly int side;
        public int Broken { get; private set; }
        public FaultTower(Studio art,Transform root,int side)
        {
            this.side=side;
            for(int i=0;i<cells.Length;i++)
            {
                int row=i/6,col=i%3;
                float x=side*4.65f+(col-1)*.54f;
                float z=8.76f+(i/3%2)*.76f;
                basePoint[i]=new Vector3(x,.37f+row*.74f,z);
                var group=cells[i]=Joint(root,"Data block");
                group.localPosition=basePoint[i];
                art.Part(group,i%2==0?"1A2645":"263156",0,0,0,.53f,.73f,.74f);
                art.Part(group,side<0?"00F2FF":"FF3164",0,.22f,-.377f,.39f,.061f,.018f);
                art.Part(group,"E5AC4E",-.236f,0,-.38f,.014f,.69f,.014f);
                if(i%4!=0) art.Part(group,"699DE5",.03f,.04f,-.38f,.27f,.024f,.018f);
                age[i]=-1;
            }
        }

        public Vector3 Break()
        {
            int floor=7;
            while(floor>=0 && age[floor*6]>=0) floor--;
            return BreakFloor(floor);
        }

        public void Check(InkRelief wave,int firstId)
        {
            for(int i=0;i<8;i++)
                if(age[i*6]<0) wave.Check(firstId+i,new Bounds(
                    basePoint[i*6+1]+Vector3.forward*.38f,new Vector3(1.61f,.73f,1.5f)));
        }

        public Vector3 BreakFloor(int floor)
        {
            if(floor<0) return new Vector3(side*4.65f,.1f,8.76f);
            if(age[floor*6]>=0) return basePoint[floor*6+1];
            for(int i=floor*6;i<(floor+1)*6;i++) age[i]=0;
            Broken+=6;
            return basePoint[floor*6+1];
        }

        public void Tick(float dt)
        {
            for(int i=0;i<cells.Length;i++)
            {
                if(age[i]<0 || age[i]>=2.5f) continue;
                float t=age[i]=Mathf.Min(2.5f,age[i]+dt);
                float v=1.75f+1.95f*Mathf.Sin(i*8.7f);
                float speed=Mathf.Sqrt(v*v+23*basePoint[i].y);
                float landing=(v+speed)/11.5f;
                float b=t-landing;
                float height=b<0?basePoint[i].y+t*(v-5.75f*t):Mathf.Max(0,b*(.33f*speed-5.75f*b));
                float slide=Mathf.Min(t,landing+.37f);
                var offset=new Vector3(Mathf.Cos(i*4.3f)*2,0,-1.7f+Mathf.Sin(i*2.8f)*1.5f);
                var p=basePoint[i]+offset*slide;
                p.y=.125f+height;
                cells[i].localPosition=p;
                cells[i].localRotation=Quaternion.Euler(slide*(131+i*4),slide*137,slide*(314-i*3));
                cells[i].localScale=Vector3.one*Mathf.Lerp(1,.39f,Mathf.Clamp01(t/landing));
            }
        }
    }

    sealed class StormArc
    {
        readonly Transform root;
        readonly LineRenderer[] trails=new LineRenderer[9];
        readonly Transform wave;
        float life,size;
        readonly Transform smoke;
        readonly MeshRenderer plume;
        readonly MaterialPropertyBlock settings=new();
        public StormArc(Studio art,Transform parent,Material fire)
        {
            root=Joint(parent,"Fork lightning");
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(sphere.GetComponent<Collider>());
            smoke=sphere.transform;
            smoke.SetParent(root,false);
            plume=sphere.GetComponent<MeshRenderer>();
            plume.sharedMaterial=fire;
            for(int i=0;i<trails.Length;i++)
            {
                var line=trails[i]=art.Circle(root,i==0?"E7FCFF":"61CEFF",1,.04f,23);
                line.loop=false;
                var block=new MaterialPropertyBlock();
                block.SetFloat("_Flare",4);
                line.SetPropertyBlock(block);
            }
            wave=art.Circle(root,"FFC56B",1,.05f).transform;
            root.gameObject.SetActive(false);
        }
        public void Fire(Vector3 point,bool heavy)
        {
            root.localPosition=point;
            root.gameObject.SetActive(true);
            life=1.12f;
            size=heavy?4.6f:2.15f;
            for(int i=0;i<trails.Length;i++)
            {
                var beam=trails[i];
                var origin=i==0?Vector3.zero:trails[0].GetPosition(1+i);
                float a=i*2.4f+point.x;
                var end=i==0?new Vector3(-1.6f,16,0):origin+new Vector3(Mathf.Cos(a)*3,Mathf.Sin(a)*2.8f,Mathf.Sin(a)*1.6f);
                for(int j=0;j<beam.positionCount;j++)
                {
                    float u=j/22f,seed=37*i+j*19+point.y*66;
                    var jitter=new Vector3(Mathf.Sin(seed*8),Mathf.Cos(seed*3),Mathf.Sin(seed*5));
                    beam.SetPosition(j,Vector3.Lerp(origin,end,u)+jitter*(i==0?.49f:.19f)*Mathf.Sin(u*Mathf.PI));
                }
            }
        }
        public void Tick(float dt)
        {
            if(life<=0) return;
            life=Mathf.Max(0,life-dt);
            float age=1-life/1.12f;
            float t=Mathf.Min(1,age*1.97f);
            smoke.localPosition=Vector3.up*(age*age*1.62f);
            smoke.localScale=Vector3.one*size*(.23f+.67f*(1-Mathf.Exp(-age*14))+.21f*age);
            settings.SetFloat("_Age",age);
            plume.SetPropertyBlock(settings);
            foreach(var trail in trails)
                trail.widthMultiplier=(trail==trails[0]?.105f:.036f)*Mathf.Max(0,1-t*1.85f)*(.82f+.18f*Mathf.Cos(t*63));
            wave.localScale=Vector3.one*(.1f+t*3.4f);
            wave.GetComponent<LineRenderer>().widthMultiplier=.08f*(1-t);
            if(life<=0) root.gameObject.SetActive(false);
        }
    }
}
