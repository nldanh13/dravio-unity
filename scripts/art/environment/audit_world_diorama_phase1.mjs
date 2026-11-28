
function audit(data){
 const rad=Math.PI/180,p=data.pitch*rad,y=data.yaw*rad,f=[Math.sin(y)*Math.cos(p),-Math.sin(p),Math.cos(y)*Math.cos(p)],r=[Math.cos(y),0,-Math.sin(y)],u=[Math.sin(y)*Math.sin(p),Math.cos(p),Math.cos(y)*Math.sin(p)],dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),o=data.anchors.find(a=>a.id==="Overview"),target=[o.target.x,o.target.y,o.target.z];
 const boxes=[...data.landmarks,...data.plots].map(b=>({id:b.id,points:[-1,1].flatMap(i=>[0,1].flatMap(j=>[-1,1].map(k=>{const a=b.yaw*rad,x=i*b.size.x/2,z=k*b.size.z/2;return [b.position.x+x*Math.cos(a)+z*Math.sin(a),b.position.y+j*b.size.y,b.position.z-x*Math.sin(a)+z*Math.cos(a)]}))) }));
 if(boxes.length!==25||new Set(boxes.map(b=>b.id)).size!==25)throw Error("coverage");
 function test(distance,fov,aspect,margin=0){const t=Math.tan(fov*rad/2);return boxes.map(b=>{const ok=b.points.every(q=>{const v=q.map((x,i)=>x-target[i]+distance*f[i]),d=dot(v,f);return d>=data.nearClip&&d<=data.farClip&&Math.abs(dot(v,r)/(2*d*t*aspect))<=.5-margin&&Math.abs(dot(v,u)/(2*d*t))<=.5-margin});return {id:b.id,ok}})}
 return [16/9,19.5/9,20/9].map(aspect=>{let distance=o.distance;while(distance<300&&test(distance,o.fov,aspect,.05).some(b=>!b.ok))distance+=.5;if(distance>=300)throw Error("fit not found");return {aspect,overviewInside:test(o.distance,o.fov,aspect).filter(b=>b.ok).length,overviewOutside:test(o.distance,o.fov,aspect).filter(b=>!b.ok).map(b=>b.id),max72Fov34Inside:test(72,34,aspect).filter(b=>b.ok).length,diagnosticFitDistanceAt30Fov:distance,margin:.05}});
}

import {readFileSync} from "node:fs";
const data=JSON.parse(readFileSync("Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json","utf8"));console.log(JSON.stringify(audit(data),null,2));
