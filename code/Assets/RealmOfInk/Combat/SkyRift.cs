using System;

namespace RealmOfInk.Combat
{
    // Each breach has its own time window. A miss restarts that wave, never the journey.
    public sealed class SkyRift
    {
        public const int Count = 6;
        public int Wave { get; private set; } = 1;
        public int Broken { get; private set; }
        public int Misses { get; private set; }
        public float Age { get; private set; }
        public float Flash { get; private set; }
        public int Last { get; private set; }
        public bool Clear => Wave > 3;
        public float Window => Wave == 1 ? 7 : Wave == 2 ? 6 : 4;
        public bool Gold => Wave == 2 && (Broken % 3 == 0);
        public bool Started { get; private set; }
        public string Hint => Clear ? "应龙归位" : Wave == 3 ? "L  应龙降世，震碎六道天隙" :
            Gold ? "K  逐电，反弹金色陨星" : "按住 J  以雷光截击赤星";

        public void ClearDrawnWave()
        {
            if(Clear) return;
            Started=true;
            Wave++;
            Age=0;
            Broken=0;
            Flash=Clear?1.15f:.24f;
        }

        public bool Advance(float dt, bool thunder, bool surge, bool dragon)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return false;
            Flash = Math.Max(0, Flash - dt);
            if (Clear) return false;
            if (Started) Age += dt;
            if (Age >= Window)
            {
                Age = 0;
                Broken = 0;
                Misses++;
                Flash = 0;
                Started = false;
                return false;
            }
            if (Flash > 0 || !(Wave == 3 ? dragon : Gold ? surge : thunder)) return false;
            Started = true;
            Last = Broken;
            Flash = Wave == 3 ? 1.15f : .24f;
            Broken += Wave == 3 ? Count : 1;
            if (Broken == Count)
            {
                Broken = 0;
                Age = 0;
                Wave++;
            }
            return true;
        }
    }
}
