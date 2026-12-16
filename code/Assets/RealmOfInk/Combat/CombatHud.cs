using UnityEngine;

namespace RealmOfInk.Combat
{
    public sealed partial class CombatLab
    {
        Font font;
        GUIStyle style;
        static readonly string[] States={"追踪","预警","释放","收招","硬直","转阶段","归元"};
        static readonly string[] Moves={"待机","移动","轻击","蓄力","重击","闪避","受击","倒地"};
        static readonly string[] Elements={"金","木","水","火","土"};
        static readonly Color Paper=new(1,.94f,.81f), Amber=new(1,.74f,.32f), Aqua=new(.31f,.94f,.84f),
            Night=new(.045f,.085f,.14f,.92f), Vermilion=new(.96f,.28f,.16f);

        void Panel(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Label(float x,float y,float w,string text,int size,Color color,bool center=false)
        {
            style.fontSize=size;
            style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            style.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,size+12),text,style);
        }

        void Bar(float x,float y,float w,float fraction,Color color)
        {
            Panel(x,y,w,7,new Color(.32f,.35f,.39f));
            Panel(x,y,w*Mathf.Clamp01(fraction),7,color);
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || Fight==null) return;
            if(style==null)
            {
                font=RealmOfInk.Shared.ChineseHudFont.Create(26);
                style=new GUIStyle(GUI.skin.label){font=font,wordWrap=false};
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float h=Screen.height/scale;
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,0,0),Quaternion.identity,Vector3.one*scale);
            if(Comparing)
            {
                float u=Mathf.PingPong(timer,1);
                Panel(0,0,1280,114,Night);
                Label(0,12,1280,"旋转插值实验     /     350° → 10°",30,Paper,true);
                Label(0,62,1280,$"t = {u:F2}      空格 暂停或继续      M 中点      V 返回试炼",20,Amber,true);
                Panel(0,h-110,1280,110,Night);
                Label(0,h-96,640,"Euler    逐分量线性插值",25,Paper,true);
                Label(640,h-96,640,"SLERP    四元数最短弧",25,Paper,true);
                Label(0,h-54,640,$"已转过 {340*u:F1}°   /   340°",21,Amber,true);
                Label(640,h-54,640,$"已转过 {20*u:F1}°   /   20°",21,Aqua,true);
            }
            else DrawFight(h,scale);
            GUI.matrix=matrix;
        }

        void DrawFight(float h,float scale)
        {
            var f=Fight;
            Panel(26,24,242,126,Night);
            Label(44,32,211,"山河笔   /   "+Moves[(int)f.Action],21,Paper);
            for(int i=0;i<3;i++)
            {
                float v=i==0?f.HP:i==1?f.Energy:f.Ink;
                Label(44,65+i*25,82,(i==0?"气血 ":i==1?"体力 ":"灵力 ")+Mathf.CeilToInt(v),16,Paper);
                Bar(127,76+i*25,122,v/100,i==0?Vermilion:i==1?Amber:Aqua);
            }
            Panel(362,24,556,96,Night);
            Label(362,29,556,"红棉镇灵兽    /    "+(f.Second?"生灵":"镇山"),25,Paper,true);
            Bar(386,73,508,f.Health/Encounter.MaxBoss,Vermilion);
            Label(362,82,556,States[(int)f.State]+"     "+Mathf.CeilToInt(f.Health)+" / 360    ·    "+
                (f.Second?"火系克制":f.Exposed>0?"石甲已破":"木系破甲"),17,Amber,true);
            Panel(1012,24,242,94,Night);
            Label(1030,33,210,(Playback?"自动演示":firstPerson?"第一人称":f.Locked?"目标已锁定":"自由视角")+"    /    "+Elements[(int)f.Affinity]+"系",20,Aqua);
            Label(1030,71,210,ExternalSettlement?"五行自动切换":"1 金   2 木   3 水   4 火   5 土",16,Paper);
            if(debug)
            {
                Panel(26,167,242,98,Night);
                Label(44,176,215,"碰撞范围    /    C",18,Amber);
                Label(44,203,215,"青  角色     白  镇灵兽",16,Paper);
                Label(44,229,215,f.Active?"攻击生效  ·  青圈":f.Invincible?"闪避无敌":"攻击准备或收招  ·  金圈",16,Aqua);
            }
            if(f.State==Beast.Warn && f.Warning-f.Clock<=.34f && f.SurgeCooldown<=0)
                Label(446,137,388,ExternalSettlement?"按住左键反击":"此刻按 K 逆鳞反击 · 龙气充满",21,Aqua,true);
            else if(f.State==Beast.Warn || f.Rooted>0 || f.State==Beast.Transform)
            {
                Panel(446,133,388,43,Night);
                Label(446,137,388,f.State==Beast.Transform?"石甲碎裂   ·   生灵苏醒":
                    f.Rooted>0?"藤蔓缠绕":(f.Second?"藤蔓缠绕":"地面震荡")+
                    $"    {Mathf.Max(0,f.Warning-f.Clock):F1} s",21,Amber,true);
            }
            if(damageTime>0)
            {
                Panel(708,222,155,40,Night);
                Label(708,225,155,damage,20,Paper,true);
            }
            Panel(0,h-74,1280,74,Night);
            if(ExternalSettlement)
            {
                if(!f.Finished)
                {
                    Label(0,h-72,1280,"右键画冲击波    左键近战连击    闭环护体",19,Paper,true);
                    Label(0,h-40,1280,"WASD 移动    空格上升    C 下降",17,Amber,true);
                }
                return;
            }
            Label(0,h-72,1280,firstPerson?"移动鼠标转头   Alt 光标   N 起伏   左键 轻击   F 蓄力   空格 闪避   I 视角   E 绘画   Z 飞剑   X 结界":"WASD 移动     左键 轻击     按住 F 蓄力     空格 闪避     Q 锁定    I 视角    解锁后右拖     E 绘画     Z 飞剑     X 结界",18,Paper,true);
            string surge=f.SurgeCooldown>0?$"{f.SurgeCooldown:F1}s":"就绪";
            string skill=f.Descent>0?"应龙降世":f.Spirit>=100?"L 应龙降世":$"龙气 {f.Spirit:F0}/100";
            Label(0,h-40,1280,$"J 连击 ×{f.Combo}     K 逐电 {surge}     {skill}     C 判定圈     V 插值实验     B 自动演示     T 重试",17,Amber,true);
            if(Mode==Shared.InputMode.Drawing)
            {
                Panel(332,h-149,616,48,Night);
                Label(332,h-144,616,"按住左键画直线召唤飞剑，画闭环展开结界。E 退出",20,Aqua,true);
                foreach(Vector2 p in stroke) Panel((p.x-Screen.width/2f)/scale+640,h-p.y/scale,6,6,Aqua);
            }
            if(!ExternalSettlement && f.Finished && endTime>.42f)
            {
                Panel(398,h*.48f,484,141,Night);
                Label(398,h*.48f+16,484,f.HP>0?"万象归元":"试炼未竟",39,Paper,true);
                Label(398,h*.48f+83,484,(f.HP>0?"封印已修复":"学子倒下了")+"    /    T 重新挑战",21,Amber,true);
            }
        }
    }
}
