const fs=require('fs'),assert=require('assert/strict'),path=require('path');
const {JSDOM,VirtualConsole}=require(process.env.PSIDE_JSDOM||'jsdom');
const root=path.resolve(__dirname,'..'),fixtures=path.resolve(process.argv[2]||path.join(root,'verification/results'));
const errors=[],vc=new VirtualConsole();vc.on('jsdomError',err=>errors.push(String(err)));
const dom=new JSDOM(fs.readFileSync(path.join(root,'snapshot-inspector.html'),'utf8'),{runScripts:'dangerously',virtualConsole:vc});
const w=dom.window,d=w.document;let count=0;
const check=(value,label)=>{assert(value,label);count++;console.log('PASS '+label);};
async function load(data){const raw=JSON.stringify(data);Object.defineProperty(d.querySelector('#picker'),'files',{configurable:true,value:[{name:'synthetic-fixture.json',size:raw.length,text:async()=>raw}]});d.querySelector('#picker').dispatchEvent(new w.Event('change'));await new Promise(resolve=>setImmediate(resolve));}
(async()=>{
 const names=JSON.parse(fs.readFileSync(path.join(fixtures,'fixture-names.json'),'utf8'));
 await load(names);check(!d.querySelector('#results').hidden,'current raw schema with additive names opens');
 check(d.querySelector('#rats').textContent.includes('f.45a')&&d.querySelector('#rats').textContent.includes('m.48$a'),'rat table displays exact homebred and purchased labels');
 check(d.querySelector('#cards').textContent.includes('2 matched (available)'),'snapshot summary shows naming availability and matched count');
 const search=d.querySelector('#search');search.value='m.48$a';search.dispatchEvent(new w.Event('input'));
 check(d.querySelectorAll('#items option').length===1&&d.querySelector('#raw').textContent.includes('"psliName": "m.48$a"'),'PSLI labels are searchable and raw naming metadata stays inspectable');
 check(!d.querySelector('details[open]'),'inspector details remain collapsed on import');
 const malicious=JSON.parse(JSON.stringify(names)),rat=malicious.inventoryItems.find(r=>r.psliIdentityStatus==='matched');rat.psliName='<img src=x onerror=alert(1)>';
 await load(malicious);check(d.querySelector('#rats').textContent.includes('<img src=x')&&!d.querySelector('#rats img'),'identifier markup is rendered as literal text');
 const old=JSON.parse(fs.readFileSync(path.join(fixtures,'fixture-raw.json'),'utf8'));await load(old);
 check(!d.querySelector('#results').hidden&&d.querySelector('#cards').textContent.includes('Not included'),'older raw snapshots without naming block remain supported');
 const missing=JSON.parse(JSON.stringify(names));missing.psli.status='unavailable';missing.psli.matchedCurrentRats=0;
 for(const item of missing.inventoryItems)if(item.identifier==='rat'){item.psliIdentityStatus='registry_unavailable';item.psliName=null;item.psliIdentity=null;}
 await load(missing);check(d.querySelector('#cards').textContent.includes('0 matched (unavailable)')&&d.querySelector('#rats').textContent.includes('registry_unavailable'),'unavailable names remain explicit without hiding raw inventory');
 if(process.argv[3]){await load(JSON.parse(fs.readFileSync(process.argv[3],'utf8')));check(!d.querySelector('#results').hidden,'optional local legacy snapshot opens');}
 check(errors.length===0,'inspector interactions produce no script or stylesheet errors');
 console.log('INSPECTOR CHECKS PASSED: '+count);w.close();
})().catch(err=>{console.error(err.stack,errors);w.close();process.exitCode=1;});
