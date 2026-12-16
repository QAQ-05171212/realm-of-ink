using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    sealed class StarShower
    {
        const int Count=44;
        readonly Transform[,] shards=new Transform[SkyRift.Count,Count];
        readonly Vector3[] origin=new Vector3[SkyRift.Count];
        readonly float[] elapsed=new float[SkyRift.Count];
        readonly Transform parent;
        int latest=-1;

        public StarShower(Studio art,Transform root)
        {
            parent=Studio.Joint(root,"Star shower");
            for(int i=0;i<SkyRift.Count;++i)
            {
                elapsed[i]=2;
                for(int j=0;j<Count;++j)
                {
                    string hue=j%5==0?Studio.Teal:j%3==0?Studio.Pale:j%2==0?Studio.Gold:Studio.Red;
                    var t=art.Part(parent,hue,0,0,0,1,1,1,3,.06f);
                    t.gameObject.SetActive(false);
                    shards[i,j]=t;
                }
            }
        }

        public void Emit(int index,Vector3 position)
        {
            latest=index;
            elapsed[index]=0;
            origin[index]=position;
        }

        public Vector4 Step(float dt)
        {
            for(int i=0;i<SkyRift.Count;i++)
            {
                if(elapsed[i]>=2) continue;
                float age=elapsed[i]+=dt;
                for(int j=0;j<Count;j++)
                {
                    var shard=shards[i,j];
                    float a=j*2.399963f+i;
                    float size=.021f+.006f*(j%6);
                    float v=(j%9)*.77f-1.8f;
                    float speed=Mathf.Sqrt(v*v+28*origin[i].y);
                    float landing=(v+speed)/14;
                    float bounce=age-landing;
                    float h=bounce<0?origin[i].y+age*(v-7*age):bounce*(.32f*speed-7*bounce);
                    bool visible=h>0 && age<2;
                    if(shard.gameObject.activeSelf!=visible) shard.gameObject.SetActive(visible);
                    if(!visible) continue;
                    float r=age*(1.2f+.56f*(j%8));
                    shard.localPosition=new Vector3(origin[i].x+r*Mathf.Cos(a),h,origin[i].z+r*Mathf.Sin(a));
                    shard.localScale=new Vector3(1,3,1)*(size*(1-age*.5f));
                    shard.localRotation=Quaternion.Euler(age*540,j*39,age*390+j*61);
                }
            }
            if(latest<0) return new Vector4(0,0,2,0);
            var p=parent.TransformPoint(origin[latest]);
            return new Vector4(p.x,p.z,elapsed[latest],1);
        }
    }
}
