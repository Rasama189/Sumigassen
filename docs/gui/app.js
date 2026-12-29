{
const $=(q,r=document)=>r.querySelector(q), $$=(q,r=document)=>[...r.querySelectorAll(q)];
const sc=$('#schermo');
const EL={Fuoco:'--fuoco',Acqua:'--acqua',Aria:'--aria',Terra:'--terra',Oscurità:'--oscurita',Luce:'--luce'};
const sub=n=>SOTTOCLASSI.find(s=>s.n===n), col=e=>`var(${EL[e]})`;

/* ---------- icone ---------- */
const IC={
Fuoco:'<path d="M12 2c1 5 6 6 6 12a6 6 0 0 1-12 0c0-3 2-4 2-7 2 1 3 2 3 4 1-2 2-5 1-9z"/>',
Acqua:'<path d="M12 2c4 6 7 9 7 13a7 7 0 0 1-14 0c0-4 3-7 7-13z"/><path d="M9 16q1 3 4 3" stroke="#fff"/>',
Aria:'<path d="M3 9h11a3 3 0 1 0-3-3M3 13h15a3 3 0 1 1-3 3M3 17h7a2 2 0 1 1-2 2" fill="none"/>',
Terra:'<path d="M2 20l6-12 4 6 3-5 7 11z"/>',
Oscurità:'<path d="M16 3a9 9 0 1 0 5 13A8 8 0 0 1 16 3z"/>',
Luce:'<circle cx="12" cy="12" r="4.5"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M19 5l-2 2M7 17l-2 2"/>',
danno:'<path d="M3 21C8 12 13 7 21 3c-3 8-8 13-18 18z"/><path d="M4 12l3-3M13 20l3-3"/>',
controllo:'<path d="M12 3v18M4 7.5l16 9M20 7.5l-16 9" fill="none"/><circle cx="12" cy="12" r="4"/>',
terreno:'<path d="M2 21h20M4 21l3-9 3 9M10 21l3-16 3 16M16 21l2-7 2 7"/>',
difesa:'<path d="M12 2l8 3v7q0 7-8 10-8-3-8-10V5z"/>',
cura:'<path d="M12 21C4 15 2 11 4 7c2-3 6-3 8 1 2-4 6-4 8-1 2 4 0 8-8 14z"/>',
ultimate:'<path d="M12 1l2.6 7.2L22 6l-4.8 6L22 18l-7.4-2.2L12 23l-2.6-7.2L2 18l4.800-6L2 6l7.400 2.200z"/>',
potenziamento:'<path d="M4 13l8-8 8 8M4 20l8-8 8 8" fill="none" stroke-width="3"/>',
evocazione:'<path d="M3 5q9 2 9 10M9 3q8 3 6 13M17 4q5 5 1 13" fill="none" stroke-width="3"/><circle cx="7" cy="19" r="2"/>',
inganno:'<path d="M3 4h11v8q0 6-5.500 7Q3 18 3 12z"/><path d="M17 7h4v7q0 5-5 7" fill="none"/>',
contromossa:'<path d="M20 19V9H6M11 3L5 9l6 6" fill="none" stroke-width="3"/>',
tempo:'<path d="M12 2c4 6 6 8 6 12a6 6 0 0 1-12 0c0-4 2-6 6-12z" fill="none"/><path d="M12 10v5l3 2" fill="none"/>',
scatto:'<path d="M3 7h9M1 12h9M3 17h9M13 5l7 7-7 7" fill="none" stroke-width="3"/>',
salto:'<path d="M12 21V5M5 12l7-8 7 8" fill="none" stroke-width="3"/>',
schiva:'<path d="M4 20q15 0 14-13M12 11l6-7 4 8" fill="none" stroke-width="3"/>',
parola:'<path d="M3 4h18v12H11l-5 5v-5H3z"/>',
pagina:'<path d="M5 2h10l4 5-2 4 2 4-1 7H5z"/><path d="M8 9h6M8 13h7M8 17h5" stroke="#fff"/>'};
const ico=(n,cl='')=>`<svg class="icona ${cl}" viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${IC[n]}</svg>`;
const tipo=t=>/Ultimate/.test(t)?'ultimate':/nel tempo/.test(t)?'tempo':/^Contro(llo)/.test(t)?'controllo':/^Danno/.test(t)?'danno':/^(Terreno|Trappola)/.test(t)?'terreno':/^Difesa/.test(t)?'difesa':/^(Cura|Purif)/.test(t)?'cura':/^(Potenz|Trasf)/.test(t)?'potenziamento':/^Evoc/.test(t)?'evocazione':/^(Inganno|Furt)/.test(t)?'inganno':/^Contromossa/.test(t)?'contromossa':'controllo';
const elIco=e=>`<span style="color:${e==='Luce'?'#b98900':col(e)}">${ico(e)}</span>`;

/* ---------- personaggi disegnati (colori: --a abito, --b ombra, --h capelli, --e elemento, --o contorno) ---------- */
const DEF=`<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>
<g id="fronte" stroke="var(--o,#15161c)" stroke-width="var(--ow,3)" stroke-linejoin="round" stroke-linecap="round">
<path d="M-24-92l-14 88h22l14-62 14 62h24l-16-90z" fill="#2b2c36"/><path d="M-40-6h26v8h-32zM12-6h26l6 8H12z" fill="#15161c"/>
<path d="M-30-172q30-12 60 0l10 62 14 42q-54 20-108 0l14-44z" fill="var(--a)"/><path d="M6-176l24 4 10 62 14 42-32 9z" fill="var(--b)" stroke="none"/>
<path d="M-30-170q-24 20-26 66l14 6q4-34 18-46z" fill="var(--a)"/><path d="M30-170q28 14 38 44l-12 12q-14-22-28-26z" fill="var(--b)"/>
<path d="M-34-112q34 10 72 0v12q-38 10-74 0z" fill="#15161c"/>
<circle cx="-48" cy="-94" r="8" fill="#f6cfae"/><circle cx="64" cy="-120" r="8" fill="#f6cfae"/>
<path d="M-22-206q0 38 22 40 22-2 22-40z" fill="#f9dcc0"/><path d="M6-168q16-6 16-38h-7q0 26-9 38z" fill="#e9b592" stroke="none"/>
<path d="M-15-196q5-4 10 0M6-196q5-4 10 0" fill="none"/><path d="M-10-194v7M11-194v7" stroke="var(--e)" stroke-width="5"/><path d="M-4-177q5 2 9 0" fill="none" stroke-width="2"/>
<path d="M-28-196q-12-40 18-48-4-10 8-14 4 8 16 8 20 6 16 28 6 14-4 28-2-16-10-22-4 10-14 12 2-8 0-12-10 14-22 12-8 0-8 8z" fill="var(--h)"/>
</g>
<g id="dietro" stroke="var(--o,#15161c)" stroke-width="var(--ow,4)" stroke-linejoin="round" stroke-linecap="round">
<path d="M-34-140L-52-6h34l18-92 20 92h36l-22-136z" fill="#2b2c36"/><path d="M-56-8h40V6h-46zM16-8h42l6 14H18z" fill="#15161c"/>
<path d="M-48-262q48-22 96 0l12 90 26 72q-84 30-172 0l24-74z" fill="var(--a)"/><path d="M8-270l40 8 12 90 26 72-52 13q-8-90-26-183z" fill="var(--b)" stroke="none"/>
<path d="M0-268v168M-52-176q52 14 108 0" fill="none" stroke-width="3"/>
<path d="M-24-216l14 24-10 18 16 26M30-150l-12 18 12 20" fill="none" stroke="var(--e)" stroke-width="5"/>
<path d="M-46-260q-42 26-50 92l24 8q8-42 30-60z" fill="var(--a)"/><path d="M46-260q44 24 60 80l-22 14q-16-36-40-50z" fill="var(--b)"/>
<path d="M-112-176l26-14 26 16 2 40-24 22-30-8-12-26z" fill="#4a3a3c"/><path d="M-104-164l16 12-6 18 18 10" fill="none" stroke="var(--e)" stroke-width="5"/>
<path d="M78-194l30-8 20 22-4 38-28 16-26-18z" fill="#4a3a3c"/><path d="M88-182l16 10-4 18 14 10" fill="none" stroke="var(--e)" stroke-width="5"/>
<path d="M-34-276q34 22 70 0l8 20q-42 26-86 0z" fill="var(--e)"/><path d="M34-262q40 6 62 40-22-6-30 0-8-22-36-30z" fill="var(--e)"/>
<path d="M-36-282q-22-52 6-76-2-18 16-22 2 10 12 12 6-14 24-12-2 10 6 16 20 6 16 32 12 20-2 50-8-6-14-2-6 14-18 12-10 8-22 0-16 2-24-10z" fill="var(--h)"/><path d="M14-366q20 30 6 84 14 0 20-2 14-30 2-50 4-26-16-32z" fill="#0003" stroke="none"/>
</g></defs></svg>`;
document.body.insertAdjacentHTML('afterbegin',DEF);
const CAPELLI={Fuoco:'#7c1f1f',Acqua:'#a9dcf5',Aria:'#eef3ea',Terra:'#4b3526',Oscurità:'#2a2035',Luce:'#f3d27a'};
const ABITO={Fuoco:['#c5362a','#8c2020'],Acqua:['#e9f3fb','#a7c6e2'],Aria:['#3a8f83','#27655f'],Terra:['#b98a55','#85602f'],Oscurità:['#43345f','#2a2040'],Luce:['#fff8e2','#e2cf9a']};
const fig=(q,e,x,y,k=1,id='')=>`<use href="#${q}" ${id?`id="${id}"`:''} transform="translate(${x} ${y}) scale(${k})" style="--a:${ABITO[e][0]};--b:${ABITO[e][1]};--h:${CAPELLI[e]};--e:${col(e)}"/>`;

/* ---------- sfondi ---------- */
const bordoFoglio=`<path fill="#fbfaf5" fill-rule="evenodd" d="M0 0h1600v900H0zM70 60l130-22 210 14 260-18 300 16 270-14 220 20 74 44-16 180 20 240-22 210-60 62-240 6-280 18-320-14-290 12-210-22-56-60 14-220-22-230z"/>
<g fill="none" stroke="#8c8d94" stroke-width="2.500"><path d="M20 120l90-70M14 170l130-104M10 240l70-56M1480 40l90 80M1450 24l140 130M1530 200l60 50M20 700l90 90M12 760l110 96M1590 690l-100 110M1594 760l-120 110M300 20l150 10M880 16l260 8M400 882l220 6M960 886l260-8"/></g>`;
const arena=(grande)=>`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none" aria-hidden="true"><defs><linearGradient id="cielo" x2="0" y2="1"><stop stop-color="#5b1a2c"/><stop offset=".55" stop-color="#e2553a"/><stop offset="1" stop-color="#ffc27a"/></linearGradient><linearGradient id="lava" x2="0" y2="1"><stop stop-color="#ffcf4a"/><stop offset="1" stop-color="#ef4a23"/></linearGradient></defs>
<path fill="url(#cielo)" d="M0 0h1600v420H0z"/><g fill="#ffb486" opacity=".55"><path d="M120 150q90-50 190-12 90-34 160 14-170 26-350-2zM1010 110q120-50 230 0 90-20 150 22-200 24-380-22z"/></g>
<path d="M500 400l210-250 46 14 44-16 50 12 230 240z" fill="#8b2f38"/><path d="M800 148l50 12 230 240H870z" fill="#6a2130"/><path d="M712 152l46 12 42-16 40 10-18 40 26 60-30 50 40 92h-46l-26-84 14-60-34-46z" fill="url(#lava)"/>
<path d="M0 400l130-150 90 60 130-90 160 180zM1600 400l-90-170-120 80-90-60-150 150z" fill="#4c1a2b"/>
<path d="M0 392h1600v508H0z" fill="url(#lava)"/><g stroke="#fff0a8" stroke-width="5" fill="none" stroke-linecap="round" opacity=".8"><path d="M60 450h130M260 430h90M1300 440h150M1180 424h70M40 560h70M1480 580h90"/></g>
<path d="M330 452l220-36 330-8 300 14 150 34 130 150 60 200-90 90H150L70 800l100-210z" fill="#3a2a33" stroke="#15161c" stroke-width="5"/><path d="M330 452l220-36 330-8 300 14 150 34 104 120-480 40-640-40z" fill="#544049"/>
<g fill="none" stroke="#22181f" stroke-width="4"><path d="M560 416l-60 130-190 26M500 546l120 110-130 220M880 410l20 150 230 40 60 280M900 560L620 656M1180 424l-50 176 270-30M1130 600l-260 120"/></g><g fill="none" stroke="#ff7a2c" stroke-width="5" opacity=".9"><path d="M640 640l70 40 30 90M1010 582l80 60-20 60M420 700l50 70"/></g>
<g stroke="#15161c" stroke-width="4"><path d="M250 560l20-190 60-34 54 40 14 190-70 34z" fill="#5e4650"/><path d="M330 336l54 40 14 190-70 34z" fill="#3c2b35"/><path d="M1240 520l10-150 50-26 44 34 10 150-58 24z" fill="#5e4650"/><path d="M1300 344l44 34 10 150-58 24z" fill="#3c2b35"/></g>
${grande||''}${bordoFoglio}</svg>`;

/* ---------- opzioni ---------- */
const OPZ={vita:['Vita dell’avversario',1],risorsa:['Risorsa dell’avversario',1],stagger:['Barra dello stagger',1],effettiN:['Effetti attivi dell’avversario',1],mappa:['Minimappa',1],numeri:['Numeri dei danni',1],nomi:['Nomi delle spell in arrivo',1],lampi:['Riduci i lampi luminosi',0]};
const opz={};for(const k in OPZ)opz[k]=!!OPZ[k][1];opz.scala=100;
try{Object.assign(opz,JSON.parse(localStorage.getItem('sumi-opz')||'{}'))}catch{}
const salva=()=>{try{localStorage.setItem('sumi-opz',JSON.stringify(opz))}catch{}};

/* ---------- slot spell ---------- */
const slot=(k,i,c={})=>`<button class="slot ${c.cl||''}" ${c.id?`id="${c.id}"`:''} style="--ec:${c.col||'var(--china)'};--r:${c.r||0}" title="${c.n||''}" aria-label="${c.n||k}"><kbd>${k}</kbd>${ico(i)}<em></em><u>${c.cd||''}</u>${c.costo?`<small>${c.costo}</small>`:''}</button>`;

/* ================= DUELLO ================= */
const MIE=[ // tasto, nome, costo, ricarica, danno (difese e terreni: costi d'esempio)
['1','Pugno di magma',15,6,50],['2','Presa fusa',25,12,30],['3','Pozza ardente',20,10,40],['4','Muro di lava',20,14,0],['Q','Corazza di basalto',25,16,0],['E','Martello di magma',30,14,90],['R','Eruzione',40,45,200],['F','Richiamo del vulcano',0,999,160]];
const ATT=[['Schegge di gelo',50,.4,10,.3],['Attacco base',25,.4,5,.3],['Lancia di brina',80,.4,10,.3],['Era glaciale',200,.3,25,.5]];
const ALLEATI=[['Kaede','Fulmine',82,64],['Bruno','Ghiaccio',58,90]];
const NEMICI={'1v1':[['Yuki','Ghiaccio']],'2v2':[['Yuki','Ghiaccio'],['Teo','Ossidiana']],'3v3':[['Yuki','Ghiaccio'],['Teo','Ossidiana'],['Mina','Vuoto']],'8v8':[['Yuki','Ghiaccio']]};
let G=null;
const nuovo=modo=>({modo,t:107,hp:512,en:455,ris:68,mana:71,stg:2,stgT:0,cd:{'2':5.2,Q:9,R:0},amb:false,sch:0,giu:false,lento:true,prox:0,att:0,fin:null,persa:false,combo:null,proxC:3,fumo:0,serie:0,scop:0,conq:.55,fuori:0,grido:'',gt:0,comboNome:''});
function duello(modo){
 G=nuovo(modo);const m=sub('Lava'),sq=modo!=='1v1',otto=modo==='8v8';
 const extra=(modo==='3v3'?fig('fronte','Aria',1180,500,.72)+fig('fronte','Terra',690,452,.62):modo==='2v2'?fig('fronte','Terra',1190,500,.72):otto?fig('fronte','Terra',1190,500,.72)+fig('fronte','Aria',610,450,.6):'')+(sq?fig('dietro','Aria',300,770,.8):'')+(modo==='3v3'||otto?fig('dietro','Acqua',1400,790,.8):'');
 sc.innerHTML=arena(`<g>${otto?'<ellipse cx="960" cy="560" rx="300" ry="70" fill="#fff" opacity=".18"/><ellipse id="zona" cx="960" cy="560" rx="300" ry="70" fill="none" stroke="#fff" stroke-width="9" pathLength="100" stroke-dasharray="55 100"/>':''}<ellipse cx="1010" cy="482" rx="80" ry="15" fill="#0006"/>${sq?'':''}${extra}<g id="nem">${fig('fronte','Acqua',1010,480,.95,'nemU')}<path id="lancia" d="M1070 392l70-130 14-8-2 18-68 128z" fill="#c9f0ff" stroke="#15161c" stroke-width="3"/></g><path id="colpo" d="M1080 330L820 520" stroke="#c9f0ff" stroke-width="16" stroke-linecap="round" opacity="0"/><ellipse cx="780" cy="742" rx="130" ry="24" fill="#0007"/>${fig('dietro','Fuoco',780,738,1)}</g>`)+`
 <div id="hud" style="position:absolute;inset:0">
 <div class="s" style="left:33cqw;top:1.6cqw;width:34cqw;text-align:center">
  <div class="foglietto" style="display:inline-flex;gap:1.6cqw;align-items:center;padding:.5cqw 2cqw">${otto?`<b class="riga" style="font-size:1.8cqw;color:var(--fuoco)">4 ${ico('pagina')}</b>`:''}<span class="tempo" id="tempo"></span>${otto?`<b class="riga" style="font-size:1.8cqw;color:var(--acqua)">${ico('pagina')} 2</b>`:''}</div>
  <div class="foglietto" id="fNem" style="margin-top:.4cqw;padding:.6cqw 1cqw .8cqw;text-align:left"><div class="riga" style="justify-content:space-between;margin-bottom:.3cqw"><b class="riga">${elIco('Acqua')} Yuki · Ghiaccio</b><span class="effetti" data-o="effettiN"><span class="male">Brucia 3</span><span>Brina 5</span></span></div>
  <div class="barra" data-o="vita" style="--c:var(--sigillo)"><i id="enB"></i><b><span id="enN"></span><span id="enP"></span></b></div>
  <div class="barra sott" data-o="risorsa" style="--c:var(--acqua);margin-top:.25cqw;width:70%"><i id="enR"></i><b><span>Mana</span></b></div>
  <div data-o="stagger" id="stg" style="margin-top:.3cqw"><div class="riga" style="gap:.3cqw"><span class="pic" id="stgT" style="width:7cqw">Stagger</span><span id="stgB" class="riga" style="gap:.3cqw;flex:1"></span></div></div></div>
  ${sq&&!otto?`<div style="position:absolute;left:47.5cqw;top:15.6cqw;width:14cqw;display:grid;gap:.5cqw">${NEMICI[modo].slice(1).map((n,i)=>`<div class="foglietto" style="padding:.4cqw .9cqw .6cqw;text-align:left"><b class="riga">${elIco(sub(n[1]).el)} ${n[0]}</b><div class="barra mini" data-o="vita" style="--c:var(--sigillo)"><i style="width:${[74,38][i]}%"></i></div></div>`).join('')}</div>`:''}
 </div>
 ${sq&&!otto?`<div class="s col" style="left:5cqw;top:17cqw;width:15cqw">${ALLEATI.slice(0,modo==='2v2'?1:2).map(a=>`<div class="foglietto" style="padding:.6cqw .9cqw"><b class="riga">${elIco(sub(a[1]).el)} ${a[0]} · ${a[1]}</b><div class="barra sott"><i style="width:${a[2]}%"></i><b><span>${a[2]}%</span></b></div><div class="barra mini" style="--c:var(--acqua);margin-top:.2cqw"><i style="width:${a[3]}%"></i></div></div>`).join('')}<span class="foglietto pic" style="padding:.3cqw .8cqw;justify-self:start"><b>G</b> cambia compagno</span></div>`:''}
 ${otto?`<div class="s foglietto" style="left:5cqw;top:14cqw;width:11cqw;padding:.8cqw 1cqw;display:grid;gap:.35cqw">${['Fulmine 90 2','Ghiaccio 44 0','Fango 71 1','Vuoto 100 0','Cenere 12 0','Ossidiana 0 0','Plasma 63 0'].map(r=>{const a=r.split(' '),v=+a[1];return `<div class="riga" style="gap:.4cqw;${v?'':'opacity:.5'}">${elIco(sub(a[0]).el)}<div class="barra mini" style="flex:1"><i style="width:${v}%"></i></div><b style="width:1.7cqw">${v?(+a[2]?a[2]+' p':''):'12s'}</b></div>`}).join('')}</div>
 <div class="s foglietto" style="left:17cqw;top:3.4cqw;width:15cqw;padding:.6cqw 1cqw .8cqw;text-align:center"><b id="conqT"></b><div class="barra mini" style="--c:var(--fuoco)"><i id="conqB"></i></div></div>`:''}
 <div class="s foglietto" data-o="mappa" id="mappa" style="right:5.4cqw;top:${otto?3.4:3.4}cqw;width:${otto?18:13}cqw;padding:.7cqw"></div>
 <div class="s" id="segnale" hidden></div><div class="s" id="combo" hidden></div><div class="s" id="grido"></div>
 <div id="basso" class="s" style="left:50%;bottom:2.2cqw;translate:-50%;transform-origin:50% 100%;display:grid;justify-items:center;gap:.5cqw">
  <div class="effetti"><span>Corazza 4</span><span class="male">Rallentato 2</span></div>
  <div class="foglietto" style="padding:.6cqw .9cqw;width:28.9cqw"><div class="barra" id="hpC"><i class="scia" id="hpS"></i><i id="hpB"></i><b><span id="hpN"></span><span id="hpP"></span></b></div><div class="barra sott" style="--c:#e07a12;margin-top:.3cqw"><i id="riB"></i><b><span>Energia</span><span id="riN"></span></b></div></div>
  <div class="riga" style="align-items:flex-end;gap:.42cqw"><div class="riga" style="gap:.3cqw;margin-right:.8cqw">${slot('Ctrl','schiva',{cl:'pic1',id:'k-Ctrl',n:'Schivata'})}${slot('Maiusc','scatto',{cl:'pic1',n:'Scatto'})}${slot('Spazio','salto',{cl:'pic1',n:'Grande salto e arrampicata'})}</div>
  ${MIE.map(s=>slot(s[0],s[0]==='F'?'ultimate':tipo(m.sp.find(p=>p[0]===s[1])[2]),{id:'k-'+s[0],n:s[1],costo:s[2],cl:s[0]==='R'?'ult':'',col:'var(--fuoco)'})).join('')}</div>
 </div></div>`;
 for(const s of MIE)$('#k-'+s[0]).onclick=()=>lancia(s[0]);$('#k-Ctrl').onclick=()=>difendi('s');
 sc.onmousedown=e=>{if(!G||e.target.closest('button'))return;if(e.button===0)base();if(e.button===2)difendi('p')};
 // Si apre a metà di una finestra di difesa, in pausa.
 G.fin={a:ATT[0],d:.4,r:.24};G.giu=false;if(sq){G.combo=2;G.cd['2']=0}
 applica();disegna();
}
const nomeCombo=()=>G.modo==='2v2'?['Tempesta vulcanica','Kaede · Fulmine']:G.modo==='3v3'?['Shock termico','Bruno · Ghiaccio']:['Tempesta vulcanica','Compagno · Fulmine'];
function applica(){for(const e of $$('[data-o]',sc))e.hidden=!opz[e.dataset.o];const b=$('#basso');if(b)b.style.transform=`scale(${opz.scala/100})`}
function num(v,x,y,c){if(!opz.numeri||!v)return;const d=document.createElement('span');d.className='num';d.style.cssText=`left:${x+Math.random()*3}cqw;top:${y}cqw;color:${c}`;d.textContent=Math.round(v);$('#hud').append(d);setTimeout(()=>d.remove(),950)}
function grida(t){G.grido=t;G.gt=1.3}
function ferisci(v){G.hp=Math.max(0,G.hp-v);num(v,45,30,'#d3222f');G.stg=G.modo==='1v1'?0:G.stg}
function colpisci(v,sp){v=Math.round(v);G.en=Math.max(0,G.en-v);num(v,62,20,'#15161c');if(sp&&v){const max=G.modo==='1v1'?4:6;if(G.stg>=max){grida('Stordito!');G.stg=0;G.scop=1}else G.stg++}}
function base(){if(G.fuori)return;if(!G.giu)return avvia();const d=[10,10,10,15,25][G.serie%5];G.serie++;colpisci(d);G.ris=Math.min(100,G.ris+10)}
function lancia(k){if(G.fuori)return;const s=MIE.find(x=>x[0]===k);if(G.cd[k]>0||(k==='F'&&G.amb))return;if(G.ris<s[2])return grida('Energia insufficiente');
 if(!G.giu)avvia();G.ris-=s[2];if(k==='F')G.amb=true;else G.cd[k]=s[3];
 if(k==='2'&&G.combo>0){grida(nomeCombo()[0]+'!');G.combo=null;G.proxC=12;colpisci(120,true);G.stg=Math.min(6,G.stg+2);return}
 grida(s[1]);colpisci(s[4],true)}
function difendi(q){if(G.fuori)return;if(!G.giu)avvia();if(!G.fin){if(G.prox<.6){G.persa=true;grida('Troppo presto')}return}
 const f=G.fin,perf=f.r<=.1;if(q==='s'){if(G.sch>0)return;G.sch=2;grida('Schivato')}
 else{if(!perf){const c=f.a[3];if(G.ris>=c)G.ris-=c;else G.hp-=c*7.5;ferisci(f.a[1]*f.a[4]);grida('Parato')}else{grida('Parata perfetta');G.scop=.5}}
 G.fin=null;G.prox=2.6}
function avvia(){G.giu=true;comandi()}
function passo(dt){
 G.t=Math.max(0,G.t-dt);for(const k in G.cd)G.cd[k]=Math.max(0,G.cd[k]-dt);G.sch=Math.max(0,G.sch-dt);G.gt=Math.max(0,G.gt-dt);G.scop=Math.max(0,G.scop-dt);G.fumo=Math.max(0,G.fumo-dt);G.mana=Math.min(100,G.mana+dt*3);
 if(G.fuori){G.fuori=Math.max(0,G.fuori-dt);if(!G.fuori){G.hp=750;grida('Di nuovo in campo')}return}
 G.conq=(G.conq+dt/8)%1.15;
 if(G.fin){G.fin.r-=dt;if(G.fin.r<=0){ferisci(G.fin.a[1]);G.ris=Math.min(100,G.ris+4);G.mana=Math.max(0,G.mana-15);G.fin=null;G.prox=2.4}}
 else if((G.prox-=dt)<=0){G.att=(G.att+1)%ATT.length;const a=ATT[G.att];if(G.persa){G.persa=false;ferisci(a[1]);G.prox=2.4}else G.fin={a,d:a[2],r:a[2]}}
 if(G.modo!=='1v1'){if(G.combo!=null){G.combo-=dt;if(G.combo<=0){G.combo=null;G.proxC=6}}else if((G.proxC-=dt)<=0&&!(G.cd['2']>0)&&G.ris>=25)G.combo=2}
 if(G.hp<=0){if(G.modo==='8v8'){G.fuori=20;G.fin=G.combo=null}else{grida('Cancellato dal foglio');G.gt=9;G.giu=false;G.finito=true;comandi()}}
 else if(G.en<=0){if(G.modo==='1v1'){grida('Vittoria!');G.gt=9;G.giu=false;G.finito=true;comandi()}else G.en=750}
}
const pct=v=>Math.max(0,v)/7.5;
function disegna(){
 const T=(i,t)=>{const e=$('#'+i);if(e&&e.textContent!==t)e.textContent=t},W=(i,w)=>{const e=$('#'+i);if(e)e.style.width=w+'%'};
 T('tempo',Math.floor(G.t/60)+':'+String(Math.floor(G.t%60)).padStart(2,'0'));
 W('hpB',pct(G.hp));W('hpS',pct(G.hp));T('hpN',Math.max(0,Math.round(G.hp))+' / 750');T('hpP',Math.round(pct(G.hp))+'%');$('#hpC').style.setProperty('--c',pct(G.hp)<30?'var(--sigillo)':'var(--china)');
 W('riB',G.ris);T('riN',Math.round(G.ris)+'');W('enB',pct(G.en));T('enN',Math.round(G.en)+' / 750');T('enP',Math.round(pct(G.en))+'%');W('enR',G.mana);
 const max=G.modo==='1v1'?4:6;$('#stgB').innerHTML=Array.from({length:max},(_,i)=>`<span style="flex:1;height:.7cqw;background:${i<G.stg?(G.stg>=max?'var(--sigillo)':'var(--china)'):'#d9d7ce'}"></span>`).join('');T('stgT',G.stg>=max?'Pronto!':'Stagger '+Math.min(G.stg,max)+'/'+max);$('#stg').style.visibility=G.stg?'visible':'hidden';
 for(const s of MIE){const e=$('#k-'+s[0]),c=G.cd[s[0]]||0;e.style.setProperty('--r',c/s[3]);$('u',e).textContent=c>0?Math.ceil(c):'';e.classList.toggle('secca',!c&&G.ris<s[2]);e.classList.toggle('oro',s[0]==='2'&&G.combo>0);if(s[0]==='F')e.classList.toggle('usata',G.amb)}
 $('#k-Ctrl').style.setProperty('--r',G.sch/2);
 const f=G.fin,sg=$('#segnale');sg.hidden=!f;
 if(f){const p=f.r/f.d,perf=f.r<=.1;sg.innerHTML=`<svg viewBox="-60 -60 120 120"><path d="M50-26L74-40 62-12z" fill="#ff2b8a" stroke="#fff" stroke-width="3"/><circle r="50" fill="#15161ce0"/><circle r="50" fill="none" stroke="#fff4" stroke-width="9"/><circle r="50" fill="none" stroke="${perf?'#fff':'#ff2b8a'}" stroke-width="10" pathLength="100" stroke-dasharray="${p*100} 100" transform="rotate(-90)"/><g fill="none" stroke="#fff" stroke-width="4.500" stroke-linejoin="round" stroke-linecap="round" transform="translate(${G.sch>0?0:-19} -4)"><path d="M-13-16l13-6 13 6v12q0 12-13 18-13-6-13-18z"/></g>${G.sch>0?'':'<g fill="none" stroke="#fff" stroke-width="4.500" stroke-linecap="round" stroke-linejoin="round" transform="translate(20 -6)"><path d="M-13 14q22 0 21-20M-1 2l9-11 8 12"/></g><text x="20" y="28" fill="#fff" font-size="10" font-weight="700" text-anchor="middle" font-family="M PLUS 1,sans-serif">Ctrl</text>'}<text x="${G.sch>0?0:-19}" y="28" fill="#fff" font-size="10" font-weight="700" text-anchor="middle" font-family="M PLUS 1,sans-serif">Destro</text></svg>${opz.nomi?`<span class="foglietto" style="position:absolute;left:50%;top:100%;translate:-50% .3cqw;padding:.1cqw .8cqw;white-space:nowrap;font-weight:700">${f.a[0]}</span>`:''}`}
 $('#colpo').setAttribute('opacity',f?(opz.lampi?.35:.95):0);$('#nem').style.opacity=G.fumo?0:1;$('#nemU').style.setProperty('--o',G.combo>0?'#ffb700':f?'#ff2b8a':'#15161c');$('#nemU').style.setProperty('--ow',G.combo>0?8:f?6:3);
 const c=$('#combo');c.hidden=!(G.combo>0);if(G.combo>0){const n=nomeCombo();c.innerHTML=`<kbd>2</kbd><span><b>${n[0]}</b>${n[1]}</span><i style="width:${G.combo*50}%"></i>`}
 T('grido',G.fuori?'Rientri tra '+Math.ceil(G.fuori):G.gt>0?G.grido:G.fumo?'Dentro la Coltre di fumo':'');
 if(G.modo==='8v8'){const q=Math.min(1,G.conq);W('conqB',q*100);T('conqT',q<1?'Conquista, ancora '+Math.ceil(8*(1-q))+' s':'Pagina presa!');$('#zona').setAttribute('stroke-dasharray',q*100+' 100')}
 if(!$('#mappa svg')||G.fumoP!==!!G.fumo){G.fumoP=!!G.fumo;$('#mappa').innerHTML=mappa()}
}
function mappa(){const o=G.modo==='8v8',pt=(x,y,c,r=4)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke="#15161c" stroke-width="1.500"/>`,pg=(x,y,c)=>`<path d="M${x-5} ${y-7}h7l4 4v10h-11z" fill="${c}" stroke="#15161c" stroke-width="1.500"/>`;
 const base='<path d="M14 20l30-10 40 4 24 14 2 44-22 22-46 6-28-18z" fill="#e3e0d6" stroke="#15161c" stroke-width="2"/><path d="M30 40l12-4 4 14-12 4zM82 54l10 2-2 14-10-2z" fill="#8c8d94"/>';
 if(G.fumo)return `<svg viewBox="0 0 120 106" width="100%">${base}<g fill="none" stroke="#3b3c44" stroke-width="7" stroke-linecap="round" opacity=".85"><path d="M20 30q40-14 80 6M16 50q50-16 92 4M22 68q40-12 80 4M34 86q26-8 54-2"/></g></svg>`;
 return `<svg viewBox="0 0 120 106" width="100%">${base}${o?pg(30,28,'#ef4a23')+pg(94,34,'#1f78d1')+pg(60,20,'#fff')+pg(62,52,'#fff')+pg(28,76,'#ef4a23')+pg(66,84,'#ef4a23')+pg(98,72,'#1f78d1')+pt(40,64,'#fff',3)+pt(24,50,'#fff',3)+pt(72,74,'#fff',3)+pt(84,42,'#d3222f',3)+pt(76,30,'#d3222f',3):''}${G.modo==='2v2'||G.modo==='3v3'?pt(38,74,'#fff')+pt(88,40,'#d3222f'):''}${G.modo==='3v3'?pt(82,78,'#fff')+pt(48,24,'#d3222f'):''}${pt(70,38,'#d3222f',5)}<path d="M58 58l7 15-7-4-7 4z" fill="#15161c" stroke="#fff" stroke-width="1.500"/></svg>${o?'<b class="riga" style="font-size:.9cqw">7 pagine · tu ne porti 1</b>':''}`}

/* ================= ALTRE SCHERMATE ================= */
const mini=(e,x,y,k=.42)=>`<g><ellipse cx="${x}" cy="${y+2}" rx="26" ry="7" fill="#15161c"/>${fig('fronte',e,x,y,k)}</g>`;
const carta=(h,st='')=>`<div class="s foglietto" style="${st}">${h}</div>`;
const V={};
V.accesso=()=>{sc.innerHTML=`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none"><path d="M1600 0v900H560q160-120 90-290T860 330 760 0z" fill="#15161c"/><g fill="#15161c"><circle cx="700" cy="60" r="14"/><circle cx="660" cy="110" r="7"/><circle cx="560" cy="700" r="12"/></g>${fig('dietro','Fuoco',1190,900,1.9)}</svg>
<div class="s" style="left:6cqw;top:7cqw;width:32cqw"><div style="font:400 7cqw/1 var(--titolo)">Sumigassen</div><p class="tit2" style="margin:1cqw 0 2.4cqw">Ogni disegno vuole vincere.</p>
<div class="col" style="width:24cqw"><div class="car" style="background:#fff">Nome utente</div><div class="car" style="background:#fff">Password</div><label class="riga"><input type="checkbox" class="tick" id="ricorda" checked> Resta collegato su questo PC</label><button class="bot rosso" data-vai="studio" style="justify-self:start">Entra</button><span class="pic">Crea un account · Password dimenticata · Italiano / English</span></div></div>`};
V.studio=()=>{const EE=['Fuoco','Acqua','Aria','Terra','Oscurità','Luce'];sc.innerHTML=`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none"><defs><linearGradient id="tr" x2="0" y2="1"><stop stop-color="#c8557a"/><stop offset="1" stop-color="#ffc58a"/></linearGradient></defs>
<path fill="#6b4a66" d="M0 0h1600v900H0z"/><path fill="#7d5876" d="M620 0h700l180 640H480z"/>
<g transform="translate(30 66) scale(.9)"><path d="M70 90h330v340H70z" fill="url(#tr)" stroke="#3b2438" stroke-width="16"/><path d="M78 340l60-50 40 30 50-70 60 60 50-30 54 60v82H78z" fill="#5d2d55"/><circle cx="290" cy="190" r="34" fill="#fff0c2"/><path d="M235 90v340M70 260h330" stroke="#3b2438" stroke-width="9"/></g>
<g fill="#4a2c33"><path d="M560 214h900v22H560zM560 396h900v22H560z"/></g><g fill="#0003"><path d="M560 236h900v14H560zM560 418h900v14H560z"/></g>
${EE.map((e,i)=>mini(e,640+i*142,210,.56)).join('')}${['Fuoco','Terra','Aria'].map((e,i)=>mini(e,1070+i*142,392,.56)).join('')}<g stroke="#15161c" stroke-width="3"><path d="M600 300h26v96h-26z" fill="#d3222f"/><path d="M628 320h22v76h-22z" fill="#fbfaf5"/><path d="M652 290h30v106h-30z" fill="#2fb59d"/><path d="M686 330l24-6 14 70-24 4z" fill="#ffb700"/><path d="M770 396q-20-60 20-70 44 6 24 70z" fill="#1f78d1"/></g><path d="M780 326q-10-50-34-60M792 326q0-50 14-70M800 330q20-30 40-34" stroke="#2f7d4f" stroke-width="7" fill="none" stroke-linecap="round"/>
<path d="M1292 452l60 48-110 164H900z" fill="#ffe9a6" opacity=".25"/><path d="M1430 700v-170l-80-90" stroke="#15161c" stroke-width="12" fill="none" stroke-linecap="round"/><path d="M1290 450l60-60 60 50-76 60z" fill="#d3222f" stroke="#15161c" stroke-width="5"/>
<path d="M440 660h1160v240H400z" fill="#9a5a3f"/><path d="M440 660h1160v26H436z" fill="#c07a52"/><path d="M780 660l420 0 60 110H720z" fill="#fbfaf5" stroke="#15161c" stroke-width="4"/><path d="M1120 690l-50 40 70 20M1160 700l-40 40" stroke="#ef4a23" stroke-width="7" fill="none" stroke-linecap="round"/>
<g stroke="#15161c" stroke-width="6" stroke-linejoin="round"><path d="M760 900q-10-210 110-250 90-30 180 0 116 44 110 250z" fill="#2f5a86"/><path d="M1000 636q150 40 160 264h-120q10-160-40-264z" fill="#1f4062" stroke="none"/><path d="M1080 690q90 10 120 60l-36 34q-50-30-90-26z" fill="#1f4062"/><circle cx="1206" cy="760" r="22" fill="#f6cfae"/><path d="M1200 750l50-90 12 6-44 92z" fill="#ffb700"/><path d="M930 640v-50h62v50q-30 18-62 0z" fill="#e9b592"/><path d="M862 560q-22-130 98-138 124 6 104 140-4 50-50 58-54 16-104 0-42-12-48-60z" fill="#3a2320"/><path d="M1000 424q80 24 62 138-4 50-50 58 20-90-12-196z" fill="#24130f" stroke="none"/></g></svg>
<nav class="s col" style="left:3cqw;top:31cqw;width:21cqw;gap:.35cqw">${[['Nuova partita','scelta',1],['Personaggi','scelta'],['Le pagine strappate','pagine'],['Negozio','negozio'],['Classifica','classifica'],['Medaglie','medaglie'],['Opzioni','opzioni']].map(v=>`<button class="foglietto" data-vai="${v[1]}" style="background:${v[2]?'var(--sigillo)':'var(--carta)'};color:${v[2]?'#fff':'inherit'};font:400 ${v[2]?2.3:1.45}cqw/1.2 var(--titolo);padding:${v[2]?.8:.42}cqw 1.3cqw;width:${v[2]?100:82}%">${v[0]}</button>`).join('')}</nav>
${carta(`<b>Leo</b> · Schizzo II<div class="barra mini" style="margin:.3cqw 0"><i style="width:64%"></i></div><b>850</b> gocce d’inchiostro`,'left:3cqw;top:2.2cqw;width:17cqw;padding:.8cqw 1.2cqw')}
${carta(`<b class="tit2">Amici</b><div>Kaede, nello studio</div><div>Bruno, in torneo</div><div class="pic">Teo, non in linea</div><button style="margin-top:.4cqw;font-weight:700;text-decoration:underline">Invita in squadra</button>`,'right:2.4cqw;bottom:2.2cqw;width:15cqw;padding:.9cqw 1.2cqw')}`};
const S={el:'Fuoco',n:'Lava',torneo:true,sel:null};
V.scelta=()=>{const s=sub(S.n),base=s.sp.filter(p=>p[1]===1),lista=S.torneo?base:s.sp,ult=p=>/^Ultimate/.test(p[2]),maxN=S.torneo?3:6;
 if(!S.sel){S.sel=new Set(lista.filter(p=>!ult(p)).slice(0,maxN).map(p=>p[0]));S.sel.add(lista.find(ult)[0])}
 const nN=lista.filter(p=>!ult(p)&&S.sel.has(p[0])).length,ok=nN===maxN;
 sc.innerHTML=`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none"><path d="M540 0h430l-80 900H440z" fill="${s.el==='Luce'?'#f1cf6b':col(s.el)}"/><path d="M600 860q90-30 260-6" stroke="#15161c" stroke-width="10" fill="none"/>${fig('fronte',s.el,690,850,2.3)}</svg>
 <div class="s" style="left:2.4cqw;top:2cqw;width:25cqw"><div class="tit" style="font-size:2.4cqw">Scegli chi disegnare</div><div class="col" style="margin-top:1cqw;gap:.55cqw">${Object.keys(EL).map(e=>`<div><b class="riga" style="gap:.4cqw">${elIco(e)} ${e}</b><div class="riga" style="gap:.35cqw;margin-top:.2cqw">${SOTTOCLASSI.filter(x=>x.el===e).map(x=>`<button class="car" data-sub="${x.n}" aria-pressed="${x.n===S.n}" style="flex:1;min-height:4.7cqw;font-weight:700;font-size:1cqw;line-height:1.15;padding:.4cqw .6cqw">${x.n}</button>`).join('')}</div></div>`).join('')}</div></div>
 <div class="s" style="left:35cqw;top:2cqw;width:21.5cqw;color:${s.el==='Luce'?'inherit':'#fff'}"><div class="tit" style="font-size:2.9cqw">${s.n}</div><div style="font-weight:600">${s.ruolo}</div></div>
 <div class="s" style="right:2.4cqw;top:2cqw;width:37cqw"><div class="riga" style="justify-content:space-between"><span class="riga"><button class="car" data-tor="1" aria-pressed="${S.torneo}" style="width:auto">Torneo</button><button class="car" data-tor="" aria-pressed="${!S.torneo}" style="width:auto">Duello singolo</button></span><b>${nN} di ${maxN} + ultimate</b></div>
 <div class="scorri" style="max-height:42.5cqw;margin-top:.7cqw;display:grid;grid-template-columns:${S.torneo?'1fr':'1fr 1fr'};gap:.4cqw">${lista.map(p=>`<button class="car" data-sp="${p[0]}" aria-pressed="${S.sel.has(p[0])}"><span class="riga" style="align-items:flex-start">${ico(tipo(p[2]))}<span><b>${p[0]}</b> <span class="pic">${p[2]}${S.torneo?'':' · turno\u00a0'+p[1]}</span>${S.torneo?`<br>${p[3]}`:''}</span></span></button>`).join('')}</div>
 <div class="riga" style="justify-content:space-between;margin-top:.8cqw"><span class="pic">Risorsa: <b>${s.ris}</b><br>L’arena si scopre dopo la scelta</span><button class="bot rosso" data-vai="ingresso" ${ok?'':'disabled style="opacity:.4"'}>Pronto</button></div></div>`;
 for(const b of $$('[data-sub]',sc))b.onclick=()=>{S.n=b.dataset.sub;S.sel=null;V.scelta()};
 for(const b of $$('[data-tor]',sc))b.onclick=()=>{S.torneo=!!b.dataset.tor;S.sel=null;V.scelta()};
 for(const b of $$('[data-sp]',sc))b.onclick=()=>{const p=s.sp.find(x=>x[0]===b.dataset.sp),y=$('.scorri',sc).scrollTop;if(ult(p)){for(const q of lista)if(ult(q))S.sel.delete(q[0]);S.sel.add(p[0])}else if(S.sel.has(p[0]))S.sel.delete(p[0]);else if(nN<maxN)S.sel.add(p[0]);V.scelta();$('.scorri',sc).scrollTop=y}};
V.ingresso=()=>{const tr=['M300 480l120-90 80 40 110-90 130 140','M620 460l170-230 40 14 40-14 190 230','M1060 460l100-120 80 40 90-60 70 140','M300 520q500-60 1080 0','M360 600l-60 130h1000l-70-140q-430-70-870 10z','M520 600l60 120M820 570l-20 160M1060 590l60 130','M430 600v-120l50-20 40 24v110M1130 580v-110l44-18 36 24v108'];
 sc.innerHTML=`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none"><path fill="#9a5a3f" d="M0 0h1600v900H0z"/><g stroke="#85492f" stroke-width="6"><path d="M0 130h1600M0 380h1600M0 640h1600M0 830h1600"/></g><path d="M214 116h1200v700H214z" fill="#0004"/><path d="M200 100h1200v700H200z" fill="#fbfaf5"/>
 <g class="appare" style="animation-delay:4s"><path d="M240 140h1120v320H240z" fill="#f7a070"/><path d="M620 460l170-230 40 14 40-14 190 230z" fill="#8b2f38"/><path d="M790 230l40 14 40-14 10 90-30 140h-40l-16-140z" fill="#ffcf4a"/><path d="M240 455h1120v305H240z" fill="#ef4a23"/><path d="M360 600l-60 130h1000l-70-140q-430-70-870 10z" fill="#544049"/></g>
 ${tr.map((d,i)=>`<path class="tratto" pathLength="1" d="${d}" style="animation-delay:${.2+i*.55}s"/>`).join('')}
 <g class="tuffo"><ellipse rx="60" ry="12" cy="4" fill="#15161c"/>${fig('fronte',sub(S.n).el,0,0,.9)}</g>
 <g class="mano"><path d="M0 0l60 90 26-14-66-88z" fill="#ffb700" stroke="#15161c" stroke-width="5"/><path d="M40 70q40-30 90 0l80 60-60 90q-70-10-100-60z" fill="#f6cfae" stroke="#15161c" stroke-width="6"/><path d="M190 120l400 330-120 200L130 220z" fill="#2f5a86" stroke="#15161c" stroke-width="6"/></g></svg>
 ${carta('<span class="tit2">Tutti hanno scelto</span>','left:39cqw;top:1.2cqw;padding:.6cqw 1.6cqw')}<div class="s" style="right:2cqw;bottom:1.6cqw"><button class="bot" data-vai="duello">Al combattimento</button></div>`};
const I={t:47,m:null,bene:true};
V.intermedia=()=>{const l=sub('Lava').sp,car=l.filter(p=>p[1]===2),su=l.filter(p=>p[1]===3),an=l.find(p=>p[0]==='Cataclisma');
 const c=(p,x)=>`<button class="car" data-m="${p[0]}" aria-pressed="${I.m===p[0]}"><span class="riga" style="align-items:flex-start">${ico(tipo(p[2]))}<span><b>${p[0]}</b> <span class="pic">${x||p[2]}</span><br>${p[3]}</span></span></button>`;
 const nomi=['Leo','Aiko','Teo','Mina','Kaede','Rin','Bruno','Bot Carta','Yuki','Sara','Dario','Bot Gomma','Nora','Ivo','Elio','Bot Riga'],vinti=[0,2,4,6,8,10,12,14];
 sc.innerHTML=`<div class="s" style="left:2.4cqw;top:2cqw;width:38cqw"><div class="tit">Quarti di finale</div><svg class="fig" viewBox="0 0 420 405" style="width:38cqw;margin-top:1cqw" font-family="M PLUS 1,sans-serif" font-size="10.500">${nomi.map((n,i)=>{const y=8+i*25,v=vinti.includes(i);return `<text x="0" y="${y+4}" ${v?'font-weight="700"':'fill="#8a8b92" text-decoration="line-through"'}>${n}</text><path d="M66 ${y}h22" stroke="#15161c" stroke-width="${v?2.5:1}"/>`}).join('')}${[[88,8,25,8],[178,20.5,50,4],[268,45.5,100,2],[358,95.5,200,1]].map(([x,y0,st,n],j)=>Array.from({length:n},(_,i)=>{const s0=st,y=y0+i*st*2;return `<path d="M${x} ${y}v${s0}M${x} ${y+s0/2}h${j<3?24:20}" stroke="#15161c" stroke-width="${j?1.300:2}" fill="none"/>${j===0?`<text x="${x+27}" y="${y+s0/2+4}" font-weight="700" fill="${i===0?'#d3222f':'#15161c'}">${nomi[i*2]}</text><path d="M${x+60} ${y+s0/2}h30" stroke="#15161c" stroke-width="1.300"/>`:j<3?`<path d="M${x+24} ${y+s0/2}h66" stroke="#15161c" stroke-width="1.300"/>`:''}`}).join('')).join('')}</svg>
 <div class="car riga" style="margin-top:.8cqw;width:36cqw;justify-content:space-between"><span><b>Ottavi finiti.</b> I quarti partono allo scadere</span><button style="font-weight:700;text-decoration:underline">Rivedi il match di Teo</button></div></div>
 <div class="s" style="left:42cqw;top:0;bottom:0;width:15cqw;background:var(--terra);color:#fff;padding:2cqw 1.2cqw"><div class="tit2">Il prossimo</div><svg class="fig" viewBox="-80 -270 160 280" style="width:100%">${fig('fronte','Terra',0,0,1)}</svg><div class="tit" style="font-size:2.1cqw">Teo</div><b>Ossidiana</b><p style="font-size:1cqw;line-height:1.35;margin-top:.5cqw">Guerriero pesante, tra mischia e distanza. Il tuo Fuoco batte la sua Terra: +15%.</p></div>
 <div class="s" style="right:2.4cqw;top:1.6cqw;width:39cqw"><div class="riga" style="justify-content:space-between"><span class="tit">Aggiungi una spell</span><span class="tempo" id="cd60">0:47</span></div>
 <div class="col" style="margin-top:.8cqw;gap:.75cqw;font-size:1.12cqw"><b>Sbloccate in questo turno</b>${car.map(p=>c(p)).join('')}<b class="riga">Anticipo per aver vinto bene: medaglia Incolume, Oro</b>${su.map(p=>c(p)).join('')}<b>Scommessa: niente scelta in semifinale</b>${c(an,'Ultimate superiore anticipata')}</div>
 <div class="riga" style="margin-top:1.4cqw;gap:.5cqw"><span class="pic" style="white-space:nowrap">Il tuo set</span>${['Pugno di magma','Presa fusa','Muro di lava'].map((n,i)=>slot(i+1,tipo(l.find(p=>p[0]===n)[2]),{n,col:'var(--fuoco)'})).join('')}${I.m&&I.m!=='Cataclisma'?slot(4,tipo(l.find(p=>p[0]===I.m)[2]),{n:I.m,col:'var(--fuoco)',cl:'oro'}):'<span class="slot" style="border-style:dashed!important;opacity:.5"></span>'}${slot('R','ultimate',{cl:'ult'+(I.m==='Cataclisma'?' oro':''),col:'var(--fuoco)',n:'Ultimate'})}<span class="pic">Clicca una<br>spell per<br>scambiarla</span></div></div>`;
 for(const b of $$('[data-m]',sc))b.onclick=()=>{I.m=b.dataset.m;V.intermedia()}};
V.risultati=()=>{sc.innerHTML=`<svg class="sfondo" viewBox="0 0 1600 900" preserveAspectRatio="none"><path d="M0 0h760q-70 140 10 300t-60 330 30 270H0z" fill="#d3222f"/>${fig('fronte','Fuoco',360,860,2.5)}</svg>
 <div class="s" style="left:3cqw;top:2cqw;color:#fff"><div style="font:400 6.4cqw/1 var(--titolo)">Vittoria</div><b style="font-size:1.4cqw">Ottavi superati in 0:52</b></div>
 <div class="s" style="left:52cqw;top:4.5cqw;width:44cqw;font-size:1.25cqw"><div class="tit">Tre medaglie</div><div class="col" style="margin-top:1cqw">${['Incolume','Lampo','Gran finale'].map(n=>MEDAGLIE.find(m=>m[0]===n)).map(m=>`<div class="car riga">${med(m[2])}<span style="flex:1"><b class="tit2">${m[0]}</b><br>${m[1]}</span><b>+${CRE[m[2]]}</b></div>`).join('')}</div>
 <table style="margin-top:1.4cqw;font-size:1.25cqw"><tr><td>Turno superato</td><td style="text-align:right">+20</td></tr><tr><td>Medaglie</td><td style="text-align:right">+${CRE.Oro+CRE.Argento+CRE.Bronzo}</td></tr><tr><td><b>Gocce d’inchiostro</b></td><td style="text-align:right"><b>+${20+CRE.Oro+CRE.Argento+CRE.Bronzo}</b></td></tr></table>
 <p style="margin-top:1cqw">Hai vinto bene: puoi scegliere anche tra le spell del rango superiore.</p><div class="riga"><button class="bot rosso" data-vai="intermedia">Potenzia</button><button class="bot">Guarda un match</button></div></div>`};
const CRE={Bronzo:5,Argento:10,Oro:20,Leggendaria:50},MC={Bronzo:'#b8733a',Argento:'#a9b0ba',Oro:'#e8a900',Leggendaria:'#6b3aa8'};
const med=l=>`<svg viewBox="0 0 40 40" style="width:3.2cqw;flex:none" aria-label="${l}"><path d="M20 2l5 5 7-1 1 7 5 6-5 5 0 8-7 0-6 6-6-6-7 0 0-8-5-5 5-6 1-7 7 1z" fill="${MC[l]}" stroke="#15161c" stroke-width="2.500"/><path d="M12 26q4-12 16-14-3 10-16 14z" fill="#fff"/></svg>`;
const foglio=(t,s,h)=>{sc.innerHTML=`<div class="s" style="left:3cqw;right:3cqw;top:2cqw;display:flex;justify-content:space-between;align-items:center"><span><span class="tit">${t}</span> <span class="pic" style="margin-left:1cqw">${s}</span></span><button class="bot" data-vai="studio">Studio</button></div><div class="s scorri" style="left:3cqw;right:2cqw;top:7.6cqw;bottom:1.6cqw;padding-right:1cqw">${h}</div>`};
V.medaglie=()=>foglio('Medaglie','56 in tutto, 4 segrete',[...new Set(MEDAGLIE.map(m=>m[3]))].map(g=>`<div class="tit2" style="margin:.6cqw 0">${g}</div><div style="display:grid;grid-template-columns:repeat(4,1fr);gap:.6cqw">${MEDAGLIE.filter(m=>m[3]===g).map((m,i)=>{const se=g==='Segrete';return `<div class="car riga" style="${i%3===2||se?'opacity:.55':''}">${med(m[2])}<span><b>${se?'Segreta':m[0]}</b><br><span class="pic">${se?'Si scopre solo ottenendola':m[1]}</span></span></div>`}).join('')}</div>`).join(''));
V.classifica=()=>foglio('Classifica 1v1','Il matchmaking cerca avversari della tua lega',`<div style="display:grid;grid-template-columns:1fr 1.2fr;gap:3cqw"><div class="col" style="gap:.4cqw">${['Capolavoro','Colore','Inchiostro','Carboncino','Matita','Schizzo','Scarabocchio'].map((n,i)=>`<div class="riga" style="padding:1.35cqw 1.2cqw;width:${58+i*7}%;background:${n==='Schizzo'?'var(--sigillo)':'var(--china)'};color:#fff"><b class="tit2">${n}</b>${n==='Schizzo'?'<span style="margin-left:auto">Tu: II, 64 punti</span>':''}</div>`).join('')}</div><table style="font-size:1.45cqw"><tr><th>Posto</th><th>Nome</th><th>Sottoclasse</th><th>Punti</th></tr>${[['1','Rin','Vuoto',98],['2','Dario','Fango',91],['3','Nora','Plasma',83],['4','Yuki','Ghiaccio',77],['5','Leo','Lava',64],['6','Elio','Cenere',52],['7','Sara','Fulmine',40]].map(r=>`<tr style="${r[1]==='Leo'?'font-weight:800':''}">${r.map(c=>`<td>${c}</td>`).join('')}</tr>`).join('')}</table></div>`);
V.negozio=()=>foglio('Negozio','850 gocce · niente di ciò che compri ti rende più forte',`<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:1cqw">${[['Lava, forgia notturna','Aspetto','Fuoco',600],['Ghiaccio, festa d’inverno','Aspetto','Acqua',600],['Fulmine, corriere','Aspetto','Aria',450],['Ossidiana, scacchiera','Aspetto','Terra',450],['Prisma, vetrata','Aspetto','Luce',900],['Ombra, teatro','Aspetto','Oscurità',900],['Miniatura dorata','Studio','Luce',300],['Miniatura di pietra','Studio','Terra',200]].map(p=>`<div class="car" style="padding:0;overflow:hidden"><svg viewBox="-100 -230 200 170" style="width:100%;display:block;background:${col(p[2])}">${fig('fronte',p[2],0,20,1)}</svg><div style="padding:.6cqw .9cqw"><b>${p[0]}</b><div class="riga" style="justify-content:space-between"><span class="pic">${p[1]}</span><b>${p[3]}</b></div></div></div>`).join('')}</div>`);
V.opzioni=()=>{foglio('Opzioni','Le modifiche valgono subito nel duello',`<div style="display:grid;grid-template-columns:1fr 1fr;gap:3cqw"><div class="col"><b class="tit2">Cosa vedo in combattimento</b>${Object.keys(OPZ).map(k=>`<label class="car riga" style="justify-content:space-between;cursor:pointer">${OPZ[k][0]}<input type="checkbox" class="tick" id="o-${k}" ${opz[k]?'checked':''}></label>`).join('')}</div>
 <div class="col"><b class="tit2">Grandezza</b><label class="car">Interfaccia di combattimento: <b id="scV">${opz.scala}%</b><br><input type="range" id="o-scala" min="80" max="120" step="5" value="${opz.scala}" style="width:100%;accent-color:#15161c"></label><b class="tit2">Lingua</b><div class="riga"><span class="car" style="background:var(--china);color:#fff">Italiano</span><span class="car">English</span></div><b class="tit2">Tasti</b><div class="car" style="display:grid;grid-template-columns:1fr auto 1fr auto;gap:.3cqw 1cqw">${TASTI.map(t=>`<span>${t[0]}</span><b>${t[1]}</b>`).join('')}</div><button class="bot" data-vai="duello" style="justify-self:start">Prova nel duello</button></div></div>`);
 for(const k in OPZ)$('#o-'+k).onchange=e=>{opz[k]=e.target.checked;salva()};$('#o-scala').oninput=e=>{opz.scala=+e.target.value;$('#scV').textContent=opz.scala+'%';salva()}};
V.duello=()=>duello('1v1');V.squadra=()=>duello(V.sq||'3v3');V.pagine=()=>duello('8v8');

/* ---------- navigazione ---------- */
const NAV=[['duello','Duello 1v1'],['squadra','Squadra'],['pagine','Pagine strappate 8v8'],['studio','Studio'],['scelta','Scelta'],['ingresso','Ingresso nel foglio'],['intermedia','Tra un turno e l’altro'],['risultati','Vittoria'],['medaglie','Medaglie'],['classifica','Classifica'],['negozio','Negozio'],['opzioni','Opzioni'],['accesso','Accesso']];
const NOTE={
duello:['**Guarda a sinistra del personaggio:** il cerchio è la finestra di difesa. Tasto destro per parare, Ctrl per schivare.','**Prova i tasti:** 1, 2, 3, 4, Q, E per le spell, R per l’ultimate, F per la spell ambientale, clic sinistro per l’attacco base.','**Rallentatore:** a velocità reale la finestra dura 0,4 secondi. Al primo giro lascialo acceso.'],
squadra:['**La combo è la striscia oro a destra:** premi 2 prima che si consumi.','**Compagni a sinistra,** con vita e risorsa. Gli altri avversari a destra, sotto la minimappa.'],
pagine:['**In alto le pagine delle due squadre,** accanto il conteggio della conquista.','**A sinistra i sette compagni:** elemento, vita, pagine portate o attesa per il rientro.','**La minimappa è più grande** e mostra pagine e portatori.'],
studio:['**La stanza occupa tutto lo schermo.** Il menu è fatto di foglietti e resta sempre visibile.','**Il foglio sulla scrivania** diventa l’arena quando comincia la partita.'],
scelta:['**Torneo:** tre spell di base più l’ultimate. **Duello singolo:** sei spell e un’ultimate tra tutte e dodici.','**Ci sono tutte le 18 sottoclassi** con le spell del documento.'],
ingresso:['**Sei secondi, uguali per tutti.** I tratti sono neutri e il colore dell’elemento arriva per ultimo.','**Nel frattempo il gioco carica l’arena,** quindi non serve una schermata di attesa.'],
intermedia:['**Tre blocchi:** a che punto è il torneo, contro chi vai, cosa aggiungi.','**Chi ha vinto bene** vede anche le spell del turno successivo.'],
risultati:['**Prima l’esito, poi le medaglie, poi i crediti.** Il pulsante rosso porta alla scelta successiva.'],
medaglie:['**Le segrete** mostrano solo che esistono.'],classifica:['**Sette leghe,** con classifiche separate per 1v1 e squadre.'],negozio:['**Prezzo e contenuto sempre visibili,** senza casse a sorpresa.'],
opzioni:['**Ogni informazione sull’avversario ha il suo interruttore.** Spegnine una e torna al duello: sparisce davvero.'],accesso:['**Nel prototipo i campi sono solo disegnati:** non si scrive e non si invia nulla.']};
const TASTI=[['Muoversi','W A S D'],['Attacco base','Clic sinistro'],['Parata','Clic destro'],['Schivata','Ctrl'],['Scatto','Maiusc'],['Salto e arrampicata','Spazio'],['Cambia avversario','Tab'],['Cambia compagno','G'],['Spell normali','1 2 3 4 Q E'],['Ultimate','R'],['Spell ambientale','F'],['Spell su di sé','Alt'],['Richiesta di combo','V']];
let ora='duello';
function vai(n,h=true){if(!V[n])n='duello';ora=n;G=null;sc.onmousedown=null;V[n]();if(h&&location.hash!=='#'+n)location.hash=n;
 $('#linguette').innerHTML=NAV.map(([k,t])=>`<button data-vai="${k}" aria-current="${k===n}">${t}</button>`).join('');
 $('#nota').innerHTML=NOTE[n].map(t=>`<p>${t.replace(/\*\*(.+?)\*\*/g,'<b>$1</b>')}</p>`).join('');comandi()}
function comandi(){const c=$('#comandi'),b=[];const add=(t,f,p)=>b.push([t,f,p]);
 if(G){if(G.finito)add('Ricomincia',()=>{const m=G.modo;duello(m);comandi()});else add(G.giu?'Pausa':'Comincia il combattimento',()=>{G.giu=!G.giu;comandi();sc.focus({preventScroll:true})});
  add('Rallentatore',()=>{G.lento=!G.lento;comandi()},G.lento);
  if(ora==='squadra')for(const m of ['2v2','3v3'])add(m,()=>{V.sq=m;duello(m);comandi()},G.modo===m);
  if(ora==='pagine')add('Vieni eliminato',()=>{G.hp=0;G.giu=true;comandi()});
  add('Coltre di fumo',()=>{G.fumo=4;G.giu=true;comandi()});add('Vita al 25%',()=>{G.hp=187;disegna()})}
 if(ora==='ingresso')add('Rivedi l’animazione',()=>V.ingresso());
 if(sc.requestFullscreen)add('Schermo intero',()=>sc.requestFullscreen().catch(()=>{}));
 c.innerHTML=b.map(([t,,p])=>`<button ${p===undefined?'':`aria-pressed="${p}"`}>${t}</button>`).join('');$$('button',c).forEach((e,i)=>e.onclick=b[i][1])}
document.addEventListener('click',e=>{const v=e.target.closest('[data-vai]');if(v&&!v.disabled)vai(v.dataset.vai)});
addEventListener('hashchange',()=>{const h=location.hash.slice(1);if(V[h]&&h!==ora)vai(h,false)});
sc.addEventListener('contextmenu',e=>{if(G)e.preventDefault()});
sc.addEventListener('keydown',e=>{if(!G||e.repeat||e.altKey||e.metaKey)return;const k=e.key.toUpperCase();if(e.key==='Control'){difendi('s');e.preventDefault()}else if(!e.ctrlKey&&MIE.some(s=>s[0]===k)){lancia(k);e.preventDefault()}});
let pr=performance.now();
function giro(n){const dt=Math.min(.05,(n-pr)/1000);pr=n;if(G&&G.giu){passo(dt*(G.lento?.25:1));if(G)disegna()}if(ora==='intermedia'&&I.t>0){I.t-=dt;const e=$('#cd60');if(e)e.textContent='0:'+String(Math.ceil(I.t)).padStart(2,'0')}requestAnimationFrame(giro)}

/* ---------- parti del documento ---------- */
$('#stati').innerHTML=[['Pronta','Icona piena, costo in basso',{costo:25}],['In ricarica','L’inchiostro si ritira, con i secondi',{costo:25,r:.6,cd:8}],['Senza risorsa','Icona sbiadita, costo in rosso',{costo:25,cl:'secca'}],['Da combo','Bordo oro, solo se funziona davvero',{costo:25,cl:'oro'}],['Già usata','Per la spell ambientale',{cl:'usata'}]].map(([t,d,c])=>`<figure>${slot('2','controllo',{...c,col:'var(--fuoco)'}).replace('<button','<div').replace('</button>','</div>')}<figcaption><b>${t}</b><br>${d}</figcaption></figure>`).join('');
$('#colori').innerHTML=[['Carta','#fbfaf5',0],['China','#15161c',1],['Sigillo','#d3222f',1],['Difesa','#ff2b8a',0],['Combo','#ffb700',0],['Fuoco','#ef4a23',0],['Acqua','#1f78d1',1],['Aria','#2fb59d',0],['Terra','#a56a2c',1],['Oscurità','#6b3aa8',1],['Luce','#ffe9a6',0]].map(c=>`<div style="background:${c[1]};color:${c[2]?'#fff':'#15161c'}"><b>${c[0]}</b>${c[1]}</div>`).join('');
const DOVE=['Non mostrato','Non mostrato','Segnale di difesa','Segnale di difesa e icona in basso','Icona in basso','Icona in basso','Contorno dell’avversario','Riquadro dei compagni','Barra in basso','Icona grande in basso','Ultima icona a destra, solo se l’arena è del tuo elemento','Non mostrato','Simbolo sopra il personaggio, visibile agli alleati'];
$('#tasti').innerHTML=TASTI.map((t,i)=>`<tr><td>${t[0]}</td><td><b>${t[1]}</b></td><td>${DOVE[i]}</td></tr>`).join('');
vai(location.hash.slice(1)||'duello',false);requestAnimationFrame(giro);
}
