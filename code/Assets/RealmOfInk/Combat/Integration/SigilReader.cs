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
        public string Feedback { get; private set; }="AI 识印   /   左键一笔画 Z、V、圆";

        public void ReadInput(int current)
        {
            if(current!=Wave) Wave=0;
            Vector2 pixel=Input.mousePosition;
            pixel.y=Screen.height-pixel.y;
            if(Input.GetMouseButtonDown(0)) stroke.Clear();
            if(Cursor.lockState==CursorLockMode.Locked && stroke.Count>0)
                pixel=stroke[stroke.Count-1]+10*new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"));
            if((Input.GetMouseButton(0)||Input.GetMouseButtonUp(0)) && stroke.Count<2048)
                stroke.Add(pixel);
            if(!Input.GetMouseButtonUp(0)) return;
            int decision=Classify(stroke);
            stroke.Clear();
            Wave=decision==current?decision:0;
            if(decision==0) Feedback="AI 识印   /   请放大笔迹，重新画一笔";
            else Feedback="AI 识印   /   "+new[]{"","引雷","展翼","补日"}[decision]+
                $"   {Confidence:P1}   "+(Wave==0?"请按次序":"共鸣");
        }

        public void Paint()
        {
            var matrix=GUI.matrix;
            var color=GUI.color;
            GUI.color=new Color(.26f,1,.96f);
            for(int i=1;i<stroke.Count;i++)
            {
                var d=stroke[i]-stroke[i-1];
                GUI.matrix=matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,stroke[i-1]);
                GUI.DrawTexture(new Rect(stroke[i-1].x,stroke[i-1].y-2,d.magnitude,4),Texture2D.whiteTexture);
            }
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
