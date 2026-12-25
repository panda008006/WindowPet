'use strict';
const $=s=>document.querySelector(s), $$=s=>[...document.querySelectorAll(s)]
const icons={
 flame:'<path d="M12 2c1 5-4 6-3 11-2-1-3-3-3-4-6 9 2 13 6 13s8-3 8-8c0-4-3-9-8-12Z"/><path d="M10 21c-2-3 2-4 3-7 3 4 2 6 1 7"/>',
 gear:'<path d="M9.5 2h5l.6 2.6 2 .9 2.4-1.1 2.4 4.2-2.1 1.9v3l2.1 1.9-2.4 4.2-2.4-1.1-2 .9-.6 2.6h-5l-.6-2.6-2-.9-2.4 1.1-2.4-4.2 2.1-1.9v-3L2.1 8.6l2.4-4.2 2.4 1.1 2-.9z"/><circle cx="12" cy="12" r="3.3"/>',
 close:'<path d="m6 6 12 12M18 6 6 18"/>',
 compass:'<circle cx="12" cy="12" r="9"/><path d="M16.5 7.5l-3 6-6 3 3-6z"/>',
 paw:'<path d="M5 17c0-2 2-3 3-5 2-4 6-4 8 0 1 2 3 3 3 5 0 5-4 3-7 3s-7 2-7-3z"/><ellipse cx="4" cy="10" rx="1.5" ry="2.2"/><ellipse cx="9" cy="5" rx="1.6" ry="2.3"/><ellipse cx="15" cy="5" rx="1.6" ry="2.3"/><ellipse cx="20" cy="10" rx="1.5" ry="2.2"/>',
 heart:'<path d="M12 21C10 19 2 14 2 8.5A5.6 5.6 0 0112 5a5.6 5.6 0 0110 3.5C22 14 14 19 12 21Z"/>',
 upload:'<path d="M4 15v4q0 2 2 2h12q2 0 2-2v-4M12 15V3m-5 5 5-5 5 5"/>',
 arrow:'<path d="M4 12h16m-6-6 6 6-6 6"/>',external:'<path d="M5 19 19 5M6 5h13v13"/>',
 download:'<path d="M12 3v12m-5-5 5 5 5-5M4 16v3q0 1 1 1h14q1 0 1-1v-3"/>',
 eye:'<path d="M2 12Q12 -3 22 12 12 27 2 12Z"/><circle cx="12" cy="12" r="3"/>',
 hide:'<path d="m3 3 18 18M2 12c3 5 7 7 12 7M8 6q8-3 14 6l-3 4"/>',
 monitor:'<rect x="2" y="4" width="20" height="14" rx="3"/><path d="M8 21h8m-4-3v3"/>',
 search:'<circle cx="10.5" cy="10.5" r="7"/><path d="m16 16 5 5"/>',
 refresh:'<path d="M4 10a8 8 0 0 1 15-2l2 2m0-6v6h-6M20 14a8 8 0 0 1-15 2l-2-2m0 6v-6h6"/>',
 video:'<rect x="2" y="5" width="14" height="14" rx="3"/><path d="m16 10 6-4v12l-6-4"/>',
 plus:'<path d="M4 12h16M12 4v16"/>', check:'<path d="M4 12l5 5L20 6"/>',
 copy:'<rect x="9" y="9" width="11" height="11" rx="2"/><path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"/>',
 sparkles:'<path d="M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9L12 3Z"/><path d="M19 3v3m-1.5-1.5h3"/>',
 box:'<path d="M12 3 4 7.5v9L12 21l8-4.5v-9L12 3Z"/><path d="M12 12 4 7.5M12 12l8-4.5M12 12v9"/>',
 share:'<path d="M4 12v7a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-7"/><path d="M16 6l-4-4-4 4"/><path d="M12 2v13"/>',
 star:'<path d="M12 2.8l2.8 5.7 6.3.9-4.5 4.4 1.1 6.2L12 17l-5.7 3 1.1-6.2L2.9 9.4l6.3-.9L12 2.8Z"/>',
 trash:'<path d="M4 7h16M10 11v6M14 11v6M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12M9 7V4h6v3"/>'
}
function icon(n){return '<i><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">'+icons[n]+'</svg></i>'}
$$('[data-i]').forEach(el=>el.outerHTML=icon(el.dataset.i))
let seq=0, jobs=new Map(), state, category='mine', remote=null,pending='',toastTimer,loading=false
const req=(cmd,data={})=>new Promise((resolve,reject)=>{
 let request=++seq;jobs.set(request,{resolve,reject})
 chrome.webview.postMessage({request,cmd,...data})
})
chrome.webview.addEventListener('message',({data})=>{
 if(data.navigate){
  if(prefs.open)prefs.close()
  if(showcase.open)showcase.close()
  if(document.activeElement)document.activeElement.blur()
  if(data.navigate==='library')show('gallery','mine')
  else show(data.navigate)
  return
 }
 if(data.toast){notify(data.toast);return}
 if(data.externalImport){void runExternalImport();return}
 if(data.update){update(data.update);return}
 let job=jobs.get(data.request)
 if(!job)return
 jobs.delete(data.request)
 if(data.error)job.reject(Error(data.error));else job.resolve(data.value)
})
function notify(s){let n=$('#note');n.hidden=false;n.textContent=s;clearTimeout(toastTimer);toastTimer=setTimeout(()=>n.hidden=true,3600)}
window.addEventListener('unhandledrejection',e=>notify(e.reason.message||'请稍后重试'))
const base=[
 ['chubby','橘圆圆','金渐层胖猫','pet',9,'猫咪','#fff2e3'],
 ['westie','高西地','西高地白梗','pet',9,'狗狗','#e6f3f2'],
 ['sugarglider','糯米飞飞','白化蜜袋鼯','pet',9,'异宠','#f0edfc'],
 ['munchkin','芝士小短腿','曼赤肯矮脚猫','pet',9,'猫咪','#ffefef'],
 ['gecko','柠萌笑笑','豹纹守宫','pet',9,'异宠','#f9f4df'],
 ['xiaowang','小汪生','柯基犬','pet',9,'狗狗','#eaf3ff'],
 ['dadeepseek','大DeepSeek','AI 拟人 · 鲸娘','ai',5,'AI 拟人','#e8f0ff']
].map(([key,name,by,group,clips,cat,bg])=>({key,name,by,group,clips,cat,bg}))
const local=[
 {id:10000,key:'naitang',name:'奶糖',by:'小布偶',group:'pet',cat:'猫咪 布偶猫 内置角色',bg:'#f1efff'},
 {id:0,key:'fish',name:'大肥鱼',by:'内置角色',group:'cartoon',cat:'卡通 内置角色 大肥鱼',bg:'#eaf3ff'},
 {id:1,key:'claude',name:'Claude 娘',by:'内置角色',group:'ai',cat:'AI 拟人 内置角色 Claude',bg:'#fff0e3'},
 {id:2,key:'gpt',name:'GPT 白龙娘',by:'内置角色',group:'ai',cat:'AI 拟人 内置角色 GPT 白龙',bg:'#f1edfc'}
]
const kitten=local[0]
const ownCover=key=>key.startsWith('submission-')||key.startsWith('local-')
let covers=new Map()
function picture(p){if(p.key.startsWith('site-'))return 'web-'+p.key.slice(5)+'.webp';return ownCover(p.key)?(covers.get(p.key)||''):p.key+(p.key.startsWith('web-')?'.webp':'.png')}
function owned(){
 let items=state.items.map(p=>{
  const meta=base.find(b=>b.key===p.key)||extras.find(b=>b.key===p.key)
  const group=p.key.startsWith('local-')?'custom':(meta?.group||'community')
  return {...meta,...p,group}
 })
 return [...local,...items].sort((a,b)=>Number(b.id===state.active)-Number(a.id===state.active))
}
function update(s){
 state=s
 syncPrefs()
 for(let item of s.items)if(ownCover(item.key)&&!covers.has(item.key)){
  covers.set(item.key,'')
  req('preview',{id:item.id}).then(data=>{if(data){covers.set(item.key,'data:image/png;base64,'+data);update(state)}})
 }
 let p=owned().find(x=>x.id===state.active)||local[0]
 $('#now').textContent=p.name;$('#avatar').innerHTML=picture(p)?'<img alt="" src="'+picture(p)+'">':icon('paw')
 $('#status').textContent=s.visible?'正在陪伴':'已隐藏'
 $('#status').classList.toggle('off',!s.visible);$('#toggle').innerHTML=icon(s.visible?'eye':'hide')
 render()
}
function show(id,cat){
 if(id==='library'){id='gallery';cat='mine'}
 if(cat)category=cat
 $$('section').forEach(el=>el.hidden=el.id!==id)
 $$('nav button').forEach(el=>el.classList.toggle('selected',el.dataset.page===id))
 $('main').scrollTop=0;render()
}
$$('[data-page]').forEach(b=>b.onclick=()=>show(b.dataset.page))
$('#query').oninput=()=>{
 render()
 if($('#query').value.trim()&&remote===null)loadCatalog()
}
async function loadCatalog(){
 if(loading)return
 loading=true;render()
 try{remote=await req('catalog')}catch(e){notify('暂时连不上社区，仍可浏览本地列表')}
 finally{loading=false;render()}
}
const groupOf=by=>by==='萌宠'?'pet':by==='卡通'?'cartoon':by==='AI 拟人'?'ai':by==='人物'?'anime':by==='玩梗'?'meme':'cartoon'
const categories=[
 ['mine','我的桌宠','paw'],
 ['all','全部',''],
 ['pet','萌宠动物',''],
 ['cartoon','卡通萌物',''],
 ['ai','AI 拟人',''],
 ['anime','二次元人物',''],
 ['meme','趣味玩梗','']
]
const sitePets=[{"slug":"jokebear","key":"web-jokebear","name":"自嘲熊","by":"卡通","cat":"卡通 自嘲熊","bg":"#e8f5f1","motion":"pets/jokebear-animated.webp"},{"slug":"jiyi","key":"web-jiyi","name":"吉伊","by":"卡通","cat":"卡通 吉伊","bg":"#e8f5f1","motion":"pets/jiyi-animated.webp"},{"slug":"liangsheng","key":"web-liangsheng","name":"梁圣","by":"玩梗","cat":"玩梗 梁圣 (嘘~经典款)","bg":"#fff0ed","motion":"pets/liangsheng-animated.webp"},{"slug":"nuonuo","key":"web-nuonuo","name":"糯糯 Dora","by":"人物","cat":"人物 糯糯 Dora","bg":"#eaf3ff","motion":"pets/dora-animated.webp"},{"slug":"fox","key":"web-fox","name":"灵敏小狐狸","by":"卡通","cat":"卡通 灵敏小狐狸","bg":"#e8f5f1","motion":"pets/fox-animated.webp"},{"slug":"logo-guinea-pig","key":"web-logo-guinea-pig","name":"豚鼠小鼻嘎","by":"卡通","cat":"卡通 豚鼠小鼻嘎","bg":"#e8f5f1","motion":""},{"slug":"maicuijiao","key":"web-maicuijiao","name":"麦脆角","by":"玩梗","cat":"玩梗 麦脆角 (摇头猫)","bg":"#fff0ed","motion":""},{"slug":"xiaochai","key":"web-xiaochai","name":"小柴犬","by":"卡通","cat":"卡通 小柴犬","bg":"#e8f5f1","motion":""},{"slug":"xiaoba","key":"web-xiaoba","name":"小八猫","by":"卡通","cat":"卡通 小八猫","bg":"#e8f5f1","motion":""},{"slug":"usagi","key":"web-usagi","name":"乌萨奇兔兔","by":"卡通","cat":"卡通 乌萨奇兔兔","bg":"#e8f5f1","motion":""},{"slug":"kukukaka","key":"web-kukukaka","name":"库库咔咔","by":"人物","cat":"人物 库库咔咔 / 久美子","bg":"#eaf3ff","motion":"pets/kukukaka-animated.webp"},{"slug":"lulu","key":"web-lulu","name":"卡皮巴拉 水豚","by":"卡通","cat":"卡通 卡皮巴拉 水豚","bg":"#e8f5f1","motion":""},{"slug":"penguin-sister","key":"web-penguin-sister","name":"企鹅妹妹","by":"人物","cat":"人物 企鹅妹妹","bg":"#eaf3ff","motion":""},{"slug":"boba","key":"web-boba","name":"Boba","by":"卡通","cat":"卡通 Boba","bg":"#e8f5f1","motion":"pets/boba-animated.webp"},{"slug":"daodun","key":"web-daodun","name":"刀盾","by":"卡通","cat":"卡通 刀盾","bg":"#e8f5f1","motion":"pets/daodun-animated.webp"},{"slug":"bananacat","key":"web-bananacat","name":"香蕉猫","by":"玩梗","cat":"玩梗 香蕉猫","bg":"#fff0ed","motion":"pets/bananacat-animated.webp"},{"slug":"xiaohei","key":"web-xiaohei","name":"小黑","by":"卡通","cat":"卡通 小黑","bg":"#e8f5f1","motion":"pets/xiaohei-animated.webp"},{"slug":"liangzi","key":"web-liangzi","name":"大胃袋良子","by":"玩梗","cat":"玩梗 大胃袋良子","bg":"#fff0ed","motion":"pets/liangzi-animated.webp"},{"slug":"momonga","key":"web-momonga","name":"飞鼠","by":"卡通","cat":"卡通 飞鼠","bg":"#e8f5f1","motion":"pets/momonga-animated.webp"},{"slug":"duo","key":"web-duo","name":"Duo","by":"卡通","cat":"卡通 Duo","bg":"#e8f5f1","motion":"pets/duo-animated.webp"},{"slug":"linchuxue","key":"web-linchuxue","name":"林初雪","by":"人物","cat":"人物 林初雪 (高冷千金)","bg":"#eaf3ff","motion":"pets/linchuxue-animated.webp"},{"slug":"qianduoduo","key":"web-qianduoduo","name":"钱多多","by":"人物","cat":"人物 钱多多 (贴身高手)","bg":"#eaf3ff","motion":"pets/qianduoduo-animated.webp"},{"slug":"claude","key":"web-claude","name":"Claude","by":"AI 拟人","cat":"AI 拟人 Claude (古典学者)","bg":"#f0edfc","motion":""},{"slug":"codex","key":"web-codex","name":"Codex","by":"AI 拟人","cat":"AI 拟人 Codex (白龙娘)","bg":"#f0edfc","motion":""},{"slug":"zlm","key":"web-zlm","name":"智谱清言","by":"AI 拟人","cat":"AI 拟人 智谱清言 (国风知性)","bg":"#f0edfc","motion":""},{"slug":"dadeepseek","key":"web-dadeepseek","name":"大DeepSeek","by":"AI 拟人","cat":"AI 拟人 大DeepSeek (开源深海巨擘)","bg":"#f0edfc","motion":"pets/dadeepseek-animated.webp"},{"slug":"doubaoai","key":"web-doubaoai","name":"豆包","by":"AI 拟人","cat":"AI 拟人 豆包 (AI元气搭子)","bg":"#f0edfc","motion":"pets/doubaoai-animated.webp"},{"slug":"zhuzhuxia","key":"web-zhuzhuxia","name":"猪猪侠","by":"卡通","cat":"卡通 猪猪侠 (超级棒棒糖)","bg":"#e8f5f1","motion":"pets/zhuzhuxia-animated.webp"},{"slug":"leopardgecko","key":"gecko","name":"微笑守宫","by":"萌宠","cat":"萌宠 微笑守宫 (豹纹守宫)","bg":"#fff1df","motion":"pets/leopardgecko-animated.webp"},{"slug":"chubbygoldencat","key":"chubby","name":"金渐层胖猫","by":"萌宠","cat":"萌宠 金渐层胖猫 (大橘为重)","bg":"#fff1df","motion":"pets/chubbygoldencat-animated.webp"},{"slug":"munchkincat","key":"munchkin","name":"矮脚橘白猫","by":"萌宠","cat":"萌宠 矮脚橘白猫 (曼赤肯短腿)","bg":"#fff1df","motion":"pets/munchkincat-animated.webp"},{"slug":"sugarglider","key":"sugarglider","name":"白化蜜袋鼯","by":"萌宠","cat":"萌宠 白化蜜袋鼯 (飞天小糯米)","bg":"#fff1df","motion":"pets/sugarglider-animated.webp"},{"slug":"westie","key":"westie","name":"西高地白白","by":"萌宠","cat":"萌宠 西高地白白 (雪纳瑞小表弟)","bg":"#fff1df","motion":"pets/westie-animated.webp"},{"slug":"beecat","key":"web-beecat","name":"哈基蜂","by":"玩梗","cat":"玩梗 哈基蜂 (小蜜蜂猫)","bg":"#fff0ed","motion":""}]
for(const p of base){
 const alias=sitePets.find(x=>x.key===p.key)
 if(alias)p.cat+=' '+alias.cat
}
const extras=[
 {"slug":"jokebear","key":"site-jokebear","name":"自嘲熊","by":"卡通萌物","group":"cartoon","clips":9,"cat":"卡通 自嘲熊","bg":"#e8f5f1","motion":"pets/jokebear-animated.webp"},
 {"slug":"jiyi","key":"site-jiyi","name":"吉伊","by":"卡通萌物","group":"cartoon","clips":9,"cat":"卡通 吉伊","bg":"#e8f5f1","motion":"pets/jiyi-animated.webp"},
 {"slug":"nuonuo","key":"site-nuonuo","name":"糯糯 Dora","by":"二次元人物","group":"anime","clips":9,"cat":"人物 糯糯 Dora","bg":"#eaf3ff","motion":"pets/dora-animated.webp"},
 {"slug":"fox","key":"site-fox","name":"灵敏小狐狸","by":"卡通萌物","group":"cartoon","clips":9,"cat":"卡通 灵敏小狐狸","bg":"#e8f5f1","motion":"pets/fox-animated.webp"}
]
const exhibition=sitePets
 .filter(x=>x.key.startsWith('web-')&&!extras.some(y=>y.slug===x.slug)&&x.slug!=='dadeepseek')
 .map(x=>({...x,group:groupOf(x.by)}))
const showcase=$('#showcase'),displayPhoto=showcase.querySelector('img')
$('#dismiss').innerHTML=icon('close')
$('#dismiss').onclick=()=>showcase.close()
showcase.onclose=()=>{displayPhoto.onerror=null;displayPhoto.removeAttribute('src')}
showcase.onclick=e=>{if(e.target===showcase)showcase.close()}
function viewPet(p){
 $('#webpet').textContent=p.name
 displayPhoto.alt=p.name
 displayPhoto.onerror=()=>{displayPhoto.onerror=null;displayPhoto.src=picture(p)}
 displayPhoto.src=p.motion?'https://windowpet.cn/'+p.motion:picture(p)
 showcase.querySelector('.scene').style.backgroundColor=p.bg
 showcase.showModal()
}

function allEntries(){
 return [...local,...base,...extras,...(remote||[]),...exhibition]
}
$('#reload').onclick=loadCatalog
function renderFilters(searching){
 const bar=$('#filters')
 const btns=categories.map(([key,label,ic])=>{
  const b=document.createElement('button')
  const on=!searching&&category===key
  b.dataset.cat=key;b.id='cat-'+key;b.setAttribute('role','tab')
  b.setAttribute('aria-selected',String(on));b.classList.toggle('selected',on)
  b.innerHTML=(ic?icon(ic):'')+label
  b.onclick=()=>{
   category=key;$('#query').value='';render()
   if(key==='all'&&remote===null)return loadCatalog()
  }
  return b
 })
 const rl=$('#reload')
 if(rl){rl.hidden=category==='mine'&&!searching;rl.disabled=loading}
 bar.replaceChildren(...btns)
}
function createPetCard(){
 const btn=document.createElement('button')
 btn.type='button';btn.className='card create-card';btn.id='createPetCard'
 btn.innerHTML='<div class="createPlus">'+icon('plus')+'</div><b>新建</b>'
 btn.onclick=()=>{show('upload');uploadMode(false)}
 return btn
}
function sortForPlaza(list,myList){
 return [...list].sort((a,b)=>{
  const rank=p=>p.id===state.active?0:myList.some(x=>x.key===p.key)?1:p.key.startsWith('web-')?3:2
  return rank(a)-rank(b)
 })
}
function render(){
 if(!state)return
 const q=$('#query').value.trim().toLowerCase()
 const myList=owned()
 const full=allEntries()
 renderFilters(!!q)
 $('#heroBanner').hidden=!!q||category==='mine'
 const listEl=$('#list')
 const note=$('#resultNote')
 listEl.className='grid'
 if(q){
  const results=full.filter(x=>(x.name+(x.by||'')+(x.cat||'')).toLowerCase().includes(q))
  note.hidden=false
  note.innerHTML='<span>“'+q.replace(/[<>&]/g,'')+'”</span><button class="link" id="clearQ">清除</button>'
  $('#clearQ').onclick=()=>{$('#query').value='';render()}
  if(results.length)listEl.replaceChildren(...results.map(card))
  else listEl.innerHTML='<div class="empty">无匹配角色</div>'
  return
 }
 note.hidden=true
 if(category==='mine'){
  listEl.replaceChildren(...myList.map(card),createPetCard())
  return
 }
 const source=category==='all'?full:full.filter(x=>x.group===category)
 const results=sortForPlaza(source,myList)
 if(results.length)listEl.replaceChildren(...results.map(card))
 else listEl.innerHTML='<div class="empty">暂无角色</div>'
}
const prefs=$('#prefs')
$('#gear').onclick=()=>prefs.showModal()
$('#close').onclick=()=>prefs.close()
prefs.onclick=e=>{
 if(e.target!==prefs)return
 const r=prefs.getBoundingClientRect()
 if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)prefs.close()
}
function syncPrefs(){
 for(let b of $$('.sizes button'))b.setAttribute('aria-pressed',Number(b.dataset.size)===state.size)
 $('#pin').checked=state.pin;$('#startup').checked=state.startup
 $('#roam').disabled=!state.canWalk;$('#roam').checked=state.canWalk&&state.roam
 $('#noWalk').hidden=state.canWalk
}
async function preference(key,id){
 try{update(await req('preference',{key,id}))}
 catch(e){syncPrefs();prefs.close();notify(e.message)}
}
for(let b of $$('.sizes button'))b.onclick=()=>preference('size',Number(b.dataset.size))
for(let b of $$('#prefs input:not(#autoUpdate)'))b.onchange=()=>preference(b.id,Number(b.checked))
function card(p){
 let el=document.createElement('article');el.className='card';el.style.setProperty('--bg',p.bg||'#f1effb')
 let installed=owned().find(x=>x.key===p.key),active=installed&&installed.id===state.active&&state.visible
 if(active)el.classList.add('is-active')
 let img=picture(p)
 el.innerHTML='<div class="photo">'+(img?'<img draggable="false" alt="" src="'+img+'" data-wide="'+(p.id<3)+'">':icon('paw'))+'</div><div class="meta"><div><b></b></div><button class="get"></button></div>'
 el.querySelector('b').textContent=p.name
 if(p.key==='naitang')el.classList.add('kitten')
 el.title=p.info||p.name
 if(!img && /^submission-[a-zA-Z0-9-]+$/.test(p.key)){
  let v=document.createElement('video')
  v.src='https://windowpet.cn/pet-api/api/submissions/'+p.key+'/demo'
  v.controls=true;v.muted=true;v.preload='metadata';v.style='width:100%;height:100%;z-index:1'
  el.querySelector('.photo').replaceChildren(v)
 }
 let b=el.querySelector('button')
 if(p.key.startsWith('web-')){
  b.textContent='预览'
  b.setAttribute('aria-label','预览'+p.name)
  el.classList.add('preview-only')
  el.onclick=()=>viewPet(p)
  el.querySelector('img').loading='lazy'
  return el
 }
 b.innerHTML=pending===p.key?'下载中…':active?icon('check')+'已启用':installed?'唤出':icon('download')+'下载'
 b.setAttribute('aria-label',(active?'已启用':installed?'唤出':'下载')+p.name)
 b.classList.toggle('active',!!active);b.disabled=!!pending&&!installed
 b.onclick=async()=>{
  if(installed){update(await req('adopt',{id:installed.id}));notify(p.name+' 已回到桌面');return}
  await download(p)
 }
 if(installed && installed.id>=3 && installed.id<10000){
  let sb=document.createElement('button');sb.type='button';sb.className='shareBtn'
  sb.title='导出 .wpet';sb.setAttribute('aria-label','导出'+p.name);sb.innerHTML=icon('share')
  sb.onclick=async ev=>{
   ev.stopPropagation()
   let r=await req('exportWpet',{id:installed.id})
   if(r && r.saved)notify('已导出 '+r.fileName)
  }
  el.querySelector('.photo').append(sb)
 }
 return el
}
// Five original exports contain independent, full-canvas WebP frames
// incorrectly marked as overlays. Leave delta frames and user uploads alone.
function independentFrames(data,key){
 if(!['chubby','westie','sugarglider','munchkin','gecko'].includes(key))return data
 const view=new DataView(data.buffer,data.byteOffset,data.byteLength)
 const u24=i=>data[i]+256*data[i+1]+65536*data[i+2]
 let width=0,height=0,flags=[]
 for(let i=12;i+8<=data.length;){
  const size=view.getUint32(i+4,true),kind=String.fromCharCode(...data.subarray(i,i+4))
  if(i+8+size>data.length)return data
  if(kind==='VP8X'&&size===10){width=u24(i+12)+1;height=u24(i+15)+1}
  if(kind==='ANMF'){
   if(size<16||u24(i+8)||u24(i+11)||u24(i+14)+1!==width||u24(i+17)+1!==height||data[i+23]!==0)return data
   flags.push(i+23)
  }
  i+=8+size+(size%2)
 }
 if(flags.length===40)for(let i of flags)data[i]=2
 return data
}
async function decode(bytes,type){
 let decoder=new ImageDecoder({data:bytes,type})
 try{
  await decoder.tracks.ready
  let count=decoder.tracks.selectedTrack.frameCount
  if(!count||count>180)throw Error('请提供不超过 180 帧的动作')
  let frames=[],time=0,canvas=document.createElement('canvas'),ctx=canvas.getContext('2d',{willReadFrequently:true})
  for(let i=0;i<count;i++){
   let {image}=await decoder.decode({frameIndex:i})
   try{
    if(image.displayWidth*image.displayHeight>4096000)throw Error('图片尺寸过大，请缩小到 400 万像素以内。')
    let ratio=Math.min(1,480/image.displayWidth,360/image.displayHeight)
    canvas.width=Math.round(image.displayWidth*ratio);canvas.height=Math.round(image.displayHeight*ratio)
    ctx.clearRect(0,0,canvas.width,canvas.height)
    ctx.drawImage(image,0,0,canvas.width,canvas.height)
    if(!i){
     let a=ctx.getImageData(0,0,canvas.width,canvas.height).data
     let clear=0,solid=0
     for(let k=3;k<a.length;k+=4){if(a[k]<16)clear++;if(a[k]>140)solid++}
     if(clear<a.length/100||solid<a.length/400)throw Error('图片需要透明背景和清晰可见的角色。')
    }
    frames.push(canvas.toDataURL('image/png').split(',')[1]);time+=image.duration||83333
   }finally{image.close()}
  }
  return {frames,rate:Math.min(30,Math.max(1,Math.round(1000000*count/time)))}
 }finally{decoder.close()}
}
function bytes(base64){return Uint8Array.from(atob(base64),c=>c.charCodeAt(0))}
function isPngBytes(b){return b.length>8&&b[0]===0x89&&b[1]===0x50&&b[2]===0x4e&&b[3]===0x47}
async function decodePackClips(clipList,keyHint,packRates){
 let images=[],rates=[]
 for(let idx=0;idx<clipList.length;idx++){
  let files=clipList[idx]
  if(files.length===1){
   let raw=bytes(files[0])
   let result=isPngBytes(raw)?await decode(raw,'image/png'):await decode(independentFrames(raw,keyHint),'image/webp')
   let customRate=(packRates&&packRates[idx]>=1&&packRates[idx]<=30)?packRates[idx]:result.rate
   images.push(result.frames);rates.push(customRate)
  }else{
   let frames=[]
   for(let file of files)frames.push((await decode(bytes(file),'image/png')).frames[0])
   let customRate=(packRates&&packRates[idx]>=1&&packRates[idx]<=30)?packRates[idx]:12
   images.push(frames);rates.push(customRate)
  }
 }
 return {images,rates}
}
async function download(p){
 if(pending)return
 pending=p.key;render()
 try{
  let pack=await req('downloadPack',{key:p.key})
  let media=Array.isArray(pack)?pack:pack.clips
  let {images,rates}=await decodePackClips(media,p.key,Array.isArray(pack)?null:pack.rates)
  let frames={images,rates}
  if(!Array.isArray(pack)){
   if(pack.labels)frames.labels=pack.labels
   if(pack.rich)frames.rich=true
  }
  update(await req('install',{key:p.key,frames}))
  notify(p.name+' 已下载并出现在桌面上')
  scheduleStarPrompt(2500)
 }finally{pending='';render()}
}
$('#home').onclick=async()=>update(await req('home'))
$('#toggle').onclick=async()=>update(await req('toggle'))
$('#group').onclick=()=>req('group')
$('#site').onclick=()=>req('site')
$('#copy').onclick=async()=>{await req('copy');notify('群号已复制')}
const SKILL_PROMPT='读取 https://github.com/panda008006/WindowPet-Skill 并按里面的说明帮我把这张图片做成 WindowPet 桌宠'
let copyPromptTimer
$('#copyPrompt').onclick=async()=>{
 await req('copy',{text:SKILL_PROMPT})
 const btn=$('#copyPrompt'), span=btn.querySelector('span')
 span.textContent='已复制'
 btn.classList.add('copied')
 clearTimeout(copyPromptTimer)
 copyPromptTimer=setTimeout(()=>{span.textContent='复制';btn.classList.remove('copied')},2000)
 notify('已复制')
}
function uploadMode(isPublic){
 $('#privatePanel').hidden=isPublic
 $('#publicPanel').hidden=$('#site').hidden=!isPublic
 $('#privateMode').setAttribute('aria-pressed',String(!isPublic))
 $('#publicMode').setAttribute('aria-pressed',String(isPublic))
}
$('#privateMode').onclick=()=>uploadMode(false)
$('#publicMode').onclick=()=>uploadMode(true)
function setPrivateMode(multi){
 $('#privQuickBox').hidden=multi
 $('#privMultiBox').hidden=!multi
 $('#privModeQuick').setAttribute('aria-pressed',String(!multi))
 $('#privModeMulti').setAttribute('aria-pressed',String(multi))
}
$('#privModeQuick').onclick=()=>setPrivateMode(false)
$('#privModeMulti').onclick=()=>setPrivateMode(true)
const LOCAL_EXTRA_PRESETS=[
 {key:'wave',label:'打招呼'},
 {key:'look',label:'东张西望'},
 {key:'surprise',label:'惊喜彩蛋'},
 {key:'sleep',label:'打个盹'},
 {key:'jump',label:'开心跳跳'},
 {key:'stretch',label:'伸懒腰'}
]
let localSlotItems=[]
function updateLocalSlotStatus(){
 $('#addLocalSlot').disabled=localSlotItems.length>=9
}
function addLocalSlot(spec){
 const item={key:spec.key,label:spec.label,required:!!spec.required,frames:null,rate:12}
 localSlotItems.push(item)
 const cardEl=document.createElement('div')
 cardEl.className='slotCard'+(item.required?' is-req':'')
 const box=document.createElement('label')
 box.className='slotDrop'
 box.innerHTML=icon('plus')+'<span class="slotName">'+item.label+'</span>'+(item.required?'<em class="reqTag">必填</em>':'')+'<img hidden alt=""><input type="file" accept="image/png,image/webp,image/gif" aria-label="本机动作 '+item.label+'">'
 cardEl.append(box)
 if(!item.required){
  const foot=document.createElement('div')
  foot.className='slotFoot'
  const nameIn=document.createElement('input')
  nameIn.type='text';nameIn.maxLength=16;nameIn.value=item.label;nameIn.placeholder='动作名';nameIn.className='slotLabelIn';nameIn.setAttribute('aria-label','本机动作名称')
  nameIn.oninput=()=>{item.label=nameIn.value.trim()||'自定义动作';box.querySelector('.slotName').textContent=item.label}
  const del=document.createElement('button')
  del.type='button';del.className='slotDel';del.title='移除此动作';del.setAttribute('aria-label','移除此动作');del.innerHTML=icon('trash')
  del.onclick=()=>{
   const idx=localSlotItems.indexOf(item)
   if(idx>=0)localSlotItems.splice(idx,1)
   cardEl.remove()
   updateLocalSlotStatus()
  }
  foot.append(nameIn,del)
  cardEl.append(foot)
 }
 $('#localSlots').append(cardEl)
 const input=box.querySelector('input'),img=box.querySelector('img')
 const loadSlotFile=async f=>{
  item.frames=null;img.hidden=true;$('#localMultiHint').textContent=''
  if(!f){updateLocalSlotStatus();return}
  try{
   const ext=(f.name.split('.').pop()||'').toLowerCase()
   const type=({'png':'image/png','webp':'image/webp','gif':'image/gif'})[ext]
   if(!type)throw Error('仅支持透明 PNG、WebP 或 GIF 文件')
   if(f.size>12*1024*1024)throw Error('单个动作文件不能超过 12 MB')
   const res=await decode(new Uint8Array(await f.arrayBuffer()),type)
   item.frames=res.frames;item.rate=res.rate
   img.src='data:image/png;base64,'+res.frames[0];img.hidden=false
   if(!$('#localMultiName').value.trim()) $('#localMultiName').value=Array.from(f.name.replace(/\.[^.]+$/,'').trim()).slice(0,20).join('')
   updateLocalSlotStatus()
  }catch(err){
   input.value='';item.frames=null;img.hidden=true;updateLocalSlotStatus()
   $('#localMultiHint').textContent=err.message||'动作读取失败'
  }
 }
 input.onchange=()=>void loadSlotFile(input.files[0])
 box.ondragover=e=>{e.preventDefault();box.classList.add('over')}
 box.ondragleave=()=>box.classList.remove('over')
 box.ondrop=e=>{e.preventDefault();box.classList.remove('over');if(e.dataTransfer.files[0])void loadSlotFile(e.dataTransfer.files[0])}
 updateLocalSlotStatus()
}
function resetLocalSlots(){
 $('#localSlots').innerHTML='';localSlotItems=[]
 addLocalSlot({key:'idle',label:'待机',required:true})
 addLocalSlot({key:'click',label:'摸摸头',required:false})
 addLocalSlot({key:'drag',label:'拎起来',required:false})
}
resetLocalSlots()
$('#addLocalSlot').onclick=()=>{
 if(localSlotItems.length>=9)return
 const preset=LOCAL_EXTRA_PRESETS.find(p=>!localSlotItems.some(s=>s.key===p.key))||{key:'action_'+(localSlotItems.length+1),label:'动作 '+(localSlotItems.length+1)}
 addLocalSlot({...preset,required:false})
}
$('#saveLocalMulti').onclick=async()=>{
 const hintEl=$('#localMultiHint')
 hintEl.textContent=''
 if(!localSlotItems[0]||!localSlotItems[0].frames){hintEl.textContent='请至少拖入「待机」动作素材。';return}
 const filled=localSlotItems.filter(s=>!!s.frames)
 const name=Array.from(($('#localMultiName').value||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
 $('#saveLocalMulti').disabled=true
 try{
  const frames={
   images:filled.map(s=>s.frames),
   rates:filled.map(s=>s.rate),
   labels:filled.length>1?filled.map(s=>s.label):null,
   rich:false
  }
  update(await req('importLocal',{name,frames}))
  $('#localMultiName').value='';resetLocalSlots();setPrivateMode(false)
  show('gallery','mine')
  notify($('#now').textContent+' 已保存')
  scheduleStarPrompt(2500)
 }catch(err){
  hintEl.textContent=err.message||'保存失败，请检查透明图片格式。'
 }finally{$('#saveLocalMulti').disabled=false}
}
const drop=$('#drop'), localFile=$('#localFile'), chooseFile=$('#chooseFile'), choosePack=$('#choosePack'), hint=$('#localHint')
chooseFile.onclick=()=>localFile.click()
choosePack.onclick=async()=>{
 if(chooseFile.disabled)return
 chooseFile.disabled=choosePack.disabled=true
 hint.classList.remove('error')
 hint.textContent='正在读取 .wpet 角色包…'
 try{
  const zp=await req('pickLocalPack')
  if(!zp){hint.textContent='';return}
  await installLocalZipPack(zp,zp.name||'我的桌宠')
 }catch(e){
  hint.classList.add('error')
  hint.textContent=/[\u4e00-\u9fa5]/.test(e.message)?e.message:'角色包无法读取，请确认是有效的 .wpet / .zip 角色包。'
 }finally{chooseFile.disabled=choosePack.disabled=false}
}
localFile.onchange=()=>{const file=localFile.files[0];localFile.value='';if(file)void importLocal(file)}
for(let event of ['dragover','drop'])window.addEventListener(event,e=>e.preventDefault())
drop.ondragover=e=>{e.preventDefault();drop.classList.add('over')}
drop.ondragleave=e=>{if(!drop.contains(e.relatedTarget))drop.classList.remove('over')}
drop.ondrop=e=>{
 e.preventDefault();drop.classList.remove('over')
 if(e.dataTransfer.files.length!==1){notify('每次请放入一个角色图片或 .wpet 包');return}
 void importLocal(e.dataTransfer.files[0])
}
async function installLocalZipPack(zp,fallbackName){
 hint.textContent='正在解码 '+zp.clips.length+' 个动作…'
 const {images,rates}=await decodePackClips(zp.clips,'local-pack',zp.rates)
 const name=Array.from((zp.name||fallbackName||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
 const frames={images,rates}
 if(zp.labels)frames.labels=zp.labels
 if(zp.rich)frames.rich=true
 update(await req('importLocal',{name,frames}))
 hint.textContent=''
 if(!$('#upload').hidden&&!$('#privatePanel').hidden)show('gallery','mine')
 notify($('#now').textContent+' 已导入')
 scheduleStarPrompt(2500)
}
async function runExternalImport(){
 const ext=await req('consumeExternalImport')
 if(!ext)return
 if(ext.kind==='pack'){await installLocalZipPack(ext.pack,ext.name);return}
 const {frames,rate}=await decode(bytes(ext.data),ext.mime)
 const name=Array.from((ext.name||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
 update(await req('importLocal',{name,frames:{images:[frames],rates:[rate]}}))
 show('gallery','mine')
 notify($('#now').textContent+' 已导入')
 scheduleStarPrompt(2500)
}
async function fileToBase64(file){
 return new Promise((resolve,reject)=>{
  const r=new FileReader()
  r.onload=()=>resolve(String(r.result).split(',')[1]||'')
  r.onerror=()=>reject(Error('文件读取失败'))
  r.readAsDataURL(file)
 })
}
async function importLocal(file){
 if(chooseFile.disabled)return
 chooseFile.disabled=choosePack.disabled=true
 hint.classList.remove('error')
 hint.textContent='正在读取角色文件…'
 try{
  const ext=(file.name.split('.').pop()||'').toLowerCase()
  if(ext==='wpet'||ext==='zip'){
   if(file.size>96*1024*1024)throw Error('拖拽导入请控制在 96 MB 以内，更大的包请点「导入 .wpet 多动作包」。')
   const b64=await fileToBase64(file)
   const zp=await req('unpackLocalPack',{cover:b64})
   await installLocalZipPack(zp,file.name.replace(/\.[^.]+$/,''))
   return
  }
  const type=({'png':'image/png','webp':'image/webp','gif':'image/gif'})[ext]
  if(!type||!['image/png','image/webp','image/gif'].includes(type))throw Error('请选择透明 PNG / WebP / GIF 图片，或 .wpet / .zip 角色包。')
  if(file.size>12*1024*1024)throw Error('单张图片不能超过 12 MB。')
  const {frames,rate}=await decode(new Uint8Array(await file.arrayBuffer()),type)
  const name=Array.from(file.name.replace(/\.[^.]+$/,'').trim()||'我的桌宠').slice(0,20).join('')
  update(await req('importLocal',{name,frames:{images:[frames],rates:[rate]}}))
  hint.textContent=''
  if(!$('#upload').hidden&&!$('#privatePanel').hidden)show('gallery','mine')
  notify($('#now').textContent+' 已导入')
  scheduleStarPrompt(2500)
 }catch(e){
  hint.classList.add('error')
  hint.textContent=/[\u4e00-\u9fa5]/.test(e.message)?e.message:'文件无法打开，请尝试其他透明图片或有效的 .wpet 角色包。'
 }finally{chooseFile.disabled=choosePack.disabled=false}
}
const EXTRA_PRESETS=[
 {key:'wave',label:'打招呼'},
 {key:'look',label:'东张西望'},
 {key:'surprise',label:'惊喜彩蛋'},
 {key:'sleep',label:'打个盹'},
 {key:'jump',label:'开心跳跳'},
 {key:'stretch',label:'伸懒腰'}
]
let slotItems=[],demoName,cover,pubUsePack=false,pickedSubmitPack=null
function updateSlotStatus(){
 $('#addSlot').disabled=slotItems.length>=9
}
function addPublicSlot(spec){
 const item={key:spec.key,label:spec.label,required:!!spec.required,data:null}
 slotItems.push(item)
 const card=document.createElement('div')
 card.className='slotCard'+(item.required?' is-req':'')
 const box=document.createElement('label')
 box.className='slotDrop'
 box.innerHTML=icon('plus')+'<span class="slotName">'+item.label+'</span>'+(item.required?'<em class="reqTag">必填</em>':'')+'<img hidden alt=""><input type="file" accept="image/webp"'+(item.required?' required':'')+' aria-label="'+item.label+'">'
 card.append(box)
 if(!item.required){
  const foot=document.createElement('div')
  foot.className='slotFoot'
  const nameIn=document.createElement('input')
  nameIn.type='text';nameIn.maxLength=16;nameIn.value=item.label;nameIn.placeholder='动作名';nameIn.className='slotLabelIn';nameIn.setAttribute('aria-label','自定义动作名称')
  nameIn.oninput=()=>{item.label=nameIn.value.trim()||'自定义动作';box.querySelector('.slotName').textContent=item.label}
  const del=document.createElement('button')
  del.type='button';del.className='slotDel';del.title='移除此动作';del.setAttribute('aria-label','移除此动作');del.innerHTML=icon('trash')
  del.onclick=()=>{
   const idx=slotItems.indexOf(item)
   if(idx>=0)slotItems.splice(idx,1)
   card.remove()
   updateSlotStatus()
  }
  foot.append(nameIn,del)
  card.append(foot)
 }
 $('#slots').append(card)
 const input=box.querySelector('input'),img=box.querySelector('img')
 input.onchange=async()=>{
  const f=input.files[0];item.data=null;img.hidden=true
  if(!f){updateSlotStatus();return}
  try{
   if(f.size>12*1024*1024)throw Error('单个动作不能超过 12 MB')
   const result=await decode(new Uint8Array(await f.arrayBuffer()),'image/webp')
   if(result.frames.length<2)throw Error('请使用 2 帧以上的透明动态 WebP')
   const b64=await fileToBase64(f)
   if(input.files[0]!==f)return
   item.data=b64
   img.src='data:image/webp;base64,'+b64;img.hidden=false
   if(item.key==='idle')cover=result.frames[0]
   updateSlotStatus()
  }catch(err){
   input.value='';item.data=null;img.hidden=true;updateSlotStatus()
   notify(err.message||'动作读取失败')
  }
 }
 updateSlotStatus()
}
function resetPublicSlots(){
 $('#slots').innerHTML='';slotItems=[];cover=null
 addPublicSlot({key:'idle',label:'待机',required:true})
 addPublicSlot({key:'click',label:'点击',required:true})
 addPublicSlot({key:'drag',label:'拖拽',required:true})
}
resetPublicSlots()
$('#addSlot').onclick=()=>{
 if(slotItems.length>=9)return
 const preset=EXTRA_PRESETS.find(p=>!slotItems.some(s=>s.key===p.key))||{key:'action_'+(slotItems.length+1),label:'动作 '+(slotItems.length+1)}
 addPublicSlot({...preset,required:false})
}
function setPublicSource(usePack){
 pubUsePack=usePack
 $('#pubSlotsBox').hidden=usePack
 $('#pubPackBox').hidden=!usePack
 $('#pubModeSlots').setAttribute('aria-pressed',String(!usePack))
 $('#pubModePack').setAttribute('aria-pressed',String(usePack))
 $$('#slots input[type=file]').forEach((inp,i)=>{inp.required=!usePack && i<3})
}
$('#pubModeSlots').onclick=()=>setPublicSource(false)
$('#pubModePack').onclick=()=>setPublicSource(true)
$('#pickSubmitPack').onclick=async()=>{
 const res=await req('pickSubmitPack')
 if(!res)return
 pickedSubmitPack=res
  $('#pickSubmitPack span').textContent=res.fileName
  $('#submitPackInfo').textContent=(res.labels||[]).join(' · ')
 const nick=$('#send').elements.nick
 if(nick && !nick.value.trim() && res.name)nick.value=String(res.name).slice(0,30)
}
$('#video').onclick=async()=>{let name=await req('demo');if(name){demoName=name;$('#video span').textContent=name}}
$('#track').onclick=async()=>{
 $('#track').disabled=true
 try{$('#receipt').textContent=await req('latestSubmission')}
 catch(e){notify(e.message)}
 finally{$('#track').disabled=false}
}
$('#send').onsubmit=async e=>{
 e.preventDefault()
 if(!demoName){notify('请选择一段演示 MP4 视频');return}
 let f=e.target.elements
 let payload
 if(pubUsePack){
  if(!pickedSubmitPack){notify('请先选择有效的 .wpet 或 .zip 角色包');return}
  payload={name:f.nick.value.trim(),author:f.author.value.trim(),email:f.email.value.trim(),description:f.about.value.trim(),usePack:true}
 }else{
  const coreOk=slotItems.slice(0,3).every(s=>!!s.data)
  const filled=slotItems.filter(s=>!!s.data)
  if(!coreOk || filled.length<3 || !cover){notify('请先补齐待机、点击、拖拽三段有效动态 WebP 动作');return}
  payload={name:f.nick.value.trim(),author:f.author.value.trim(),email:f.email.value.trim(),description:f.about.value.trim(),data:filled.map(s=>s.data),keys:filled.map(s=>s.key),labels:filled.map(s=>s.label),cover,usePack:false}
 }
 $('#post').disabled=true
 try{
  let id=await req('submit',payload)
  if(id){
   $('#track').hidden=false
   $('#receipt').textContent='已送审，请保留投稿编号 '+id
   e.target.reset();demoName=null;pickedSubmitPack=null;resetPublicSlots();setPublicSource(false)
   $('#pickSubmitPack span').textContent='选择 .wpet / .zip'
   $('#submitPackInfo').textContent=''
   $('#video span').textContent='选择演示视频 MP4'
  }
 }finally{$('#post').disabled=false}
}
const updateText=$('#updateText'), checkUpdate=$('#checkUpdate'), installUpdate=$('#installUpdate'), rollback=$('#rollback')
const automatic=$('#autoUpdate')
const storage={
 get(k){try{return localStorage.getItem(k)}catch{return null}},
 set(k,v){try{localStorage.setItem(k,v)}catch{/* Manual checks still work without WebView storage. */}}
}
let checking=false
function updateBusy(busy) {
 checking=busy
 checkUpdate.disabled=installUpdate.disabled=rollback.disabled=busy
}
async function findUpdate(manual) {
 if(checking || state.test || !state.portable)return
 updateBusy(true)
 updateText.textContent='正在检查…'
 try {
  storage.set('wp-last-check',String(Date.now()))
  const release=await req('updates')
  const newer=!!release?.version
  storage.set('wp-next',newer?release.version:'')
  $('#gear').classList.toggle('has-update',newer)
  updateText.textContent=newer?'可用 v'+release.version+' · '+Math.ceil(release.size/1048576)+' MB':'当前为 v'+state.version+'，暂无新版'
  checkUpdate.hidden=newer
  installUpdate.hidden=!newer
 } catch(e) {
  if(manual)updateText.textContent=e.message||'暂时连不上更新服务'
  else updateText.textContent='v'+state.version+' · 暂未查到更新'
  checkUpdate.hidden=false
  installUpdate.hidden=true
 } finally {updateBusy(false)}
}
async function switchVersion(action) {
 if(checking || state.test || !state.portable)return
 const prior=updateText.textContent
 updateBusy(true)
 updateText.textContent=action==='rollback'?'正在验证上一版…':'下载后将校验并重启…'
 try{
  const restart=await req(action)
  updateText.textContent=restart?'正在重启桌宠…':prior
 } catch(e) {
  updateText.textContent=e.message||'未切换版本，请稍后重试。'
 } finally {updateBusy(false)}
}
function initUpdates(){
 automatic.checked=storage.get('wp-auto-update')==='on'
 automatic.onchange=()=>storage.set('wp-auto-update',automatic.checked?'on':'off')
 $('#updates').hidden=!state.portable
 if(!state.portable || state.test)return
 rollback.hidden=!state.previous
 if(state.previous)rollback.textContent='恢复 v'+state.previous
 checkUpdate.onclick=()=>findUpdate(true)
 installUpdate.onclick=()=>switchVersion('installUpdate')
 rollback.onclick=()=>switchVersion('rollback')
 updateText.textContent='v'+state.version
 const last=Number(storage.get('wp-last-check')||0)
 const due=!last || Date.now()<last || Date.now()-last>=86400000
 if(automatic.checked && due)void findUpdate(false)
 else if(automatic.checked && storage.get('wp-next') && storage.get('wp-next')!==state.version){
  $('#gear').classList.add('has-update')
  updateText.textContent='有新版可用，请检查'
 }
}
let starTimer=null, starSessionClosed=false
const starCard=$('#starCard')
function showStarCard(force){
 if(!starCard)return false
 if(!force && (starSessionClosed || storage.get('wp-star-done')==='1'))return false
 starCard.hidden=false
 return true
}
function hideStarCard(persist){
 clearTimeout(starTimer);starTimer=null
 starSessionClosed=true
 if(starCard)starCard.hidden=true
 if(persist)storage.set('wp-star-done','1')
}
function scheduleStarPrompt(delayMs=2500){
 if(state.test || starSessionClosed || storage.get('wp-star-done')==='1' || !starCard || !starCard.hidden)return
 clearTimeout(starTimer)
 starTimer=setTimeout(()=>showStarCard(false),delayMs)
}
function initStarPrompt(){
 if(!starCard)return
 $('#starClose').onclick=()=>hideStarCard(false)
 $('#starNever').onclick=()=>hideStarCard(true)
 $('#starGo').onclick=()=>{void req('github');hideStarCard(true)}
 if(!state.test && storage.get('wp-star-done')!=='1'){
  const opens=(Number(storage.get('wp-star-opens')||0)||0)+1
  storage.set('wp-star-opens',String(opens))
  if(opens>=2)scheduleStarPrompt(2500)
 }
}
async function start(){
 update(await req('state',{id:innerWidth}));show(state.page||'gallery')
 $('#track').hidden=!state.hasReceipt
 initUpdates()
 initStarPrompt()
 if(state.hasExternalImport)await runExternalImport()
 if(state.test)await runChecks()
}
start()
async function runChecks(){
 const wait=t=>new Promise(resolve=>setTimeout(resolve,t))
 const verify=(ok,msg)=>{if(!ok)throw Error(msg)}
 async function until(predicate,msg){
  for(let i=0;i<180;i++){if(predicate())return;await wait(60)}
  throw Error(msg)
 }
 const shot=async key=>{await wait(400);await req('take',{key})}
 try{
  verify(!$('#gallery').hidden&&category==='mine','initial gallery mine shortcut')
  verify($$('#list article').length===4&&$('#list').textContent.includes('奶糖'),'mine initial built-ins')
  verify($$('#list .shareBtn').length===0,'zero share btn on built-ins')
  verify(!!$('#createPetCard')&&$$('#filters small').length===0&&$$('.badge').length===0,'clean tabs + zero badges + create card')
  await shot('gallery-mine')
  $('#cat-all').click()
  await wait(350)
  verify($$('#list article').length>=39,'all catalog count')
  await shot('gallery-all')
  $('#cat-pet').click()
  verify($$('#list article').length===7&&$('#list').textContent.includes('小汪生')&&$('#list').textContent.includes('奶糖'),'pet category')
  await shot('gallery-pet')
  $('#cat-ai').click()
  verify($$('#list article').length===7&&$('#list').textContent.includes('大DeepSeek')&&$('#list').textContent.includes('Claude 娘'),'ai category')
  await shot('gallery-ai')
  $('#gear').click();await shot('settings')
  for(const key of ['pin','startup']){
   const before=state[key];$('#'+key).click();await until(()=>state[key]!==before,key)
   $('#'+key).click();await until(()=>state[key]===before,key+' reset')
  }
  $('[data-size="120"]').click();await until(()=>state.size===120,'resize small')
  $('[data-size="160"]').click();await until(()=>state.size===160,'resize standard')
  $('#close').click()
  show('custom');await shot('custom')
  show('gallery','mine');$('#createPetCard').click()
  verify(!$('#upload').hidden&&!$('#privatePanel').hidden,'create card routes to local creator')
  await shot('upload')
  verify($('#promptPreview').textContent.includes('WindowPet-Skill'),'skill link ready')
  $('#privModeMulti').click()
  verify(!$('#privMultiBox').hidden&&$$('#localSlots input[type=file]').length===3,'local multi-action builder')
  $('#addLocalSlot').click()
  verify($$('#localSlots input[type=file]').length===4,'add local action slot')
  $('#privModeQuick').click()
  $('#publicMode').click()
  verify(!$('#publicPanel').hidden&&$('#privatePanel').hidden&&$$('#slots input[type=file]').length===3,'public mode')
  $('#addSlot').click()
  verify($$('#slots input[type=file]').length===4,'add extra action slot')
  $('main').scrollTop=Math.max(0,$('.pubSourceRow').offsetTop-24)
  await shot('public')
  $('main').scrollTop=0
  $('#slots .slotDel').click()
  verify($$('#slots input[type=file]').length===3,'remove extra action slot')
  $('#privateMode').click()
  let src=$('#drop img');await src.decode()
  let canvas=document.createElement('canvas');canvas.width=canvas.height=320
  let ctx=canvas.getContext('2d')
  const asFile=async name=>new File([await new Promise(ok=>canvas.toBlob(ok))],name,{type:'image/png'})
  ctx.fillStyle='white';ctx.fillRect(0,0,320,320)
  await importLocal(await asFile('opaque.png'))
  verify(!state.items.length&&hint.classList.contains('error'),'reject opaque')
  ctx.clearRect(0,0,320,320);ctx.drawImage(src,0,0,320,320)
  let file=await asFile('示例.png')
  await importLocal(file)
  verify(state.items.length===1&&state.active===state.items[0].id&&state.items[0].key.startsWith('local-'),'local PNG')
  verify(!$('#gallery').hidden&&category==='mine','route back to mine after import')
  await until(()=>!!covers.get(state.items[0].key),'local cover')
  verify($$('#list .shareBtn').length===1,'share btn on imported pet')
  const exp=await req('exportWpetTest',{id:state.items[0].id})
  verify(exp&&exp.ok&&exp.clips===1&&exp.bytes>100,'export wpet roundtrip')
  await shot('imported')
  show('upload')
  await importLocal(file);verify(state.items.length===1,'import duplicate')
  // Transparent GIF with both opaque and empty pixels. Use the WebView decoder for all three formats.
  const gif=new Uint8Array([71,73,70,56,57,97,2,0,2,0,128,0,0,0,0,0,217,161,64,33,249,4,1,0,0,0,0,44,0,0,0,0,2,0,2,0,0,2,4,4,195,16,5,0,59])
  const animated=bytes(await req('sampleWebp'))
  await importLocal(new File([animated],'动图.webp',{type:'image/webp'}))
  verify(state.items.length===2&&$('#now').textContent==='动图','animated WebP '+hint.textContent)
  await importLocal(new File([gif],'透明示例.gif',{type:'image/gif'}))
  verify(state.items.length===3&&$('#now').textContent==='透明示例','GIF '+hint.textContent)
  update(await req('adopt',{id:0}))
  verify(!$('#roam').disabled,'walk enabled')
  $('#roam').click();await until(()=>state.roam,'roam')
  update(await req('adopt',{id:kitten.id}))
  verify($('#roam').disabled&&!$('#noWalk').hidden,'walk unavailable')
  show('gallery','all')
  $('#query').value='小汪生';render()
  verify($$('#list article').length===1,'search')
  $('#query').value=''
  await loadCatalog()
  verify($$('#list article').length>=39,'catalog count')
  for(let pet of [...base,...extras]){
   await download(pet)
   verify(state.items.some(item=>item.key===pet.key&&item.id===state.active),'install '+pet.key)
  }
  verify(state.items.length===14,'gallery downloads')
  show('gallery','mine')
  $('#note').hidden=true
  await shot('test')
  $('main').scrollTop=$('main').scrollHeight
  await shot('test-bottom')
  storage.set('wp-star-done','');starSessionClosed=false
  showStarCard(true)
  verify(!starCard.hidden,'star card show')
  await shot('star-card')
  $('#starClose').click()
  verify(starCard.hidden && storage.get('wp-star-done')!=='1','star card session close')
  starSessionClosed=false;showStarCard(true)
  $('#starGo').click()
  verify(starCard.hidden && storage.get('wp-star-done')==='1','star card github persist')
  storage.set('wp-star-done','');starSessionClosed=false;showStarCard(true)
  $('#starNever').click()
  verify(starCard.hidden && storage.get('wp-star-done')==='1','star card never persist')
  starSessionClosed=false;showStarCard(false)
  verify(starCard.hidden,'star card stays hidden after persist')
  await req('done',{name:'PASS v0.1 zero hover button, dynamic right menu, categorized gallery (mine default), 3 nav items, settings, search, personal PNG/WebP/GIF, duplicate, opaque rejection, upload pages, 11 downloads installed and reloaded, community='+(remote?.length??'offline'),id:0})
 }catch(e){await req('done',{id:3,name:e.stack+' '+e.message})}
}
