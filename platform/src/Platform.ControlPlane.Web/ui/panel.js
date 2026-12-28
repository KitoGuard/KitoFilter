'use strict';
const $=id=>document.getElementById(id), audience=document.documentElement.dataset.audience;
let session=null, selectedCustomer=null, currentView=audience==='Customer'?'runtime':'customers';
const keys=new Map();
const make=(tag,cls,text)=>{const e=document.createElement(tag);if(cls)e.className=cls;if(text!==undefined)e.textContent=text;return e;};
const show=(id,visible)=>$(id).classList.toggle('hidden',!visible);
const csrfName=audience==='Customer'?'KF-CMP-CSRF':'KF-CAP-CSRF';
const csrf=()=>document.cookie.split('; ').find(c=>c.startsWith(csrfName+'='))?.split('=').slice(1).join('=')||'';
async function request(path,method='GET',body=null,key=null){
 const headers={};if(body!==null)headers['Content-Type']='application/json';if(method==='POST')headers['X-CSRF-Token']=decodeURIComponent(csrf());if(key)headers['Idempotency-Key']=key;
 const r=await fetch(path,{method,credentials:'same-origin',headers,body:body===null?undefined:JSON.stringify(body)});const data=await r.json();
 if(!r.ok&&!data.operationId&&!('databaseReady' in data))throw new Error(data.error||`Backend returned ${r.status}`);return data;
}
function message(text,error=false,detail=''){const box=$('result');box.replaceChildren(make('div','',text));if(detail)box.append(make('small','',detail));box.classList.toggle('error',error);show('result',true);}
function roles(...names){return !!session?.grants?.some(g=>names.includes(g.role));}
function view(name){currentView=name;['runtime','customers','audit'].forEach(v=>show(v+'View',v===name));document.querySelectorAll('[data-view]').forEach(b=>b.classList.toggle('active',b.dataset.view===name));}
async function health(){try{const h=await request('/api/v1/health');$('healthLabel').textContent=h.status.replaceAll('-',' ');$('healthDot').className='dot '+(h.databaseReady?'ready':'blocked');}catch(e){$('healthLabel').textContent=e.message;$('healthDot').className='dot blocked';}}
async function loadSession(){try{session=await request('/api/v1/session');}catch{session=null;}show('loginCard',!session);show('workspace',!!session);show('logout',!!session);$('sessionLabel').textContent=session?session.login+' · '+session.audience:'No active session';show('runtimeTab',audience==='Customer');show('customersTab',audience==='Central');if(session){$('pageTitle').textContent=audience==='Customer'?'Runtime & operator controls':'Customer & license authority';view(currentView);await refresh();}}
async function operation(op){const fingerprint=JSON.stringify(op);let key=keys.get(fingerprint);if(!key){key=Array.from(crypto.getRandomValues(new Uint8Array(16)),x=>x.toString(16).padStart(2,'0')).join('');keys.set(fingerprint,key);}
 let receipt;try{receipt=await request('/api/v1/operations','POST',op,key);}catch(e){message(e.message,true,'Retained idempotency key: '+key+'. Do not assume the change applied.');throw e;}
 const pending=receipt.state==='SavedPending'||receipt.state==='Pending';const failed=['Failed','Rejected','InDoubt'].includes(receipt.state);
 message(`${receipt.state}: ${receipt.code}`,failed,`Operation ${receipt.operationId} · ${receipt.durable?'receipt is DB-backed':'completion NOT durable'}${pending?' · runtime activation is still pending':''}`);
 if(receipt.state==='Succeeded'){keys.delete(fingerprint);}
 if(receipt.oneTimeLicenseKey){$('licenseKey').value=receipt.oneTimeLicenseKey;show('oneTimeKey',true);}return receipt;
}
async function locked(form,fn){const buttons=[...form.querySelectorAll('button')];buttons.forEach(b=>b.disabled=true);try{await fn();}catch(e){message(e.message,true);}finally{buttons.forEach(b=>b.disabled=false);}}
async function loadRuntime(){const data=await request('/api/v1/runtime');$('scopeLabel').textContent=data.scope?`Customer ${data.scope.customerId} · Installation ${data.scope.installationId}`:'Runtime is not attached';const parent=$('features');parent.replaceChildren();
 if(!data.features.length)parent.append(make('p','empty','No product modules are currently loaded.'));
 for(const f of data.features){const card=make('article','card'),title=make('div','section-title'),heading=make('div');heading.append(make('p','eyebrow',f.featureId+' · '+f.moduleName+' '+f.moduleVersion),make('h2','',f.displayName));title.append(heading,make('span','badge',f.hostAvailable?'Host services attached':'Host services unavailable'));card.append(title);
 const scroll=make('div','table-scroll'),table=make('table'),thead=make('thead'),hr=make('tr');['Setting','Configuration / persistence','Effective value','Activation / apply','Change'].forEach(t=>hr.append(make('th','',t)));thead.append(hr);table.append(thead);const tb=make('tbody');
 for(const s of f.settings){const row=make('tr'),saved=make('td','',s.savedValue??'∅');saved.append(make('small','',s.isPersisted?`Persisted r${s.persistedRevision}`:`DB save NOT confirmed · last confirmed r${s.persistedRevision??0}`),make('small','',s.lastPersistenceResult??'No persistence confirmation'));row.append(make('td','',s.settingKey),saved,make('td','',s.effectiveValue??'Not acknowledged'));
 const state=make('td');state.append(make('span','badge '+(s.isEffective?'effective':'pending'),s.isEffective?'Owner acknowledged':s.pendingActivation),make('small','',`saved r${s.savedRevision} / effective r${s.effectiveRevision}`),make('small','',s.lastApplyResult??'Never applied'));row.append(state);
 const cell=make('td'),input=make('input'),button=make('button','quiet','Save');input.value=s.savedValue??'';input.setAttribute('aria-label','New '+s.settingKey);const descriptor=f.descriptors.find(d=>d.settingKey===s.settingKey);input.maxLength=descriptor?.maxLength??4096;button.disabled=!roles('CustomerAdmin')||!f.hostAvailable;
 button.addEventListener('click',async()=>{button.disabled=true;try{await operation({kind:'SaveSetting',featureId:f.featureId,settingKey:s.settingKey,value:input.value,expectedRevision:s.savedRevision});await loadRuntime();}catch(e){message(e.message,true);}finally{button.disabled=!roles('CustomerAdmin')||!f.hostAvailable;}});cell.append(input,button);row.append(cell);tb.append(row);}
 table.append(tb);scroll.append(table);card.append(scroll);parent.append(card);}
 $('noticeForm').querySelector('button').disabled=!roles('CustomerAdmin','CustomerOperator');
}
async function loadCustomers(){const customers=await request('/api/v1/customers'),parent=$('customers');parent.replaceChildren();if(!customers.length)parent.append(make('p','empty','No customers registered.'));
 for(const c of customers){const button=make('button','customer-button'+(selectedCustomer?.customerId===c.customerId?' selected':''),c.displayName);button.append(make('span','',`#${c.customerId} · ${c.status}`));button.addEventListener('click',async()=>{selectedCustomer=c;await loadCustomers();await loadCustomer();});parent.append(button);}
 $('customerForm').querySelector('button').disabled=!roles('CentralOwner');$('installationForm').querySelector('button').disabled=!roles('CentralOwner')||!selectedCustomer;$('licenseForm').querySelector('button').disabled=!roles('CentralOwner','LicenseManager')||!selectedCustomer;
}
async function loadCustomer(){if(!selectedCustomer)return;$('customerTitle').textContent=selectedCustomer.displayName;$('scopeLabel').textContent='Selected customer #'+selectedCustomer.customerId;
 const installations=await request(`/api/v1/customers/${selectedCustomer.customerId}/installations`);$('installations').replaceChildren();$('licenseInstallation').replaceChildren();
 if(!installations.length)$('installations').append(make('p','empty','No installations registered.'));
 for(const i of installations){const e=make('div','installation',i.displayName+' · '+i.status);e.append(make('code','',i.installationId));$('installations').append(e);const option=make('option','',i.displayName);option.value=i.installationId;$('licenseInstallation').append(option);}
 const licenses=await request(`/api/v1/customers/${selectedCustomer.customerId}/licenses`);$('licenses').replaceChildren();
 if(!licenses.length)$('licenses').append(make('p','empty','No installation-bound licenses issued.'));
 for(const l of licenses){const row=make('div','license-row'),info=make('div');info.append(make('strong','',`License #${l.licenseId} · ${l.status}`),make('p','',`Expires ${l.expiresAtUtc} · ${l.entitlements.join(', ')}`),make('code','',l.installationId));const button=make('button','quiet','Revoke');button.disabled=l.status==='Revoked'||!roles('CentralOwner','LicenseManager');button.addEventListener('click',async()=>{if(!confirm('Revoke this installation license? Feature mutations will be denied after revocation.'))return;button.disabled=true;try{await operation({kind:'RevokeLicense',licenseId:l.licenseId});await loadCustomer();}catch(e){message(e.message,true);button.disabled=false;}});row.append(info,button);$('licenses').append(row);}
}
async function loadAudit(){const items=await request('/api/v1/audit');$('auditRows').replaceChildren();for(const a of items){const row=make('tr');[a.atUtc,a.action,a.outcome,a.operationId??'—'].forEach(t=>row.append(make('td','',t)));$('auditRows').append(row);}if(!items.length){const row=make('tr'),td=make('td','muted','No audit records in this authorized scope.');td.colSpan=4;row.append(td);$('auditRows').append(row);}}
async function refresh(){await health();if(!session)return;try{if(currentView==='runtime')await loadRuntime();else if(currentView==='customers'){await loadCustomers();await loadCustomer();}else await loadAudit();}catch(e){message(e.message,true);}}
$('loginForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{try{await request('/api/v1/session','POST',{login:$('login').value,password:$('password').value});await loadSession();message('Authenticated. Data is read from the backend.');}finally{$('password').value='';}});});
$('logout').addEventListener('click',async()=>{try{await request('/api/v1/logout','POST',{});session=null;show('oneTimeKey',false);$('licenseKey').value='';await loadSession();}catch(e){message(e.message,true);}});
$('refresh').addEventListener('click',refresh);document.querySelectorAll('[data-view]').forEach(b=>b.addEventListener('click',async()=>{view(b.dataset.view);await refresh();}));
$('noticeForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{const r=await operation({kind:'SendNotice',value:$('notice').value});if(r.state==='Succeeded')$('notice').value='';});});
$('customerForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{await operation({kind:'CreateCustomer',displayName:$('customerName').value});await loadCustomers();});});
$('installationForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{if(!selectedCustomer)throw new Error('Select a customer first.');await operation({kind:'RegisterInstallation',customerId:selectedCustomer.customerId,displayName:$('installationName').value});await loadCustomer();});});
$('stepUpForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{try{const r=await request('/api/v1/session/step-up','POST',{password:$('stepPassword').value});message(r.status);}finally{$('stepPassword').value='';}});});
$('licenseForm').addEventListener('submit',e=>{e.preventDefault();locked(e.currentTarget,async()=>{if(!selectedCustomer)throw new Error('Select a customer first.');const expiry=$('licenseExpiry').value;if(!expiry)throw new Error('Set a UTC expiry.');show('oneTimeKey',false);$('licenseKey').value='';await operation({kind:'IssueLicense',customerId:selectedCustomer.customerId,installationId:$('licenseInstallation').value,expiresAtUtc:expiry+':00Z',entitlements:$('entitlements').value.split(',').map(s=>s.trim()).filter(Boolean)});await loadCustomer();});});
health().then(loadSession);setInterval(health,60000);
