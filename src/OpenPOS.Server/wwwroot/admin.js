const pages={
overview:["Server Overview","Monitor the central point-of-sale server and connected store systems."],
registers:["Register Lanes","View lane connectivity and register assignment."],
cashiers:["Cashiers & Sessions","Review cashier accounts and active sessions."],
transactions:["Transactions","Inspect transaction processing and recent activity."],
services:["Server Services","Review the status of OpenPOS background services."],
database:["Database","Inspect database configuration and connectivity."],
sync:["Synchronization","Monitor register synchronization and queued updates."],
logs:["Event Log","Review server events and diagnostic messages."],
settings:["Server Settings","Configure the server instance and network endpoints."]
};
const content=document.getElementById("page-content");
function panel(title,body){return '<div class="panel"><div class="panel-head">'+title+'</div><div class="panel-body">'+body+'</div></div>'}
function property(label,value){return '<div class="property"><span>'+label+'</span><b>'+value+'</b></div>'}
function table(headers,rows){return '<table class="grid-table"><thead><tr>'+headers.map(x=>'<th>'+x+'</th>').join('')+'</tr></thead><tbody>'+rows.map(row=>'<tr>'+row.map(x=>'<td>'+x+'</td>').join('')+'</tr>').join('')+'</tbody></table>'}
function render(page){
 const [title,desc]=pages[page]||pages.overview;
 document.getElementById('page-title').textContent=title;
 document.getElementById('page-desc').textContent=desc;
 document.getElementById('crumb-page').textContent=title;
 document.querySelectorAll('[data-page]').forEach(el=>el.classList.toggle('selected',el.dataset.page===page));
 if(page==='overview'){
  content.innerHTML='<div class="notice"><b>Development instance:</b> This console is a visual administration shell. Live metrics and management actions will appear when the server services are connected.</div><div class="stats"><div class="stat"><div class="stat-label">REGISTER LANES</div><div class="stat-value">—</div><div class="stat-note">Awaiting configuration</div></div><div class="stat"><div class="stat-label">ACTIVE CASHIERS</div><div class="stat-value">—</div><div class="stat-note">Awaiting authentication service</div></div><div class="stat"><div class="stat-label">TRANSACTIONS TODAY</div><div class="stat-value">—</div><div class="stat-note">No live data source</div></div><div class="stat"><div class="stat-label">SERVER STATUS</div><div class="stat-value" style="font-size:19px">STARTING</div><div class="stat-note">Health endpoint available</div></div></div><div class="columns">'+panel('SERVER INFORMATION',property('Product','OpenPOS Server')+property('Version','0.1.0')+property('Environment','Development')+property('Platform',navigator.platform||'Unknown')+property('Console','Local administration UI'))+panel('SERVICE SUMMARY',property('HTTP API','<span class="state">Available</span>')+property('Database','<span class="state warn">Not configured</span>')+property('Register gateway','<span class="state warn">Not configured</span>')+property('Synchronization','<span class="state warn">Not configured</span>'))+'</div>'+panel('RECENT SERVER EVENTS',table(['TIME','LEVEL','SOURCE','MESSAGE'],[['—','INFO','Console','Administration console loaded'],['—','INFO','API','Health endpoint registered'],['—','WARN','Database','Database provider not configured']]));
 }else{
  const titles={registers:'REGISTER LANES',cashiers:'CASHIER SESSIONS',transactions:'RECENT TRANSACTIONS',services:'SERVER COMPONENTS',database:'DATABASE CONFIGURATION',sync:'SYNCHRONIZATION QUEUE',logs:'EVENT LOG',settings:'INSTANCE CONFIGURATION'};
  const rows={registers:[['—','Not configured','—','Awaiting register service']],cashiers:[['—','No sessions','—','Authentication service pending']],transactions:[['—','No transactions','—','Transaction storage pending']],services:[['HTTP API','Available','Development','Health endpoint active'],['Database provider','Not configured','—','No provider selected'],['Register gateway','Not configured','—','Not implemented'],['Sync worker','Not configured','—','Not implemented']],database:[['Provider','Not configured'],['Connection','Not configured'],['Schema','Not initialized']],sync:[['—','—','No queued updates','Sync worker pending']],logs:[['—','INFO','Console','Administration console loaded'],['—','INFO','API','Health endpoint registered'],['—','WARN','Database','Database provider not configured']],settings:[['Instance name','OpenPOS Server'],['Version','0.1.0'],['Environment','Development'],['Configuration','appsettings.json']]};
  const heads={registers:['LANE','STATUS','CASHIER','DETAILS'],cashiers:['USER','STATUS','LANE','DETAILS'],transactions:['TIME','STATUS','TOTAL','DETAILS'],services:['COMPONENT','STATUS','ENVIRONMENT','DETAILS'],database:['SETTING','VALUE'],sync:['REGISTER','LAST SYNC','QUEUE','STATUS'],logs:['TIME','LEVEL','SOURCE','MESSAGE'],settings:['PROPERTY','VALUE']};
  content.innerHTML='<div class="notice">This section is currently a development placeholder. Values shown are not live operational data.</div>'+panel(titles[page]||title,table(heads[page]||['ITEM','STATUS'],rows[page]||[]));
 }
}
document.querySelectorAll('[data-page]').forEach(el=>el.addEventListener('click',()=>render(el.dataset.page)));
document.getElementById('refresh').addEventListener('click',()=>{render(document.querySelector('.nav-item.selected')?.dataset.page||'overview');});
document.getElementById('help').addEventListener('click',()=>alert('OpenPOS Server Administration 0.1.0\nDevelopment console.'));
function tick(){document.getElementById('clock').textContent=new Date().toLocaleString(undefined,{hour12:false});}
tick();setInterval(tick,1000);render('overview');
