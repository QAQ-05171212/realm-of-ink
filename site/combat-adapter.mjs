// Browser integration of task06 Encounter.cs, commit 88e5ac3, by yxtcfx.
// The Unity implementation remains the module's authoritative source.
export const STEP = Math.fround(1 / 60);
const f = Math.fround;
const vec = (x = 0, z = 0) => ({ x, z });
const add = (a, b) => vec(a.x + b.x, a.z + b.z);
const sub = (a, b) => vec(a.x - b.x, a.z - b.z);
const mul = (a, t) => vec(a.x * t, a.z * t);
const mag = a => Math.hypot(a.x, a.z);
const norm = a => mag(a) > 1e-8 ? mul(a, 1 / mag(a)) : vec();
const cap = (a, n) => mag(a) > n ? mul(a, n / mag(a)) : { ...a };
export const distance = (a, b) => mag(sub(a, b));
export const touch = (a, r, b, s) => distance(a, b) <= r + s;
export function sweep(a, b, r, center, s) {
  const ab = sub(b, a), ac = sub(center, a);
  const t = Math.max(0, Math.min(1, (ac.x * ab.x + ac.z * ab.z) / Math.max(1e-8, ab.x ** 2 + ab.z ** 2)));
  return touch(add(a, mul(ab, t)), r, center, s);
}

export class Encounter {
  constructor(id = 'kapok-court', player = vec(0, -4), boss = vec(0, 4)) {
    Object.assign(this, { id, player: { ...player }, boss: { ...boss }, facing: vec(0, 1), target: vec(), sword: vec(),
      affinity: 1, swordElement: 1, action: 'Idle', state: 'Pursue', hp: 100, energy: 100, ink: 100,
      health: 360, motion: 0, clock: 0, ward: 0, flight: 0, exposed: 0, rooted: 0, second: false,
      locked: true, dash: vec(), velocity: vec(), recoil: vec(), connected: false, struck: false,
      slow: 0, charge: 0, poise: 0, wardPower: 0, attackElement: 1, victories: 0, hits: 0, damageTaken: 0, spirit:50, ascent:0, descent:0, surgeCooldown:0, combo:0, bestCombo:0, chainTime:0 });
  }
  get finished() { return this.health <= 0 || this.hp <= 0; }
  get warning() { return this.second ? .82 : 1.08; }
  get radius() { return this.second ? 1.92 : 3.48; }
  get heavy() { return this.action === 'Heavy'; }
  get swing() { return this.heavy || this.action === 'Light'; }
  get reach() { return this.heavy ? 1.56 : 1.06; }
  get strikePoint() { return add(this.player, mul(this.facing, this.heavy ? 1.55 : 1.25)); }
  get duration() { return this.heavy ? .86 : .48; }
  get active() { return this.swing && this.motion >= (this.heavy ? .31 : .13) && this.motion < (this.heavy ? .5 : .26); }
  get invincible() { return this.ascent>0 || this.descent>0 || (this.action === 'Dodge' && this.motion < .31); }
  pose(action) {
    if (this.action === action) return;
    this.action = action; this.motion = 0; this.connected = false; this.attackElement = this.affinity;
  }
  enter(state) { this.state = state; this.clock = 0; this.struck = false; }
  cast(kind) {
    if (this.finished || ['Hurt', 'Dodge'].includes(this.action)) return false;
    if (kind === 'Sword' && this.flight <= 0 && this.ink >= 22) {
      this.ink -= 22; this.flight = 1.4; this.sword = { ...this.player }; this.swordElement = this.affinity;
      this.velocity = mul(this.locked ? norm(sub(this.boss, this.player)) : this.facing, 18);
      return true;
    }
    if (kind === 'Shield' && this.ward <= 0 && this.ink >= 30) {
      this.ink -= 30; this.wardPower = this.affinity === 4 ? 2 : 1; this.ward = 3;
      return true;
    }
    return false;
  }
  tick(input = {}) {
    if (this.finished) return;
    this.motion = f(this.motion + STEP); this.clock = f(this.clock + STEP);
    for (const key of ['exposed', 'rooted', 'slow', 'ward', 'surgeCooldown', 'ascent', 'descent', 'chainTime']) this[key] = f(Math.max(0, this[key] - STEP));
    this.ink = f(Math.min(100, this.ink + STEP * 6));
    if (!['Dodge', 'Charge', 'Heavy'].includes(this.action)) this.energy = f(Math.min(100, this.energy + STEP * 19));
    if(this.chainTime<=0)this.combo=0;
    if(this.state!=='Transform' && this.action!=='Hurt' && this.descent<=0){
      if(input.dragon && this.spirit>=100){
        this.spirit=0;this.descent=1.15;this.rooted=0;this.pose('Idle');
        this.hit(68,this.second?3:0,5);
      }else if(input.surge && this.surgeCooldown<=0){
        const counter=this.state==='Warn' && this.warning-this.clock<=.34;
        this.surgeCooldown=counter?.65:2.6;this.ascent=.46;this.rooted=0;
        this.facing=norm(sub(this.boss,this.player));
        this.player=cap(sub(this.boss,mul(this.facing,2.35)),10.55);
        this.pose('Idle');this.hit(counter?44:24,1,counter?5:2);
        if(counter)this.spirit=100;
      }
    }
    if(this.finished)return;
    this.act(input);
    if (this.active && !this.connected && touch(this.strikePoint, this.reach, this.boss, 1.72)) {
      this.connected = true;
      this.hit(this.heavy ? 38 + this.charge * 28 : 17, this.attackElement, this.heavy ? 2 : 1);
    }
    if (this.flight > 0 && !this.finished) {
      const last = this.sword;
      this.sword = add(this.sword, mul(this.velocity, STEP));
      this.flight = f(Math.max(0, this.flight - STEP));
      if (sweep(last, this.sword, .19, this.boss, 1.72)) { this.flight = 0; this.hit(31, this.swordElement, 1); }
    }
    if (this.finished) return;
    this.think();
    let axis = sub(this.player, this.boss);
    if (mag(axis) < 1e-4) axis = mul(this.facing, -1);
    if (touch(this.player, .45, this.boss, 1.72)) this.player = add(this.boss, mul(norm(axis), 2.17));
    this.player = cap(this.player, 10.55);
    if (touch(this.player, .45, this.boss, 1.72)) this.boss = sub(this.player, mul(norm(sub(this.player, this.boss)), 2.17));
  }
  act(input) {
    if ((this.swing && this.motion >= this.duration) || (this.action === 'Dodge' && this.motion >= .4)
      || (this.action === 'Hurt' && this.motion >= .38)) this.pose('Idle');
    let dir = cap(input.direction || vec(), 1);
    if (this.action === 'Hurt') { this.player = add(this.player, mul(this.recoil, STEP)); this.recoil = mul(this.recoil, .89); return; }
    if (this.action === 'Dodge') { this.player = add(this.player, mul(this.dash, STEP * 10 * (1 - this.motion))); return; }
    if (this.swing) return;
    if (this.locked) this.facing = norm(sub(this.boss, this.player));
    else if (mag(dir) > .1) this.facing = norm(dir);
    if (input.dodge && this.energy >= 24) {
      this.energy -= 24; this.dash = mag(dir) > .1 ? norm(dir) : mul(this.facing, -1);
      this.rooted = 0; this.pose('Dodge'); return;
    }
    if (input.sword) this.cast('Sword');
    if (input.shield) this.cast('Shield');
    if (this.action === 'Charge') {
      if (!input.charge || this.motion >= 1.2) {
        this.charge = Math.max(0, Math.min(1, this.motion / 1.2)); this.energy -= 30; this.pose('Heavy');
      }
      return;
    }
    if (input.charge && this.energy >= 30) this.pose('Charge');
    else if (input.light) this.pose('Light');
    else {
      if (this.rooted > 0) dir = vec();
      this.pose(mag(dir) > .1 ? 'Run' : 'Idle');
      this.player = cap(add(this.player, mul(dir, 5 * STEP)), 10.55);
    }
  }
  hit(amount, element, force) {
    if (this.state === 'Transform' || this.finished) return;
    if (element === 1) this.exposed = 4;
    if (element === 2) this.slow = 3;
    if (!this.second && this.exposed <= 0 && element !== 0) amount *= .55;
    if (this.second && element === 3) amount *= 1.65;
    this.health = f(Math.max(this.second ? 0 : 180, this.health - amount)); this.hits++;
    this.combo++;this.bestCombo=Math.max(this.combo,this.bestCombo);this.chainTime=2.5;
    this.spirit=Math.min(100,this.spirit+(force>=5?0:10+force*5));
    if (this.health <= 0) {
      this.enter('Dead'); this.pose('Idle'); this.ward = this.flight = 0; this.victories++;
    } else if (!this.second && this.health <= 180) {
      this.second = true; this.poise = 0; this.enter('Transform');
    } else if ((this.poise += force) >= 5 && this.state !== 'Strike') {
      this.poise = 0; this.enter('Stagger');
    }
  }
  think() {
    switch (this.state) {
      case 'Pursue':
        if (distance(this.player, this.boss) <= (this.second ? 8 : 3.1)) {
          this.target = { ...(this.second ? this.player : this.boss) }; this.enter('Warn');
        } else {
          const d = sub(this.player, this.boss), step = (this.slow > 0 ? 1.4 : 2.9) * STEP;
          this.boss = cap(add(this.boss, mul(norm(d), Math.min(mag(d), step))), 9.28);
        }
        break;
      case 'Warn': if (this.clock >= this.warning) this.enter('Strike'); break;
      case 'Strike':
        if (!this.struck && touch(this.player, .45, this.target, this.radius)) {
          this.struck = true;
          if (!this.invincible && this.ward > 0) { if (--this.wardPower <= 0) this.ward = 0; }
          else if (!this.invincible) {
            const damage = Math.min(this.hp, this.second ? 19 : 24);
            this.hp -= damage; this.combo=0; this.damageTaken += damage;
            if (this.second) this.rooted = 1.1;
            this.recoil = mul(norm(sub(this.player, this.boss)), this.second ? 2 : 8);
            this.pose(this.hp <= 0 ? 'Dead' : 'Hurt');
          }
        }
        if (this.clock >= .18) this.enter('Recover');
        break;
      case 'Transform': if (this.clock >= 1.35) this.enter('Pursue'); break;
      case 'Recover': case 'Stagger': if (this.clock >= 1) this.enter('Pursue'); break;
    }
  }
}
