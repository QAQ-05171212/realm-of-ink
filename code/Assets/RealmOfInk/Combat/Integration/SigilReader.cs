using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed class SigilReader
    {
        [Serializable] sealed class Network
        {
            public float[] w=null, b=null, v=null, c=null;
        }

        readonly Network net=JsonUtility.FromJson<Network>(Resources.Load<TextAsset>("KangyuanSigil").text);
        readonly List<Vector2> stroke=new();
        public float Confidence { get; private set; }
        public int Wave { get; private set; }
        public string Feedback { get; private set; }="对准金乌或光塔，按住右键画出冲击波";
        public bool Multi { get; private set; }
        public bool Drawing=>stroke.Count>0;
        public bool Cast { get; private set; }
        public bool Closed { get; private set; }
        public int Lines=>Paths.Count;
        public readonly List<Vector2[]> Paths=new();
        readonly List<Vector2[]> draft=new();

        public void Reset()
        {
            draft.Clear();stroke.Clear();Multi=false;Cast=false;Wave=0;
        }

        public void ReadInput(int current)
        {
            Cast=false;
            if(current!=Wave) Wave=0;
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                Multi=!Multi;
                draft.Clear();stroke.Clear();
                Feedback=Multi?"右键画多笔    退格撤销    左键施放    Tab 退出":"自由单笔    /    松开右键施放";
            }
            if(Multi && Input.GetKeyDown(KeyCode.Backspace) && draft.Count>0) draft.RemoveAt(draft.Count-1);
            Vector2 pixel=Input.mousePosition;
            pixel.y=Screen.height-pixel.y;
            if(Input.GetMouseButtonDown(1)) stroke.Clear();
            if(Cursor.lockState==CursorLockMode.Locked && stroke.Count>0)
                pixel=stroke[^1]+10*new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"));
            if((Input.GetMouseButton(1)||Input.GetMouseButtonUp(1)) && stroke.Count<2048 &&
               (stroke.Count==0 || (pixel-stroke[^1]).sqrMagnitude>3)) stroke.Add(pixel);
            if(Input.GetMouseButtonUp(1))
            {
                if(stroke.Count>=2 && draft.Count<12)
                {
                    var reduced=new List<Vector2>();
                    LineUtility.Simplify(stroke,1.6f,reduced);
                    if(reduced.Count>=2) draft.Add(reduced.ToArray());
                }
                stroke.Clear();
                if(Multi) Feedback=$"已画 {draft.Count}/12 笔    退格撤销    左键施放    Tab 退出";
                else Release(current);
            }
            if(Multi && Input.GetMouseButtonDown(0)) Release(current);
        }

        public bool Submit(int current,params Vector2[][] paths)
        {
            draft.Clear();
            foreach(var path in paths) if(path!=null && path.Length>=2 && draft.Count<12) draft.Add(path);
            return Release(current);
        }

        bool Release(int current)
        {
            Cast=Closed=false;
            float length=0;
            foreach(var path in draft)
            {
                float arc=0;
                for(int i=1;i<path.Length;++i) arc+=Vector2.Distance(path[i-1],path[i]);
                length+=arc;
                if(arc>55 && Vector2.Distance(path[0],path[^1])<.13f*arc) Closed=true;
            }
            if(length<17 || !float.IsFinite(length))
            {
                draft.Clear();Feedback="笔迹太短，请再画长一些";return false;
            }
            int decision=draft.Count==1?Classify(draft[0]):0;
            Paths.Clear();Paths.AddRange(draft);draft.Clear();
            Cast=true;
            Wave=current;
            Feedback=decision>0?$"AI 识印    {new[]{"","引雷","展翼","补日"}[decision]}    {Confidence:P0}":
                $"自由造物    {Lines} 笔    "+(Closed?"回环护体":"轮廓冲击");
            if(Multi) Feedback+="    左键施放    Tab 退出";
            return true;
        }

        public void Paint()
        {
            var matrix=GUI.matrix;
            var color=GUI.color;
            void Trace(IReadOnlyList<Vector2> path)
            {
                for(int i=1;i<path.Count;i++)
                {
                    var d=path[i]-path[i-1];
                    GUI.matrix=matrix;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,path[i-1]);
                    GUI.DrawTexture(new Rect(path[i-1].x,path[i-1].y-2,d.magnitude,4),Texture2D.whiteTexture);
                }
            }
            GUI.color=new Color(1,.75f,.26f);
            foreach(var path in draft) Trace(path);
            GUI.color=new Color(.26f,1,.96f);
            Trace(stroke);
            GUI.color=color;
            GUI.matrix=matrix;
        }

        public int Classify(IReadOnlyList<Vector2> points)
        {
            Confidence=0;
            if(points.Count<3) return 0;
            Vector2 lo=points[0],hi=points[0];
            var lengths=new float[points.Count];
            for(int i=1;i<points.Count;i++)
            {
                lo=Vector2.Min(lo,points[i]);hi=Vector2.Max(hi,points[i]);
                lengths[i]=lengths[i-1]+Vector2.Distance(points[i],points[i-1]);
            }
            Vector2 span=hi-lo;
            float large=Mathf.Max(span.x,span.y),length=lengths[^1];
            if(Mathf.Min(span.x,span.y)<Mathf.Max(18,.21f*large)||length>6*large||!float.IsFinite(length))return 0;
            var x=new float[32];
            for(int i=0,k=1;i<16;i++)
            {
                float d=length*i/15;
                while(k<points.Count-1 && lengths[k]<d) k++;
                var t=(d-lengths[k-1])/Mathf.Max(.00001f,lengths[k]-lengths[k-1]);
                var p=Vector2.Lerp(points[k-1],points[k],t)-lo;
                x[i*2]=2*p.x/span.x-1;
                x[i*2+1]=2*p.y/span.y-1;
            }
            var h=Layer(x,net.w,net.b);
            for(int i=0;i<h.Length;i++) h[i]=(float)Math.Tanh(h[i]);
            var y=Layer(h,net.v,net.c);
            int best=0;
            for(int i=1;i<y.Length;i++) if(y[i]>y[best])best=i;
            float sum=0;
            foreach(float logit in y)sum+=Mathf.Exp(logit-y[best]);
            Confidence=1/sum;
            return best<3 && Confidence>=.75f?best+1:0;
        }

        static float[] Layer(float[] x,float[] weight,float[] bias)
        {
            var output=(float[])bias.Clone();
            for(int i=0;i<output.Length;i++)
                for(int j=0;j<x.Length;j++)
                    output[i]+=x[j]*weight[i*x.Length+j];
            return output;
        }
    }
}
