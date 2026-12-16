using UnityEngine;

namespace RealmOfInk.Combat
{
    // Sweep an entire line segment against a translating box over one frame.
    // Each separating axis restricts the same interval of possible contact times.
    public static class StrokeSweep
    {
        public static bool Contact(Vector3 a,Vector3 b,Vector3 step,Bounds box,Vector3 drift,
                                   out float time,out Vector3 point)
        {
            point=default;
            time=0;
            Vector3 d=b-a, v=step-drift, e=box.extents;
            Vector3 mid=(a+b)*.5f-box.center;
            float exit=1;
            for(int i=0;i<6;i++)
            {
                Vector3 basis=i%3==0?Vector3.right:i%3==1?Vector3.up:Vector3.forward;
                Vector3 axis=i<3?basis:Vector3.Cross(d,basis);
                float extent=Mathf.Abs(axis.x)*e.x+Mathf.Abs(axis.y)*e.y+Mathf.Abs(axis.z)*e.z+
                             .5f*Mathf.Abs(Vector3.Dot(axis,d));
                if(!Clip(Vector3.Dot(mid,axis),Vector3.Dot(v,axis),extent,ref time,ref exit)) return false;
            }
            Vector3 offset=a+time*v-box.center;
            float from=0,to=1;
            for(int i=0;i<3;i++)
                if(!Clip(offset[i],d[i],e[i]+.0001f,ref from,ref to)) return false;
            point=a+d*((from+to)*.5f)+step*time;
            return true;
        }

        static bool Clip(float x,float velocity,float radius,ref float from,ref float to)
        {
            if(Mathf.Abs(velocity)<1e-7f) return Mathf.Abs(x)<=radius;
            float a=(-radius-x)/velocity,b=(radius-x)/velocity;
            from=Mathf.Max(from,Mathf.Min(a,b));
            to=Mathf.Min(to,Mathf.Max(a,b));
            return from<=to;
        }
    }
}
