/* Mizrab: sim animasiyası. Həndəsə, fizika və səs mizrab-login.html faylındakı kimidir.
   Şifrənin zəif, səhv və ya düzgün olduğuna server qərar verir; bu skript yalnız uyğun animasiyanı oynadır. */
{
const $=i=>document.getElementById(i),NS='http://www.w3.org/2000/svg';
const card=$('card'),pw=$('pw'),em=$('em'),send=$('send'),hint=$('hint');
const calm=matchMedia('(prefers-reduced-motion:reduce)');
const R=54,form=$('form');
// Mətnlərin yeganə mənbəyi ViewModels/MizrabCardViewModel.cs faylıdır.
const T=JSON.parse($('texts').textContent);
let mode=card.dataset.mode,busy=false,F={x:0,y:0,w:300,h:50},H=500;
let d=0,v=0,target=0,sharp=0,pull=0,curl=0,shown=false,fly=[],raf=0,last=0;

/* ---- yazarkən ipucu ----
   Yalnız simin sallanması və ipucu üçündür. Həlledici yoxlama serverdədir: Services/PasswordStrength.cs.
   Qaydanı dəyişəndə hər iki yerdə dəyiş. */
const COMMON=/(p[a@]ss?w[o0]rd|parol|[sş]ifr[eə]|qwerty|asdf|zxcv|admin|salam|bak[uı]|azerbaijan|az[eə]rbaycan|abc|0?1234?5?6?7?8?9?0?|(19|20)\d\d|(.)\3{2,})/gi;
function rate(s){
 if(!s)return{l:'none',sag:0,t:'Ən azı 12 simvol, böyük hərf, rəqəm və xüsusi simvol (!, @, #) olmalıdır.'};
 const rest=s.replace(COMMON,''),u=new Set(rest.toLowerCase()).size,no=[];
 if((rest.length<s.length&&rest.length<8)||(s.length>=12&&u<6))return{l:'weak',sag:15,t:'Çox tanış şifrədir. Başqa şifrə yarat.'};
 if(s.length<12)no.push(12-s.length+' simvol');
 if(!/\p{Lu}/u.test(s))no.push('böyük hərf');
 if(!/[0-9]/.test(s))no.push('rəqəm');
 if(!/[^\p{L}\p{M}\p{N}\s]/u.test(s))no.push('xüsusi simvol');
 if(!no.length)return{l:'ok',sag:0,t:'Güclüdür.'};
 const t='Çatmır: '+no.join(', ')+'.';
 return s.length>=9&&no.length==1?{l:'mid',sag:6,t}:{l:'weak',sag:11,t};
}
function say(t,c=''){hint.textContent=t;hint.className='note fade '+c}
function judge(){
 if(mode=='in'){card.dataset.l='none';target=0;say('');}
 else{const r=rate(pw.value);card.dataset.l=r.l;target=r.sag;say(r.t,r.l=='weak'?'bad':r.l=='ok'?'good':'')}
 wake();
}

/* ---- simin həndəsəsi ---- */
const mix=(a,b,k)=>a+(b-a)*k,ease=k=>k<.5?4*k*k*k:1-(-2*k+2)**3/2;
// Sahənin alt küncləri: sim uclarda Q radiuslu qövslə yuxarı qalxır, halqaya çevriləndə qövs itir.
const Q=12;
function lift(t){const u=Math.min(t,1-t)*F.w;return u<Q?(Q-Math.sqrt(Math.max(0,Q*Q-(Q-u)**2)))*Math.max(0,1-curl*8):0}
function at(t){const p=base(t),c=lift(t);p.x+=p.nx*c;p.y+=p.ny*c;return p}
function base(t){
 const by=F.y+F.h;
 if(curl>.002){
  const A=curl*2*Math.PI,r=mix(F.w,2*Math.PI*R,curl)/A,a=(t-.5)*A,cx=mix(F.x+F.w/2,card.clientWidth/2,curl),b=mix(by,H*.42+R,curl);
  return{x:cx+r*Math.sin(a),y:b-r*(1-Math.cos(a)),nx:-Math.sin(a),ny:-Math.cos(a)};
 }
 const tri=1-Math.abs(t-.5)*2;
 return{x:F.x+F.w*t,y:by+d*mix(Math.sin(Math.PI*t),tri**.9,sharp),nx:0,ny:-1};
}
function line(a,b,off=0){
 const n=48,ts=[],lo=Math.min(a,b),hi=Math.max(a,b);
 for(let i=0;i<=n;i++)ts.push(mix(lo,hi,i/n));
 for(let i=1;i<=8;i++){const c=Q*(1-Math.cos(i*Math.PI/16))/F.w;for(const t of[c,1-c])if(t>lo&&t<hi)ts.push(t)}
 ts.sort((x,y)=>a<b?x-y:y-x);
 return ts.map((t,i)=>{const p=at(t);return(i?'L':'M')+(p.x+p.nx*off).toFixed(1)+' '+(p.y+p.ny*off).toFixed(1)}).join('');
}
const stepOf=n=>Math.min(12,(F.w-14-54)/Math.max(n,1));
function tOf(i,n){const x=(14+stepOf(n)*i)/F.w;return mix(x,.5+(x-.32)*.55,pull)}
const pool=[];
function glyph(i,g=$('chars')){
 const e=document.createElementNS(NS,'g'),c=document.createElementNS(NS,'circle'),t=document.createElementNS(NS,'text');
 c.setAttribute('class','d');c.setAttribute('r',4);e.append(c,t);g.append(e);return e}
function dress(e,ch){e.firstChild.style.display=shown?'none':'';e.lastChild.textContent=shown?ch:''}
function draw(){
 const s=[...pw.value],n=s.length,dist=mix(mix(F.h/2,10,pull),13,curl);
 $('str').setAttribute('d',line(0,1));
 const x=F.x,y=F.y,w=F.w,h=F.h,q=Q,op=Math.max(0,1-curl*5);
 $('fill').setAttribute('d',`M${x} ${y+h-q}V${y+q}Q${x} ${y} ${x+q} ${y}H${x+w-q}Q${x+w} ${y} ${x+w} ${y+q}V${y+h-q}`+line(1,0).replace('M','L')+'Z');
 $('sides').setAttribute('d',`M${x} ${y+h-q}V${y+q}Q${x} ${y} ${x+q} ${y}H${x+w-q}Q${x+w} ${y} ${x+w} ${y+q}V${y+h-q}`);
 $('fill').style.opacity=$('sides').style.opacity=op;
 while(pool.length<n)pool.push(glyph());
 pool.forEach((e,i)=>{
  if(i>=n){e.style.display='none';return}
  const p=at(tOf(i+.5,n));e.style.display='';dress(e,s[i]);
  e.setAttribute('transform',`translate(${(p.x+p.nx*dist).toFixed(1)} ${(p.y+p.ny*dist).toFixed(1)})`);
  e.style.opacity=curl>.6?Math.max(0,1-(curl-.6)*3):1;
 });
 const on=document.activeElement==pw&&!busy,a=pw.selectionStart,b=pw.selectionEnd,c=$('car');
 card.classList.toggle('focus',on);
 c.style.display=on&&a==b?'':'none';$('sel').style.display=on&&a!=b?'':'none';
 if(on&&a==b){const p=at(tOf(a,n));for(const[k,z]of[['x1',p.x],['x2',p.x],['y1',p.y-dist-11],['y2',p.y-dist+11]])c.setAttribute(k,z)}
 if(on&&a!=b)$('sel').setAttribute('d',line(tOf(a,n),tOf(b,n),dist));
}

/* ---- fizika ---- */
function wake(){if(!raf){last=performance.now();raf=requestAnimationFrame(tick)}}
function tick(now){
 const dt=Math.min(.032,(now-last)/1000);last=now;raf=0;
 if(!pull&&!curl)for(let i=0;i<4;i++){const h=dt/4;v+=((target-d)*1500-v*13)*h;d+=v*h}
 if(calm.matches){d=target;v=0}
 fly=fly.filter(p=>{
  p.vy+=1900*dt;p.x+=p.vx*dt;p.y+=p.vy*dt;p.a+=p.s*dt;
  if(p.y>H+innerHeight){p.e.remove();return false}
  p.e.setAttribute('transform',`translate(${p.x.toFixed(1)} ${p.y.toFixed(1)}) rotate(${p.a.toFixed(0)})`);return true});
 draw();
 if(fly.length||Math.abs(v)>1||Math.abs(target-d)>.1)wake();else if(!pull&&!curl){d=target;v=0;draw()}
}
const nap=ms=>new Promise(r=>setTimeout(r,ms));
function tween(ms,f){return new Promise(r=>{if(calm.matches){f(1);r();return}const t0=performance.now();(function go(n){const k=Math.min(1,Math.max(0,(n-t0)/ms));f(k);k<1?requestAnimationFrame(go):r()})(t0)})}

/* ---- səs ---- */
let ac,sound=true;
function pluck(f,to=f,len=.7,when=0){
 if(!sound)return;
 try{ac=ac||new AudioContext();ac.resume();const t=ac.currentTime+when;
 for(const[m,g]of[[1,.16],[2,.07],[3,.035]]){const o=ac.createOscillator(),a=ac.createGain();o.type='triangle';o.frequency.setValueAtTime(f*m,t);o.frequency.exponentialRampToValueAtTime(to*m,t+len*.6);a.gain.setValueAtTime(g,t);a.gain.exponentialRampToValueAtTime(.0005,t+len/m);o.connect(a).connect(ac.destination);o.start(t);o.stop(t+len)}}catch{}
}

/* ---- iki sonluq ---- */
function lock(b){busy=b;send.disabled=b;$('swap').setAttribute('aria-disabled',b);pw.readOnly=em.readOnly=b}
async function fling(msg){
 lock(true);card.dataset.l='weak';
 const d0=d;
 await tween(560,k=>{const q=1-(1-k)**3;pull=q||.001;sharp=q;d=mix(d0,82,q);draw()});
 if(!calm.matches){
  await nap(70);
  const s=[...pw.value],n=s.length;
  s.forEach((ch,i)=>{const p=at(tOf(i+.5,n)),e=glyph(0,$('fly'));dress(e,ch);const side=(i+.5)/n-.5;
   fly.push({e,x:p.x,y:p.y-10,vx:side*760+(Math.random()-.5)*260,vy:-1050-Math.random()*520,a:0,s:(Math.random()-.5)*900})});
 }
 pluck(196,98,.8);
 pw.value='';pull=0;sharp=.15;target=0;v=-2400;
 if(calm.matches){d=0;v=0}
 lock(false);idle();card.dataset.l='none';say(msg,'bad');pw.focus({preventScroll:true});wake();
}
async function open(waited){
 lock(true);card.dataset.l='ok';target=0;waiting();v=260;wake();pluck(294,294,.6);
 await nap(Math.max(0,850-waited));
 send.classList.remove('wait');send.textContent=T[mode].done;card.classList.add('leave');d=0;v=0;
 pluck(392,392,.9);pluck(587,587,1.1,.13);
 await tween(950,k=>{curl=Math.max(.0021,ease(k));draw()});
 const k=$('tick'),cx=card.clientWidth/2,cy=H*.42;
 k.setAttribute('d',`M${cx-22} ${cy+2}L${cx-6} ${cy+18}L${cx+24} ${cy-16}`);k.setAttribute('visibility','visible');
 await tween(320,q=>k.setAttribute('stroke-dashoffset',1-q));
 await nap(420);
 const name=em.value.split('@')[0].replace(/[._\d]+/g,' ').trim();
 $('hey').textContent='Salam, '+(name?name[0].toLocaleUpperCase('az')+name.slice(1):'dost');
 const app=$('app');app.hidden=false;app.getBoundingClientRect();app.classList.add('open');
 $('hey').focus({preventScroll:true});
}
function waiting(){send.textContent=T[mode].wait;send.classList.add('wait')}
function idle(){send.textContent=T[mode].send;send.classList.remove('wait')}
function reset(){
 $('app').classList.remove('open');$('app').hidden=true;card.classList.remove('leave');
 $('tick').setAttribute('visibility','hidden');$('tick').setAttribute('stroke-dashoffset',1);
 curl=pull=sharp=d=v=0;pw.value='';lock(false);label();judge();draw();
}
function label(){
 const t=T[mode];for(const k of['ttl','sub','ask','swap'])$(k).textContent=t[k];
 idle();document.title=t.title;form.action=t.url;$('swap').href=T[mode=='up'?'in':'up'].url;
 pw.autocomplete=mode=='up'?'new-password':'current-password';
}

/* ---- serverin cavabı ---- */
const LOST='Serverlə əlaqə alınmadı. Bir az sonra yenidən cəhd et.',STALE='Səhifə köhnəlib. Yenilə və yenidən yaz.';
let next='/';
function mailNote(t){$('emn').textContent=t;$('emn').className='note bad'}
async function ask(){
 const r=await fetch(form.action,{method:'POST',body:new FormData(form),headers:{Accept:'application/json'},credentials:'same-origin'});
 if(!/json/.test(r.headers.get('content-type')||''))return{outcome:'error',message:r.status==400?STALE:LOST};
 return r.json();
}
function stay(){lock(false);idle();judge()}
async function submit(){
 if(busy)return;
 if(!/^\S+@\S+\.\S+$/.test(em.value.trim())){mailNote('E-poçtu tam yaz, məsələn ad@example.com');em.focus();return}
 if(!pw.value){say('Əvvəlcə şifrəni yaz.','bad');pw.focus();v=500;wake();return}
 lock(true);
 // Cavab tez gələndə düymə yanıb-sönməsin deyə gözləmə halı 200 ms sonra görünür.
 let since=0;const timer=setTimeout(()=>{since=performance.now();waiting()},200);
 let a;try{a=await ask()}catch{a={outcome:'error',message:LOST}}
 clearTimeout(timer);
 const e=a.errors||{},mail=e.Email?.[0],pass=e.Password?.[0],msg=a.message||LOST;
 switch(a.outcome){
  case'success':next=a.redirectUrl||'/';return open(since?performance.now()-since:0);
  case'weakPassword':case'wrongPassword':return fling(msg);
  case'locked':if(mode=='in')return fling(msg);stay();say(msg,'bad');pw.focus({preventScroll:true});return; // girişdə blok da şifrənin rəddidir
  case'duplicateEmail':stay();mailNote(mail||msg);em.focus();return;
  case'invalid':stay();if(mail)mailNote(mail);if(pass||!mail)say(pass||msg,'bad');(mail?em:pw).focus();return;
  default:stay();say(msg,'bad');pw.focus({preventScroll:true}); // error
 }
}
function turn(m){mode=m;pw.value='';$('emn').textContent='';label();judge()}

$('form').addEventListener('submit',e=>{e.preventDefault();submit()});
// Şifrədə boşluq olmur: yazılan və ya yapışdırılan boşluqlar silinir, kursor yerində qalır.
function strip(){
 const s=pw.value,bare=t=>t.replace(/\s+/g,''),b=bare(s);
 if(b==s)return false;
 const c=bare(s.slice(0,pw.selectionStart??s.length)).length;
 pw.value=b;pw.setSelectionRange(c,c);return true;
}
pw.addEventListener('input',()=>{const cut=strip();judge();if(cut)say('Şifrədə boşluq olmur.','bad');if(!calm.matches)v+=90});
em.addEventListener('input',()=>{$('emn').textContent=''});
for(const n of['focus','blur','keyup','select'])pw.addEventListener(n,draw);
document.addEventListener('selectionchange',()=>{if(!curl)draw()});
pw.addEventListener('click',e=>{if(pw.selectionStart!=pw.selectionEnd)return;const n=pw.value.length,i=Math.max(0,Math.min(n,Math.round((e.clientX-pw.getBoundingClientRect().left-14)/stepOf(n))));pw.setSelectionRange(i,i);draw()});
$('eye').onclick=()=>{shown=!shown;pw.type=shown?'text':'password';$('eye').setAttribute('aria-pressed',shown);$('slash').style.display=shown?'none':'';draw()};
$('snd').onclick=()=>{sound=!sound;$('snd').setAttribute('aria-pressed',sound);$('wav').style.display=sound?'':'none';$('mut').style.display=sound?'none':'';if(sound)pluck(294)};
$('swap').onclick=e=>{
 if(busy){e.preventDefault();return}
 if(e.ctrlKey||e.metaKey||e.shiftKey||e.altKey)return;
 e.preventDefault();turn(mode=='up'?'in':'up');history.pushState(null,'',T[mode].url);
};
addEventListener('popstate',()=>{if(!busy)turn(location.pathname==new URL(T.in.url,location.href).pathname?'in':'up')});
addEventListener('pageshow',e=>{if(e.persisted)reset()});
$('go').onclick=()=>location.assign(next);
function size(){const c=card.getBoundingClientRect(),r=$('wrap').getBoundingClientRect();F={x:r.left-c.left,y:r.top-c.top,w:r.width,h:r.height};H=c.height;draw()}
const ro=new ResizeObserver(size);ro.observe(card);ro.observe(hint);
const told=hint.textContent;label();judge();if(told)say(told,'bad');d=target;size();
document.fonts?.ready.then(size);
}
