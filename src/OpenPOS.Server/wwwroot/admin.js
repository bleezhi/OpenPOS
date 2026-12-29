const pages={
 overview:["Server Overview","Monitor the central point-of-sale server and connected store systems."],
 registers:["Register Lanes","Create stores, provision tills and generate one-time pairing credentials."],
 cashiers:["Cashiers & Sessions","Review cashier accounts and active sessions."],
 transactions:["Transactions","Inspect transaction processing and recent activity."],
 services:["Server Services","Review the status of OpenPOS background services."],
 database:["Database","Inspect database configuration and connectivity."],
 sync:["Synchronization","Monitor register synchronization and queued updates."],
 logs:["Event Log","Review server events and diagnostic messages."],
 settings:["Server Settings","Configure the server instance and network endpoints."]
};
const content=document.getElementById("page-content");
let token=sessionStorage.getItem("openpos_admin_token")||"";
let currentPage="overview";
const esc=v=>String(v??"").replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
async function api(path,options={}) {
 const headers={"Content-Type":"application/json",...(options.headers||{})};
 if(token) headers.Authorization="Bearer "+token;
 const response=await fetch(path,{...options,headers});
 const raw=await response.text(); let data={};
 try{data=raw?JSON.parse(raw):{}}catch{data={message:raw}}
 if(!response.ok) throw new Error(data.error||data.title||data.message||("HTTP "+response.status));
 return data;
}
function panel(title,body,actions=""){return '<div class="panel"><div class="panel-head">'+title+actions+'</div><div class="panel-body">'+body+'</div></div>'}
function table(headers,rows){return '<table class="grid-table"><thead><tr>'+headers.map(x=>'<th>'+x+'</th>').join("")+'</tr></thead><tbody>'+rows.map(row=>'<tr>'+row.map(x=>'<td>'+x+'</td>').join("")+'</tr>').join("")+'</tbody></table>'}
function notice(text,kind="info"){return '<div class="notice '+kind+'">'+esc(text)+'</div>'}
function field(label,name,placeholder="",type="text"){return '<label class="field"><span>'+label+'</span><input name="'+name+'" type="'+type+'" placeholder="'+esc(placeholder)+'" required></label>'}
function setMessage(id,msg,ok=false){const el=document.getElementById(id);if(el){el.textContent=msg;el.className=ok?"form-message success":"form-message error";}}
function loginView(){
 content.innerHTML=panel("ADMINISTRATOR SIGN IN",'<form id="login-form" class="form-grid">'+field("USERNAME","username","admin")+field("PASSWORD","password","Administrator password","password")+'<div class="form-actions"><button class="button primary" type="submit">SIGN IN</button><span id="login-message" class="form-message"></span></div></form>')+notice("Sign in with the administrator account created during first-run setup.");
 document.getElementById("login-form").addEventListener("submit",async e=>{e.preventDefault();const fd=new FormData(e.currentTarget);try{const result=await api("/api/v1/auth/login",{method:"POST",body:JSON.stringify({username:fd.get("username"),password:fd.get("password")})});token=result.accessToken;sessionStorage.setItem("openpos_admin_token",token);render(currentPage);}catch(err){setMessage("login-message",err.message);}});
}
function tokenPanel(reg){
 return '<div class="credential-box"><div class="credential-title">REGISTER CREATED — SAVE THESE CREDENTIALS NOW</div>'+ '<div><small>REGISTER ID</small><code>'+esc(reg.id)+'</code><button class="button copy" data-copy="'+esc(reg.id)+'">COPY ID</button></div><div><small>ONE-TIME REGISTRATION TOKEN</small><code>'+esc(reg.registrationToken)+'</code><button class="button copy" data-copy="'+esc(reg.registrationToken)+'">COPY TOKEN</button></div>'+ '<p>The token is shown only once and becomes invalid after the device successfully pairs. Store it securely.</p></div>';
}
async function registersView(){
 if(!token){loginView();return;}
 content.innerHTML=notice("Loading register management…");
 try{
  const [stores,registers]=await Promise.all([api("/api/v1/admin/stores"),api("/api/v1/admin/registers")]);
  const options=stores.map(s=>'<option value="'+esc(s.id)+'">'+esc(s.code)+" — "+esc(s.name)+'</option>').join("");
  const storeForm='<form id="store-form" class="form-grid two">'+field("STORE CODE","code","STORE01")+field("STORE NAME","name","Main Street Store")+'<label class="field wide"><span>ADDRESS (OPTIONAL)</span><input name="address" placeholder="Street, city"></label><div class="form-actions wide"><button class="button primary">CREATE STORE</button><span id="store-message" class="form-message"></span></div></form>';
  const registerForm=stores.length?'<form id="register-form" class="form-grid two"><label class="field"><span>STORE</span><select name="storeId" required>'+options+'</select></label>'+field("REGISTER CODE","code","SCO01")+field("REGISTER NAME","name","Self Checkout 01")+'<label class="field"><span>DEVICE TYPE</span><select name="deviceType"><option value="self-checkout">Self-checkout</option><option value="register">Standard register</option></select></label><div class="form-actions wide"><button class="button primary">CREATE & GENERATE TOKEN</button><span id="register-message" class="form-message"></span></div></form>':notice("Create a store before provisioning a register.","warning");
  const rows=registers.map(r=>[esc(r.code),esc(r.name),esc(r.deviceType),esc(r.store?.name||"—"),r.isActive?"<span class='state'>ACTIVE</span>":"INACTIVE",esc(r.lastSeenAt||"Never")]);
  content.innerHTML=panel("STORE MANAGEMENT",storeForm)+panel("PROVISION A REGISTER",registerForm)+ '<div id="new-credentials"></div>'+panel("REGISTER DIRECTORY",rows.length?table(["CODE","REGISTER","TYPE","STORE","STATUS","LAST SEEN"],rows):'<div class="empty">No registers have been created yet.</div>','<button class="button" id="reload-registers">↻ Refresh</button>');
  document.getElementById("store-form").addEventListener("submit",async e=>{e.preventDefault();const fd=new FormData(e.currentTarget);try{await api("/api/v1/admin/stores",{method:"POST",body:JSON.stringify({code:fd.get("code"),name:fd.get("name"),address:fd.get("address")||null})});setMessage("store-message","Store created.",true);await registersView();}catch(err){setMessage("store-message",err.message);}});
  const rf=document.getElementById("register-form");if(rf)rf.addEventListener("submit",async e=>{e.preventDefault();const fd=new FormData(rf);try{const reg=await api("/api/v1/admin/registers",{method:"POST",body:JSON.stringify({storeId:fd.get("storeId"),code:fd.get("code"),name:fd.get("name"),deviceType:fd.get("deviceType")})});document.getElementById("new-credentials").innerHTML=panel("PAIRING CREDENTIALS",tokenPanel(reg));document.querySelectorAll("[data-copy]").forEach(b=>b.addEventListener("click",async()=>{await navigator.clipboard.writeText(b.dataset.copy);b.textContent="COPIED";}));setMessage("register-message","Register created successfully.",true);const updated=await api("/api/v1/admin/registers");const t=updated.map(r=>[esc(r.code),esc(r.name),esc(r.deviceType),esc(r.store?.name||"—"),r.isActive?"<span class='state'>ACTIVE</span>":"INACTIVE",esc(r.lastSeenAt||"Never")]);const panelBody=t.length?table(["CODE","REGISTER","TYPE","STORE","STATUS","LAST SEEN"],t):'<div class="empty">No registers.</div>';const directory=document.querySelectorAll(".panel")[2];if(directory)directory.querySelector(".panel-body").innerHTML=panelBody;}catch(err){setMessage("register-message",err.message);}});
  document.getElementById("reload-registers").addEventListener("click",registersView);
 }catch(err){if(err.message.includes("401")||err.message.toLowerCase().includes("unauthorized")){token="";sessionStorage.removeItem("openpos_admin_token");loginView();}else content.innerHTML=notice("Could not load register management: "+err.message,"warning");}
}
function render(page){
 currentPage=page;const [title,desc]=pages[page]||pages.overview;
 document.getElementById("page-title").textContent=title;document.getElementById("page-desc").textContent=desc;document.getElementById("crumb-page").textContent=title;
 document.querySelectorAll("[data-page]").forEach(el=>el.classList.toggle("selected",el.dataset.page===page));
 if(page==="registers"){registersView();return;}
 if(page==="overview"){content.innerHTML=notice("OpenPOS Server administration console. Use Store Operations → Register Lanes to create stores and pair registers.")+panel("SERVER INFORMATION",'<div class="property"><span>Product</span><b>OpenPOS Server</b></div><div class="property"><span>Version</span><b>0.2.0</b></div><div class="property"><span>Administration</span><b>Connected UI</b></div>');return;}
 content.innerHTML=notice("This administration section is not implemented yet. Register and store management is available under Register Lanes.");
}
document.querySelectorAll("[data-page]").forEach(el=>el.addEventListener("click",()=>render(el.dataset.page)));
document.getElementById("refresh").addEventListener("click",()=>render(currentPage));
document.getElementById("help").addEventListener("click",()=>alert("OpenPOS Server Administration 0.2.0"));
function tick(){document.getElementById("clock").textContent=new Date().toLocaleString(undefined,{hour12:false});}tick();setInterval(tick,1000);render("overview");
