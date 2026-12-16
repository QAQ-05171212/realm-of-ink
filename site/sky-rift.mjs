// Same wave timing and resource rules as Combat/SkyRift.cs.
export class SkyRift {
  wave=1; broken=0; age=0; misses=0; flash=0; last=0; started=false;
  get clear(){return this.wave>3;}
  get window(){return [0,7,6,4][this.wave]??4;}
  get gold(){return this.wave===2 && this.broken%3===0;}
  get hint(){return this.wave===3?'L 应龙降世，震碎六道天隙':this.gold?'K 逐电，反弹金色陨星':'按住 J 引雷，截击赤星';}
  advance(dt,thunder,surge,dragon){
    if(!Number.isFinite(dt)||dt<=0)return false;
    this.flash=Math.max(0,this.flash-dt);
    if(this.clear)return false;
    if(this.started)this.age+=dt;
    if(this.age>=this.window){
      this.age=this.broken=this.flash=0;this.misses++;this.started=false;
      return false;
    }
    if(this.flash>0||!(this.wave===3?dragon:this.gold?surge:thunder))return false;
    this.started=true;this.last=this.broken;
    this.flash=this.wave===3?1.15:.24;
    this.broken+=this.wave===3?6:1;
    if(this.broken===6){this.broken=this.age=0;this.wave++;}
    return true;
  }
}

// A dash takes the same swept path as walking. It cannot cross a locked gate.
export function awaken(s,dt,keys,move,direction){
  if(s.fight || s.observing || s.transition || s.won)return;
  if(!s.ritual){
    const hit=s.sky.advance(dt,keys.has('j'),keys.has('k'),keys.has('l'));
    if(s.sky.clear){s.ritual=true;s.checkpoint=1;return 'dragon';}
    return hit?'thunder':null;
  }
  s.sky.advance(dt,false,false,false);
  if(keys.has('k') && s.dashCooldown<=0){
    s.dashCooldown=1.25;s.dash=.38;
    move(s,direction.x*5.6,direction.z*5.6);
    return 'dash';
  }
  if(s.sky.clear && keys.has('j') && s.lamps.length<2){
    const id=s.ink?'ink-lamp':'day-lamp';
    const z=s.ink?22:30;
    if(s.z>=13 && Math.abs(s.z-z)<=9 && !s.lamps.includes(id)){
      s.lamps.push(id);
      if(s.lamps.length===2)s.checkpoint=2;
      return id;
    }
  }
}
