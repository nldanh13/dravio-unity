
function build(layout,terrain){
 const rad=Math.PI/180,V=(x,y,z)=>({x,y,z}),add=(a,b)=>V(a.x+b.x,a.y+b.y,a.z+b.z),groups=[];
 const P=(shape,name,x,y,z,w,h,d,material,rz=0)=>({shape,name,position:V(x,y,z),size:V(w,h,d),material,rz}),B=(...a)=>P("box",...a),E=(...a)=>P("sphere",...a),C=(...a)=>P("cylinder",...a);
 function arch(x,z,w,h,d,material,broken=false){
  const p=[],radius=w*.36,thick=w*.15,leg=h-radius-thick*.65;
  for(const s of [-1,1])p.push(B("Pier_"+x+"_"+s,x+s*radius,leg/2,z,thick,leg,d,material));
  for(let i=0;i<9;i++){if(broken&&i>=3&&i<=5)continue;const a=(i+.5)*Math.PI/9;p.push(B("Arch_"+x+"_"+i,x+radius*Math.cos(a),leg+radius*Math.sin(a),z,radius*Math.PI/9*1.15,thick,d,material,a/rad+90));}return p;
 }
 const G=(id,parts,max=0,optional=false)=>groups.push({id,parts,max,optional});
 const nest=[];for(let i=0;i<12;i++){const a=i*Math.PI/6;nest.push(E("Stone_"+i,1.68*Math.cos(a),.25,1.68*Math.sin(a),.9,.5,.9,"WarmRock"));}
 for(const [i,x,z] of [[0,-.6,0],[1,.5,.4],[2,0,-.6],[3,.7,-.45],[4,-.6,.6]])nest.push(E("Egg_"+i,x,.65,z,.68,1.1,.68,i%2?"Ivory":"Sand",i%2?12:-9));
 G("LM_DragonNest",nest);
 G("LM_SunArchway",[...arch(0,0,7.1,7.75,1.5,"WarmRock"),E("SunDisc",0,7.05,-.84,1.1,1.1,.22,"Gold"),...Array.from({length:3},(_,i)=>B("Step_"+i,0,.08+i*.09,-1.0+i*.25,4.4,.16+i*.18,.43,"WarmRock"))]);
 G("LM_CherryBlossom",[C("Trunk",0,2.6,0,1.65,5.2,1.65,"Wood"),...Array.from({length:7},(_,i)=>{const a=i*Math.PI*2/7;return E("Crown_"+i,2.5*Math.cos(a),6.1+(i%3)*.55,2.5*Math.sin(a),4.5,3.3,4.3,"Cherry");})]);
 G("LM_GreenhouseTower",[B("StoneBase",0,.35,0,3.65,.7,4.0,"WarmRock"),E("GlassDome",0,2.15,0,3.65,3.1,4.0,"GlassProxy"),...[-1,1].flatMap(x=>[-1,1].map(z=>B("TowerPost_"+x+"_"+z,x*1.25,4.45,z*1.35,.32,7.3,.32,"Wood"))),B("Deck",0,5.7,0,3.55,.45,3.9,"Wood"),B("CanvasRoof_L",-.8,8.2,0,2.1,.24,4.2,"Canvas",25),B("CanvasRoof_R",.8,8.2,0,2.1,.24,4.2,"Canvas",-25)],1.5);
 G("LM_SanctuaryCottage",[B("Foundation",0,.2,0,6.9,.4,4.6,"WarmRock"),B("Walls",0,1.8,0,6.6,3.1,4.3,"Wood"),B("RoofLeft",-1.7,4.05,0,4.25,.35,5.1,"Roof",30),B("RoofRight",1.7,4.05,0,4.25,.35,5.1,"Roof",-30),B("Chimney",1.8,4.7,1.0,.85,2.5,.85,"WarmRock"),B("Door",0,1.22,-2.18,1.3,2.3,.13,"Gold"),...[-1,1].map(x=>B("Window_"+x,x*2,1.95,-2.2,1.15,1.25,.16,"Gold"))],1.25);
 G("LM_LotusPond",[E("WaterBasin",0,.45,0,10.4,.7,8.7,"Water"),...Array.from({length:14},(_,i)=>{const a=i*Math.PI/7;return E("Rim_"+i,5.15*Math.cos(a),.55,4.35*Math.sin(a),1.35,.8,1.2,"WarmRock");}),...[[0,-2],[2,1],[-2,1.7]].map(([x,z],i)=>E("Lotus_"+i,x,.91,z,1.1,.24,1,"Cherry")),B("Pier",4.35,.85,-1.25,2,.35,2,"Wood")],.75);
 G("LM_MangroveDock",[B("Deck",0,1,0,3.8,.4,3.8,"Wood"),...[-1,1].flatMap(x=>[-1,1].map(z=>B("Post_"+x+"_"+z,x*1.55,1.6,z*1.55,.25,3.2,.25,"Wood"))),B("CanopyLeft",-.8,3.5,0,2.35,.2,4,"Canvas",20),B("CanopyRight",.8,3.5,0,2.35,.2,4,"Canvas",-20)],1.25);
 const coral=[];for(let i=0;i<8;i++){const a=i*Math.PI/4,x=5.7*Math.cos(a),z=4.6*Math.sin(a);coral.push(E("CoralCluster_"+i,x,1.1,z,1.2,2.2,1.2,"Coral"));}G("LM_CoralSanctuary",coral,0,true);
 G("LM_CrystalShrine",[C("ShrineBase",0,.35,0,3.7,.7,3.7,"Abyss"),C("CrystalCore",0,2.1,0,1.3,3.5,1.3,"Crystal"),E("CrystalTip",0,4,0,1.1,1.1,1.1,"Crystal"),...[-1,1].map(x=>C("CrystalSide_"+x,x*1.2,1.4,.6,.85,2.3,.85,"Crystal",x*17))],1.25);
 const sails=[];for(const s of [-1,1]){const x=s*3.8,z=3.9;sails.push(C("Mast_"+s,x,2.4,z,.34,4.8,.34,"Wood"));for(let j=0;j<4;j++){const a=(j*90+25)*rad;sails.push(B("Sail_"+s+"_"+j,x+.69*Math.cos(a),3.9+.69*Math.sin(a),z-.22,1.15,.43,.13,"Canvas",a/rad));}}
 G("LM_WindmillOutpost",sails);
 G("LM_TwinSkyIslands",[]); // umbrella landmark; terrain and bridge already present
 G("LM_AstralPortal",[...arch(0,0,5,6.3,1.3,"Ivory"),B("PortalCore",0,2.4,0,.9,4.4,.25,"Crystal")],3);
 G("LM_RuinedGates",[...arch(-4,0,6,6,1.4,"Slate",true),...arch(4,2,5.4,5.5,1.2,"Slate",true),B("FallenPier",0,.6,-3,4.6,1.2,1.25,"Slate")]);
 function aabb(part,origin,dx=0,dz=0){
  const a=part.rz*rad,c=Math.abs(Math.cos(a)),s=Math.abs(Math.sin(a)),rx=(c*part.size.x+s*part.size.y)/2,ry=(s*part.size.x+c*part.size.y)/2,rz=part.size.z/2,centre=add(origin,add(part.position,V(dx,0,dz)));
  return {min:V(centre.x-rx,centre.y-ry,centre.z-rz),max:V(centre.x+rx,centre.y+ry,centre.z+rz)};
 }
 function hits(b,p){
  if(b.max.y<=p.position.y-.01||b.min.y>=p.position.y+p.size.y+2)return false;
  const a=p.yaw*rad,c=Math.cos(a),s=Math.sin(a),hx=(b.max.x-b.min.x)/2,hz=(b.max.z-b.min.z)/2,dx=(b.min.x+b.max.x)/2-p.position.x,dz=(b.min.z+b.max.z)/2-p.position.z,w=p.size.x/2+.15,d=p.size.z/2+.15;
  return Math.abs(dx)<hx+Math.abs(c)*w+Math.abs(s)*d&&Math.abs(dz)<hz+Math.abs(s)*w+Math.abs(c)*d&&Math.abs(dx*c-dz*s)<w+Math.abs(c)*hx+Math.abs(s)*hz&&Math.abs(dx*s+dz*c)<d+Math.abs(s)*hx+Math.abs(c)*hz;
 }
 const built=[],held=[],offsets=[],warnings=[];
 for(const g of groups){
  const l=layout.landmarks.find(x=>x.id===g.id),o=l.position;
  const inside=b=>b.min.x>=o.x-l.size.x/2-1e-5&&b.max.x<=o.x+l.size.x/2+1e-5&&b.min.z>=o.z-l.size.z/2-1e-5&&b.max.z<=o.z+l.size.z/2+1e-5&&b.min.y>=o.y-1e-5&&b.max.y<=o.y+l.size.y+1e-5;
  const score=(dx,dz)=>g.parts.map(part=>{const b=aabb(part,o,dx,dz);return {part,inside:inside(b),hits:layout.plots.filter(p=>hits(b,p)).map(p=>p.id)};});
  const candidates=[];for(let x=-g.max;x<=g.max+.001;x+=.25)for(let z=-g.max;z<=g.max+.001;z+=.25){const rows=score(x,z);candidates.push({x,z,rows,bad:rows.filter(r=>!r.inside||r.hits.length)});}
  candidates.sort((a,b)=>a.bad.length-b.bad.length||Math.hypot(a.x,a.z)-Math.hypot(b.x,b.z)||a.x-b.x||a.z-b.z);
  const c=candidates[0],bad=c.bad.map(r=>({part:r.part.name,inside:r.inside,plots:r.hits}));
  if(bad.length&&!g.optional){held.push({id:g.id,reason:"mandatory proxy group does not fit; withheld",bad});built.push({id:g.id,zone:l.zone,position:o,parts:[]});continue;}
  const parts=c.rows.filter(r=>r.inside&&!r.hits.length).map(r=>({...r.part,position:add(r.part.position,V(c.x,0,c.z))}));
  if(bad.length)warnings.push({id:g.id,omitted:bad});
  if(c.x||c.z)offsets.push({id:g.id,x:c.x,z:c.z});
  built.push({id:g.id,zone:l.zone,position:o,parts});
 }
 const support=layout.plots.map(p=>{
  const m=terrain.meshes.find(m=>m.name===p.id+"_Support");if(!m)throw Error("missing ledge");
  const poly=m.vertices.slice(0,16),a=p.yaw*rad,c=Math.cos(a),s=Math.sin(a);
  function inside(x,z){let yes=false;for(let i=0,j=poly.length-1;i<poly.length;j=i++){const a=poly[i],b=poly[j];if((a.z>z)!==(b.z>z)&&x<(b.x-a.x)*(z-a.z)/(b.z-a.z)+a.x)yes=!yes;}return yes;}
  const ok=[-1,1].every(i=>[-1,1].every(j=>{const x=i*p.size.x/2,z=j*p.size.z/2;return inside(x*c+z*s+p.position.x-m.position.x,-x*s+z*c+p.position.z-m.position.z);}));
  return {id:p.id,allFourCornersOnLedge:ok,heightDelta:m.position.y-p.position.y};
 });
 const collisions=[];for(const g of built)for(const part of g.parts)for(const p of layout.plots)if(hits(aabb(part,g.position),p))collisions.push({landmark:g.id,part:part.name,plot:p.id});
 if(collisions.length||built.length!==13||new Set(built.map(b=>b.id)).size!==13||support.length!==12||support.some(s=>!s.allFourCornersOnLedge||s.heightDelta!==0))throw Error("unexpected collision or support");
 return {version:1,landmarks:built,report:{landmarkAnchors:built.length,nonemptyLandmarks:built.filter(x=>x.parts.length).length,proxyParts:built.reduce((s,g)=>s+g.parts.length,0),held,offsets,warnings,plotSupport:support,remainingComponentPlotOverlaps:collisions,scope:"landmark proxy components only; conservative rotated bounding boxes and plot OBB; .15m side pad and 2m above plot; bridge, terrain, waterfall, plot-plot, support under landmarks and depth occlusion not audited"}};
}

import {readFileSync,writeFileSync} from "node:fs";
const read=p=>JSON.parse(readFileSync(p,"utf8"));const out=process.argv[2];if(!out)throw Error("Usage: node build_world_diorama_phase1c.mjs <new-json>");const a=build(read("Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json"),read("Assets/Dravio/Environment/WorldDiorama/Phase1bTerrain.json"));writeFileSync(out,JSON.stringify({version:1,landmarks:a.landmarks})+"\n",{flag:"wx"});console.log(JSON.stringify(a.report,null,2));
