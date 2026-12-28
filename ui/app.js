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
 trash:'<path d="M4 7h16M10 11v6M14 11v6M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12M9 7V4h6v3"/>',
 edit:'<path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z"/>',
 flag:'<path d="M4 22V4"/><path d="M4 4h13l-2 4.5L17 13H4"/>',
 globe:'<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>'
}
function icon(n){return '<i><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">'+icons[n]+'</svg></i>'}
$$('[data-i]').forEach(el=>el.outerHTML=icon(el.dataset.i))
let seq=0, jobs=new Map(), state, category='mine', mineSource='all', remote=null, pending='', toastTimer, loading=false
const req=(cmd,data={})=>new Promise((resolve,reject)=>{
 let request=++seq;jobs.set(request,{resolve,reject})
 chrome.webview.postMessage({request,cmd,...data})
})
chrome.webview.addEventListener('message',({data})=>{
 if(data.navigate){
  if(prefs.open)prefs.close()
  if(showcase.open)showcase.close()
  if(editPetDialog.open)closeEditPet()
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
function formatBytes(b){
 if(!b||b<=0)return '0 MB'
 if(b<1024*1024)return Math.max(1,Math.round(b/1024))+' KB'
 return (b/(1024*1024)).toFixed(1)+' MB'
}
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
 {id:10000,key:'naitang',name:'奶糖',by:'小布偶',group:'pet',source:'builtin',cat:'猫咪 布偶猫 内置角色',bg:'#f1efff'},
 {id:0,key:'fish',name:'大肥鱼',by:'内置角色',group:'cartoon',source:'builtin',cat:'卡通 内置角色 大肥鱼',bg:'#eaf3ff'},
 {id:1,key:'claude',name:'Claude 娘',by:'内置角色',group:'ai',source:'builtin',cat:'AI 拟人 内置角色 Claude',bg:'#fff0e3'},
 {id:2,key:'gpt',name:'GPT 白龙娘',by:'内置角色',group:'ai',source:'builtin',cat:'AI 拟人 内置角色 GPT 白龙',bg:'#f1edfc'}
]
const kitten=local[0]
const ownCover=key=>key.startsWith('submission-')||key.startsWith('local-')
let covers=new Map()
function picture(p){
 if(!/^[a-z0-9][a-z0-9-]{0,89}$/i.test(p.key))return ''
 if(p.key.startsWith('site-'))return 'web-'+p.key.slice(5)+'.webp'
 if(ownCover(p.key)){
  const cached=covers.get(p.key)
  if(cached)return cached
  if(/^submission-[a-z0-9-]+$/i.test(p.key))return 'https://windowpet.cn/pet-api/api/submissions/'+p.key+'/cover'
  return ''
 }
 return p.key+(p.key.startsWith('web-')?'.webp':'.png')
}
function setPetPicture(target,p,wide=false){
 const source=picture(p)
 const showFallback=()=>{target.innerHTML=icon('paw')}
 if(!source){showFallback();return null}
 const img=document.createElement('img')
 img.alt=''
 img.draggable=false
 if(wide)img.dataset.wide=String(p.id<3)
 img.onerror=()=>{if(img.parentElement===target)img.replaceWith(Object.assign(document.createElement('span'),{innerHTML:icon('paw')}))}
 img.src=source
 target.replaceChildren(img)
 return img
}
function owned(){
 let items=state.items.map(p=>{
  const meta=base.find(b=>b.key===p.key)||extras.find(b=>b.key===p.key)
  const source=p.source||(p.key.startsWith('local-')?'local':p.key.startsWith('submission-')?'community':'official')
  const group=p.group||(p.key.startsWith('local-')?'custom':(meta?.group||'community'))
  return {...meta,...p,source,group}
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
 $('#now').textContent=p.name;setPetPicture($('#avatar'),p)
 $('#status').textContent=s.visible?'正在陪伴':'已隐藏'
 $('#status').classList.toggle('off',!s.visible);$('#toggle').innerHTML=icon(s.visible?'eye':'hide')
 syncShareSelect()
 renderReceipts()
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
const mineSubCats=[
 ['all','全部'],
 ['builtin','内置'],
 ['community','社区下载'],
 ['local','我的自制']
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
 const ownedMap=new Map(owned().map(x=>[x.key,x]))
 const merged=[...local,...base,...extras,...(remote||[]),...exhibition].map(item=>{
  const ov=ownedMap.get(item.key)
  return ov?{...item,name:ov.name,group:ov.group||item.group}:item
 })
 for(const o of owned()){
  if(o.key.startsWith('local-') && !merged.some(m=>m.key===o.key)) merged.push(o)
 }
 return merged
}
$('#reload').onclick=loadCatalog
$('#cleanCache').onclick=async()=>{
 $('#cleanCache').disabled=true
 try{
  const res=await req('cleanCache')
  if(res?.state)update(res.state)
  notify(res?.freed>0?'已释放 '+formatBytes(res.freed):'暂无未用缓存')
 }finally{$('#cleanCache').disabled=false}
}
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
function renderMineSubFilters(){
 const bar=$('#mineSubFilters')
 const btns=mineSubCats.map(([key,label])=>{
  const b=document.createElement('button')
  b.type='button';b.id='sub-'+key;b.dataset.sub=key
  b.setAttribute('aria-pressed',String(mineSource===key))
  b.textContent=label
  b.onclick=()=>{mineSource=key;render()}
  return b
 })
 bar.replaceChildren(...btns)
 $('#storageSize').textContent=formatBytes(state.storageBytes||0)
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
function filterMineList(myList){
 if(mineSource==='all')return myList
 if(mineSource==='builtin')return myList.filter(x=>x.source==='builtin')
 if(mineSource==='local')return myList.filter(x=>x.source==='local')
 return myList.filter(x=>x.source==='community'||x.source==='official')
}
function render(){
 if(!state)return
 const q=$('#query').value.trim().toLowerCase()
 const myList=owned()
 const full=allEntries()
 renderFilters(!!q)
 const showMine=!q && category==='mine'
 $('#mineTools').hidden=!showMine
 if(showMine)renderMineSubFilters()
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
  const shown=filterMineList(myList)
  listEl.replaceChildren(...shown.map(card),createPetCard())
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
const editPetDialog=$('#editPet'), editForm=$('#editForm')
const editSave=editForm.querySelector('[type=submit]'), editError=$('#editError')
const pendingEdits=new Set()
let editingPet=null
function syncEditSave(){
 editSave.setAttribute('aria-disabled',String(!!editingPet&&pendingEdits.has(editingPet.id)))
}
function openEditPet(pet){
 editingPet={id:pet.id}
 editError.hidden=true;editError.textContent=''
 syncEditSave()
 $('#editName').value=pet.name||''
 $('#editGroup').value=pet.group&&['pet','cartoon','ai','anime','meme'].includes(pet.group)?pet.group:''
 editPetDialog.showModal()
}
function closeEditPet(){
 editingPet=null
 editPetDialog.close()
}
$('#editClose').onclick=$('#editCancel').onclick=closeEditPet
editPetDialog.oncancel=()=>{editingPet=null}
editPetDialog.onclick=e=>{
 if(e.target!==editPetDialog)return
 const r=editPetDialog.getBoundingClientRect()
 if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)closeEditPet()
}
editForm.onsubmit=async e=>{
 e.preventDefault()
 const edit=editingPet
 if(!editPetDialog.open||!edit||pendingEdits.has(edit.id))return
 const name=$('#editName').value.trim(), group=$('#editGroup').value
 if(!name)return
 editError.hidden=true;editError.textContent=''
 pendingEdits.add(edit.id)
 syncEditSave()
 try{
  const result=await req('renamePet',{id:edit.id,name,group})
  const current=editPetDialog.open&&editingPet===edit
  if(current)closeEditPet()
  const renamed=result.items.find(item=>item.id===edit.id)
  if(renamed)update({...state,items:state.items.map(item=>item.id===edit.id?{...item,name:renamed.name,group:renamed.group}:item)})
  if(current){
   document.querySelector('[data-edit-id=' + JSON.stringify(String(edit.id)) + ']')?.focus({preventScroll:true})
   notify('已更新')
  }
 }catch(err){
  if(editPetDialog.open&&editingPet===edit){
   editError.hidden=false;editError.textContent=err.message||'保存失败，请重试。'
  }
 }finally{
  pendingEdits.delete(edit.id)
  syncEditSave()
 }
}
function card(p){
 let el=document.createElement('article');el.className='card';el.style.setProperty('--bg',p.bg||'#f1effb')
 let installed=owned().find(x=>x.key===p.key),isSelected=installed&&installed.id===state.active,active=isSelected&&state.visible
 if(active)el.classList.add('is-active')
 el.innerHTML='<div class="photo"></div><div class="meta"><div><b></b></div><div class="cardActs"><button class="get"></button></div></div>'
 const photoImg=setPetPicture(el.querySelector('.photo'),p,true)
 el.querySelector('b').textContent=p.name
 if(p.key==='naitang')el.classList.add('kitten')
 el.title=p.info||p.name
 let acts=el.querySelector('.cardActs')
 let b=el.querySelector('.get')
 if(p.key.startsWith('web-')){
  b.textContent='预览'
  b.setAttribute('aria-label','预览'+p.name)
  el.classList.add('preview-only')
  el.onclick=()=>viewPet(p)
  if(photoImg)photoImg.loading='lazy'
  return el
 }
 b.innerHTML=pending===p.key?'下载中…':active?icon('check')+'已启用':installed?'唤出':icon('download')+'下载'
 b.setAttribute('aria-label',(active?'已启用':installed?'唤出':'下载')+p.name)
 b.classList.toggle('active',!!active);b.disabled=!!pending&&!installed
 b.onclick=async()=>{
  if(installed){update(await req('adopt',{id:installed.id}));notify(p.name+' 已上桌');return}
  await download(p)
 }
 if(isSelected){
  let pb=document.createElement('button');pb.type='button';pb.className='pauseBtn'
  pb.title=state.visible?'隐藏':'显示';pb.setAttribute('aria-label',state.visible?'隐藏'+p.name:'显示'+p.name)
  pb.innerHTML=icon(state.visible?'hide':'eye')
  pb.onclick=async ev=>{ev.stopPropagation();update(await req('toggle'))}
  acts.prepend(pb)
 }
 const overlay=document.createElement('div');overlay.className='cardOverlay'
 if(installed && installed.id>=3 && installed.id<10000){
  let eb=document.createElement('button');eb.type='button';eb.className='iconAct editBtn'
  eb.dataset.editId=String(installed.id)
  eb.title='编辑';eb.setAttribute('aria-label','编辑'+p.name);eb.innerHTML=icon('edit')
  eb.onclick=ev=>{ev.stopPropagation();openEditPet(installed)}
  let shb=document.createElement('button');shb.type='button';shb.className='iconAct pubBtn'
  shb.title='分享到社区';shb.setAttribute('aria-label','分享'+p.name);shb.innerHTML=icon('globe')
  shb.onclick=ev=>{
   ev.stopPropagation()
   show('upload');uploadMode(true);setPublicSource('local')
   const sel=$('#shareLocalSelect')
   if(sel){sel.value=String(installed.id);const nick=$('#send').elements.nick;if(nick)nick.value=installed.name}
  }
  let exb=document.createElement('button');exb.type='button';exb.className='iconAct shareBtn'
  exb.title='导出 .wpet';exb.setAttribute('aria-label','导出'+p.name);exb.innerHTML=icon('share')
  exb.onclick=async ev=>{
   ev.stopPropagation()
   let r=await req('exportWpet',{id:installed.id})
   if(r && r.saved)notify('已导出 '+r.fileName)
  }
  let db=document.createElement('button');db.type='button';db.className='iconAct danger delBtn'
  db.title='删除';db.setAttribute('aria-label','删除'+p.name);db.innerHTML=icon('trash')
  db.onclick=async ev=>{
   ev.stopPropagation()
   update(await req('deletePet',{id:installed.id}))
   covers.delete(installed.key)
   notify('已删除 '+installed.name)
  }
  overlay.append(eb,shb,exb,db)
 } else if(!installed && /^submission-[a-zA-Z0-9-]+$/.test(p.key)){
  let rb=document.createElement('button');rb.type='button';rb.className='iconAct danger reportBtn'
  rb.title='举报';rb.setAttribute('aria-label','举报'+p.name);rb.innerHTML=icon('flag')
  rb.onclick=async ev=>{
   ev.stopPropagation()
   const r=await req('reportPet',{submissionId:p.key,reason:'违规或无效素材'})
   if(r?.hidden){remote=(remote||[]).filter(x=>x.key!==p.key);render()}
   notify(r?.hidden?'已自动隐藏':'已收到举报')
  }
  overlay.append(rb)
 }
 if(overlay.childNodes.length)el.querySelector('.photo').append(overlay)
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
/* ===== Pure Canvas JS Matte v3 (Zero Python/FFmpeg) ===== */
function detectBgMode(imgData){
 const {data,width:w,height:h}=imgData
 let clear=0, total=w*h
 for(let i=3;i<data.length;i+=4)if(data[i]<16)clear++
 const corners=[[0,0],[w-1,0],[0,h-1],[w-1,h-1]]
 let clearCorners=0, rs=[], gs=[], bs=[]
 const rad=Math.max(1,Math.min(4,Math.floor(Math.min(w,h)/32)))
 for(const [cx,cy] of corners){
  let ca=0, cnt=0
  for(let dy=0;dy<rad;dy++)for(let dx=0;dx<rad;dx++){
   const x=cx===0?dx:w-1-dx, y=cy===0?dy:h-1-dy, p=(y*w+x)*4
   ca+=data[p+3];rs.push(data[p]);gs.push(data[p+1]);bs.push(data[p+2]);cnt++
  }
  if(ca/cnt<32)clearCorners++
 }
 if(clear>=total/100 && (clearCorners>=2 || clear>=total*0.08))return {mode:'raw'}
 const med=a=>{a.sort((x,y)=>x-y);return a[a.length>>1]}
 const mr=med(rs), mg=med(gs), mb=med(bs)
 if(mg>88 && mg-Math.max(mr,mb)>32)return {mode:'green',bg:[mr,mg,mb]}
 return {mode:'solid',bg:[mr,mg,mb]}
}
function chamferDist(mask,w,h,targetVal,maxD){
 const n=w*h, d=new Uint8Array(n)
 d.fill(maxD)
 for(let i=0;i<n;i++)if(mask[i]===targetVal)d[i]=0
 for(let y=0;y<h;y++){
  const row=y*w
  for(let x=0;x<w;x++){
   const idx=row+x
   let v=d[idx]
   if(v===0)continue
   if(x>0 && d[idx-1]+1<v)v=d[idx-1]+1
   if(y>0 && d[idx-w]+1<v)v=d[idx-w]+1
   d[idx]=v
  }
 }
 for(let y=h-1;y>=0;y--){
  const row=y*w
  for(let x=w-1;x>=0;x--){
   const idx=row+x
   let v=d[idx]
   if(v===0)continue
   if(x+1<w && d[idx+1]+1<v)v=d[idx+1]+1
   if(y+1<h && d[idx+w]+1<v)v=d[idx+w]+1
   d[idx]=v
  }
 }
 return d
}
function floodBorder(cand,w,h){
 const bg=new Uint8Array(w*h)
 const q=new Int32Array(w*h)
 let head=0, tail=0
 const push=idx=>{if(cand[idx]&&!bg[idx]){bg[idx]=1;q[tail++]=idx}}
 for(let x=0;x<w;x++){push(x);push((h-1)*w+x)}
 for(let y=1;y<h-1;y++){push(y*w);push(y*w+w-1)}
 while(head<tail){
  const cur=q[head++], x=cur%w, y=(cur-x)/w
  if(x>0)push(cur-1)
  if(x+1<w)push(cur+1)
  if(y>0)push(cur-w)
  if(y+1<h)push(cur+w)
 }
 return bg
}
function applyMatteGreen(imgData){
 const {data,width:w,height:h}=imgData, n=w*h
 const cand=new Uint8Array(n)
 for(let i=0;i<n;i++){
  const p=i*4, r=data[p], g=data[p+1], b=data[p+2], a=data[p+3]
  const diff=g-Math.max(r,b)
  if(a<16 || (diff>26 && g>68 && diff>g*0.22))cand[i]=1
 }
 const bg=floodBorder(cand,w,h)
 for(let i=0;i<n;i++){
  if(bg[i])continue
  const p=i*4, r=data[p], g=data[p+1], b=data[p+2], diff=g-Math.max(r,b)
  if(diff>68 && g>155 && r<95 && b<95)bg[i]=1
 }
 const coreDist=Math.max(3,Math.min(7,Math.round(w/140)))
 const distIn=chamferDist(bg,w,h,1,coreDist+2)
 const distOut=chamferDist(bg,w,h,0,4)
 for(let i=0;i<n;i++){
  const p=i*4, r=data[p], g=data[p+1], b=data[p+2], origA=data[p+3]
  if(origA<16){data[p+3]=0;continue}
  const diff=g-Math.max(r,b)
  const vlahos=Math.max(0,Math.min(1,1-(diff-12)/34))*255
  let a=0
  if(!bg[i]){
   if(distIn[i]>coreDist)a=255
   else {
    const t=distIn[i]/coreDist
    a=Math.max(vlahos,Math.pow(t,1.45)*255)
   }
  } else if(distOut[i]<=2){
   a=vlahos*(1-distOut[i]/2.5)
  }
  a=a<10?0:Math.min(255,Math.round(a))
  data[p+3]=a
  if(a>0){
   const semi=a<240
   const limit=semi?(0.52*r+0.48*b):(0.5*r+0.5*b)
   if(g>limit){
    const excess=g-limit
    const ng=limit
    const lift=excess*(semi?0.26:0.18)
    data[p]=Math.min(255,Math.round(r+lift*0.5))
    data[p+1]=Math.max(0,Math.min(255,Math.round(ng)))
    data[p+2]=Math.min(255,Math.round(b+lift*0.5))
   }
  }
 }
}
function applyMatteSolid(imgData,bgColor){
 const {data,width:w,height:h}=imgData, n=w*h
 const [br,bgc,bb]=bgColor||[255,255,255]
 const cand=new Uint8Array(n)
 for(let i=0;i<n;i++){
  const p=i*4, dr=data[p]-br, dg=data[p+1]-bgc, db=data[p+2]-bb
  if(data[p+3]<16 || (dr*dr+dg*dg+db*db)<44*44)cand[i]=1
 }
 const bg=floodBorder(cand,w,h)
 const distIn=chamferDist(bg,w,h,1,4)
 for(let i=0;i<n;i++){
  const p=i*4
  if(bg[i]){data[p+3]=0;continue}
  if(distIn[i]<=2){
   const dr=data[p]-br, dg=data[p+1]-bgc, db=data[p+2]-bb
   const dist=Math.sqrt(dr*dr+dg*dg+db*db)
   if(dist<64)data[p+3]=Math.max(0,Math.min(255,Math.round(((dist-28)/36)*255)))
  }
 }
}
function matteCanvas(canvas,mode){
 const ctx=canvas.getContext('2d',{willReadFrequently:true})
 const img=ctx.getImageData(0,0,canvas.width,canvas.height)
 const info=detectBgMode(img)
 const chosen=mode==='auto'?info.mode:mode
 if(chosen==='green')applyMatteGreen(img)
 else if(chosen==='solid')applyMatteSolid(img,info.bg)
 ctx.putImageData(img,0,0)
 return chosen
}
function hasValidSilhouette(canvas){
 const a=canvas.getContext('2d',{willReadFrequently:true}).getImageData(0,0,canvas.width,canvas.height).data
 let clear=0, solid=0
 for(let k=3;k<a.length;k+=4){if(a[k]<16)clear++;if(a[k]>140)solid++}
 return clear>=a.length/100 && solid>=a.length/400
}
function findContentBounds(canvas){
 const {data,width:w,height:h}=canvas.getContext('2d',{willReadFrequently:true}).getImageData(0,0,canvas.width,canvas.height)
 let minX=w, minY=h, maxX=-1, maxY=-1
 for(let y=0;y<h;y++){
  for(let x=0;x<w;x++){
   if(data[(y*w+x)*4+3]>24){
    if(x<minX)minX=x;if(x>maxX)maxX=x
    if(y<minY)minY=y;if(y>maxY)maxY=y
   }
  }
 }
 return maxX>=minX?{x:minX,y:minY,w:maxX-minX+1,h:maxY-minY+1}:null
}
class SpriteLayoutError extends Error {}
function sliceSprite6x3(sourceCanvas,matteMode){
 const cols=6, rows=3
 const cw=Math.floor(sourceCanvas.width/cols), ch=Math.floor(sourceCanvas.height/rows)
 if(cw<32||ch<32)throw new SpriteLayoutError('精灵图分辨率过低，无法按 6×3 切分。')
 const rawCells=[], boxes=[]
 for(let r=0;r<rows;r++){
  const rowArr=[]
  for(let c=0;c<cols;c++){
   const cell=document.createElement('canvas')
   cell.width=cw;cell.height=ch
   cell.getContext('2d').drawImage(sourceCanvas,c*cw,r*ch,cw,ch,0,0,cw,ch)
   matteCanvas(cell,matteMode)
   const b=findContentBounds(cell)
   if(b)boxes.push(b)
   rowArr.push({cell,box:b})
  }
  rawCells.push(rowArr)
 }
 if(!boxes.length)throw new SpriteLayoutError('6×3 切图后未检测到可见角色。')
 const maxBW=Math.max(...boxes.map(b=>b.w)), maxBH=Math.max(...boxes.map(b=>b.h))
 const outSide=Math.min(360,Math.max(160,Math.round(Math.max(maxBW,maxBH)*1.16)))
 const scale=Math.min(1,(outSide-20)/maxBW,(outSide-20)/maxBH)
 const images=[], rates=[8,10,10], labels=['待机','点击','拖拽']
 for(let r=0;r<rows;r++){
  const frames=[]
  for(let c=0;c<cols;c++){
   const {cell,box}=rawCells[r][c]
   if(!box)continue
   const out=document.createElement('canvas');out.width=outSide;out.height=outSide
   const octx=out.getContext('2d')
   const dw=Math.max(1,Math.round(box.w*scale)), dh=Math.max(1,Math.round(box.h*scale))
   const dx=Math.round((outSide-dw)/2), dy=outSide-10-dh
   octx.drawImage(cell,box.x,box.y,box.w,box.h,dx,dy,dw,dh)
   frames.push(out.toDataURL('image/png').split(',')[1])
  }
  if(!frames.length)throw new SpriteLayoutError('第 '+(r+1)+' 行未检测到有效动作帧。')
  images.push(frames)
 }
 return {images,rates,labels,rich:false}
}
async function decode(bytes,type,allowOpaque=false){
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
    if(!i && !allowOpaque && !hasValidSilhouette(canvas))throw Error('图片需要透明背景和清晰可见的角色。')
    frames.push(canvas.toDataURL('image/png').split(',')[1]);time+=image.duration||83333
   }finally{image.close()}
  }
  return {frames,rate:Math.min(30,Math.max(1,Math.round(1000000*count/time)))}
 }finally{decoder.close()}
}
async function extractRawFrames(file,type){
 const rawBytes=new Uint8Array(await file.arrayBuffer())
 let decoder=new ImageDecoder({data:rawBytes,type})
 try{
  await decoder.tracks.ready
  const track=decoder.tracks.selectedTrack
  const total=track.frameCount
  if(!total||total>180)throw Error('请提供不超过 180 帧的动作')
  const step=total>48?total/48:1
  const outCount=total>48?48:total
  let canvases=[], time=0, origW=0, origH=0
  for(let k=0;k<outCount;k++){
   const fi=Math.min(total-1,Math.floor(k*step))
   const {image}=await decoder.decode({frameIndex:fi})
   try{
    if(image.displayWidth*image.displayHeight>16000000)throw Error('图片分辨率过大。')
    if(!k){origW=image.displayWidth;origH=image.displayHeight}
    const c=document.createElement('canvas')
    const keepHiRes=outCount===1 && origW>=600 && (origW/Math.max(1,origH))>=1.7 && (origW/Math.max(1,origH))<=2.3
    const ratio=keepHiRes?Math.min(1,1920/image.displayWidth,960/image.displayHeight):Math.min(1,480/image.displayWidth,360/image.displayHeight)
    c.width=Math.max(1,Math.round(image.displayWidth*ratio))
    c.height=Math.max(1,Math.round(image.displayHeight*ratio))
    c.getContext('2d').drawImage(image,0,0,c.width,c.height)
    canvases.push(c);time+=image.duration||83333
   }finally{image.close()}
  }
  const rate=Math.min(30,Math.max(1,Math.round(1000000*outCount/(time*step))))
  return {canvases,rate,origW,origH}
 }finally{decoder.close()}
}
function waitForVideo(video,event,action){
 return new Promise((resolve,reject)=>{
  const finish=error=>{
   clearTimeout(timer)
   video.removeEventListener(event,ready)
   video.removeEventListener('error',failed)
   video.removeEventListener('abort',failed)
   if(error)reject(error);else resolve()
  }
  const ready=()=>finish()
  const failed=()=>finish(Error('视频无法解码，请使用 MP4 或 WebM。'))
  const timer=setTimeout(()=>finish(Error('视频读取超时，请重试或换一段短视频。')),5000)
  video.addEventListener(event,ready)
  video.addEventListener('error',failed)
  video.addEventListener('abort',failed)
  try{action()}catch{failed()}
 })
}
async function extractVideoFrames(file){
 if(file.size>30*1024*1024)throw Error('视频文件不能超过 30 MB。')
 const video=document.createElement('video')
 video.muted=true;video.playsInline=true;video.preload='auto'
 const url=URL.createObjectURL(file)
 try{
  await waitForVideo(video,'loadeddata',()=>{video.src=url})
  if(!video.videoWidth || !video.videoHeight)throw Error('视频没有可读取的画面。')
  const duration=video.duration
  const dur=Number.isFinite(duration)&&duration>0?Math.min(6,duration):2
  const fps=Math.min(12,Math.max(6,Math.floor(48/dur)))
  const count=Math.min(48,Math.max(2,Math.round(dur*fps)))
  const ratio=Math.min(1,480/video.videoWidth,360/video.videoHeight)
  const w=Math.max(1,Math.round(video.videoWidth*ratio)), h=Math.max(1,Math.round(video.videoHeight*ratio))
  const canvases=[]
  // Exact frame boundaries can round down to the previous frame in Chromium.
  // Keep the already decoded first frame and seek just inside later samples.
  const inset=Math.min(0.001,dur/(2*count))
  for(let i=0;i<count;i++){
   const t=i===0?0:(i/count)*dur+inset
   if(i>0 && Math.abs(video.currentTime-t)>0.0001){
    await waitForVideo(video,'seeked',()=>{video.currentTime=t})
   }
   const c=document.createElement('canvas');c.width=w;c.height=h
   c.getContext('2d').drawImage(video,0,0,w,h)
   canvases.push(c)
  }
  return {canvases,rate:fps,origW:w,origH:h}
 }finally{
  try{video.removeAttribute('src');video.load()}
  finally{URL.revokeObjectURL(url)}
 }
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
  notify(p.name+' 已上桌')
  scheduleStarPrompt(2500)
 }finally{pending='';render()}
}
$('#home').onclick=async()=>update(await req('home'))
$('#toggle').onclick=async()=>update(await req('toggle'))
$('#group').onclick=()=>req('group')
$('#site').onclick=()=>req('site')
$('#copy').onclick=async()=>{await req('copy');notify('群号已复制')}
/* ===== Doubao / AI Prompt Templates ===== */
const DOUBAO_PROMPTS={
 single:{
  preview:'豆包单图：纯绿幕 #00FF00 全身正面萌宠，无阴影无文字，拖入即自动抠图上桌',
  text:`请根据我的描述或参考图，生成一张适合做 Windows 桌面宠物的单张高清立绘：
1. 构图：正面全身完整出镜，居中留白（四周至少留出 20% 空白，头顶、脚底和尾巴不能裁切）。
2. 背景：必须是完全平整统一的纯色绿幕 #00FF00（或纯白 #FFFFFF），严禁地面阴影、渐变、反光、文字、编号、水印或多余背景道具。
3. 风格：轮廓清晰、色彩干净、可爱治愈，主体不要带与绿幕相近的荧光绿。`
 },
 sheet:{
  preview:'豆包三动作 6×3 精灵图：第 1 行待机、第 2 行点击、第 3 行拖拽，拖入自动抠图切帧',
  text:`你是 WindowPet 桌宠角色制作助手。请根据下面的角色设定和参考图，只生成一张严格 6 列 × 3 行、共 18 格的高分辨率 PNG 主精灵图：
- 第 1 行 idle（待机）6 帧：自然呼吸、眨眼或轻微摆动，首尾可循环；
- 第 2 行 click（单击）6 帧：从待机开始，完成一次清楚的开心回应或招手，再回到接近待机；
- 第 3 行 drag（拖拽）6 帧：被抓起悬空，四肢、耳朵或尾巴摆动。

要求：
1. 保持脸型、配色、比例与参考图完全一致，每格只放一个完整角色，不得跨格或裁切。
2. 三行必须是真实逐帧动作，禁止用平移缩放伪造。
3. 背景优先透明，否则使用单一纯绿 #00FF00 或纯白 #FFFFFF，严禁格线、阴影、渐变、地面、文字、编号和水印。首选画布 3072×1536。`
 },
 video:{
  preview:'豆包/即梦 4 秒绿幕视频：机位固定、纯绿幕 #00FF00、首尾循环，拖入自动抽帧抠底',
  text:`16:9 固定机位，角色居中占画面约 55%，左右留出充足纯绿空白。背景为完全平整统一的纯色绿幕 #00FF00，严禁地面阴影、反光、镜头缩放推拉、文字或水印。角色在原地自然呼吸、眨眼并做可爱微动作，最后 1 秒平滑回到第一帧姿势形成无缝循环，时长 4 秒。`
 }
}
let activePromptKey='single', copyPromptTimer
function setPromptTemplate(key){
 activePromptKey=DOUBAO_PROMPTS[key]?key:'single'
 $$('#promptTabs button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.tpl===activePromptKey)))
 $('#promptPreview').textContent=DOUBAO_PROMPTS[activePromptKey].preview
}
$$('#promptTabs button').forEach(b=>b.onclick=()=>setPromptTemplate(b.dataset.tpl))
setPromptTemplate('single')
$('#copyPrompt').onclick=async()=>{
 await req('copy',{text:DOUBAO_PROMPTS[activePromptKey].text})
 const btn=$('#copyPrompt'), span=btn.querySelector('span')
 span.textContent='已复制'
 btn.classList.add('copied')
 clearTimeout(copyPromptTimer)
 copyPromptTimer=setTimeout(()=>{span.textContent='复制提示词';btn.classList.remove('copied')},2000)
 notify('提示词已复制')
}
function uploadMode(isPublic){
 $('#privatePanel').hidden=isPublic
 $('#publicPanel').hidden=$('#site').hidden=!isPublic
 $('#privateMode').setAttribute('aria-pressed',String(!isPublic))
 $('#publicMode').setAttribute('aria-pressed',String(isPublic))
 if(isPublic){syncShareSelect();renderReceipts()}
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
/* ===== Staged Matte & 6x3 Live Preview Workbench ===== */
let staged=null, previewTimer=null, previewClipIdx=0, previewFrameIdx=0, previewBitmaps=[]
function clearStaged(){
 clearInterval(previewTimer);previewTimer=null;staged=null;previewBitmaps=[]
 $('#matteStage').hidden=true
 $('#drop').hidden=false
}
function rebuildStaged(autoSlice=false){
 if(!staged)return
 clearInterval(previewTimer);previewTimer=null
 let built
 if(staged.slice6x3 && staged.rawCanvases.length===1){
  try{built=sliceSprite6x3(staged.rawCanvases[0],staged.matteMode)}
  catch(err){
   if(!autoSlice || !(err instanceof SpriteLayoutError))throw err
   staged.slice6x3=false
  }
 }
 if(!built){
  const frames=[]
  for(const src of staged.rawCanvases){
   const c=document.createElement('canvas')
   const ratio=Math.min(1,480/src.width,360/src.height)
   c.width=Math.max(1,Math.round(src.width*ratio))
   c.height=Math.max(1,Math.round(src.height*ratio))
   c.getContext('2d').drawImage(src,0,0,c.width,c.height)
   matteCanvas(c,staged.matteMode)
   if(!frames.length && !hasValidSilhouette(c))throw Error('抠底后未检测到有效角色轮廓，请切换抠底方式。')
   frames.push(c.toDataURL('image/png').split(',')[1])
  }
  built={images:[frames],rates:[staged.rate],labels:null,rich:false}
 }
 staged.built=built
 previewClipIdx=0;previewFrameIdx=0
 const tabs=$('#matteClipTabs')
 if(built.images.length>1){
  tabs.hidden=false
  tabs.replaceChildren(...built.images.map((_,i)=>{
   const b=document.createElement('button');b.type='button'
   b.textContent=(built.labels&&built.labels[i])||('动作 '+(i+1))
   b.setAttribute('aria-pressed',String(i===previewClipIdx))
   b.onclick=()=>{previewClipIdx=i;previewFrameIdx=0;$$('#matteClipTabs button').forEach((x,k)=>x.setAttribute('aria-pressed',String(k===i)));startPreviewLoop()}
   return b
  }))
 }else{tabs.hidden=true;tabs.innerHTML=''}
 $$('#matteModeTabs button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.mm===staged.matteMode)))
 const sliceBtn=$('#matteSliceToggle')
 sliceBtn.hidden=staged.rawCanvases.length!==1
 sliceBtn.classList.toggle('on',!!staged.slice6x3)
 startPreviewLoop()
}
function startPreviewLoop(){
 clearInterval(previewTimer);previewTimer=null
 if(!staged||!staged.built)return
 const clip=staged.built.images[previewClipIdx]||staged.built.images[0]
 const fps=staged.built.rates[previewClipIdx]||12
 const canvas=$('#matteCanvas'), ctx=canvas.getContext('2d')
 previewBitmaps=clip.map(b64=>{const im=new Image();im.src='data:image/png;base64,'+b64;return im})
 const draw=()=>{
  const im=previewBitmaps[previewFrameIdx%previewBitmaps.length]
  if(!im||!im.complete||!im.naturalWidth)return
  ctx.clearRect(0,0,canvas.width,canvas.height)
  const s=Math.min(canvas.width/im.naturalWidth,canvas.height/im.naturalHeight)
  const dw=im.naturalWidth*s, dh=im.naturalHeight*s
  ctx.drawImage(im,(canvas.width-dw)/2,(canvas.height-dh)/2,dw,dh)
  previewFrameIdx=(previewFrameIdx+1)%previewBitmaps.length
 }
 previewBitmaps[0].onload=draw
 draw()
 if(previewBitmaps.length>1)previewTimer=setInterval(draw,Math.max(40,Math.round(1000/fps)))
}
$$('#matteModeTabs button').forEach(b=>b.onclick=()=>{
 if(!staged)return
 const prev=staged.matteMode
 staged.matteMode=b.dataset.mm
 try{rebuildStaged();hint.textContent='';hint.classList.remove('error')}
 catch(err){staged.matteMode=prev;hint.classList.add('error');hint.textContent=err.message}
})
$('#matteSliceToggle').onclick=()=>{
 if(!staged||staged.rawCanvases.length!==1)return
 const prev=staged.slice6x3
 staged.slice6x3=!prev
 try{rebuildStaged();hint.textContent='';hint.classList.remove('error')}
 catch(err){staged.slice6x3=prev;hint.classList.add('error');hint.textContent=err.message}
}
$('#matteCancel').onclick=()=>{clearStaged();hint.textContent=''}
$('#matteApply').onclick=async()=>{
 if(!staged||!staged.built)return
 $('#matteApply').disabled=true
 try{
  const name=Array.from(($('#matteName').value||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
  update(await req('importLocal',{name,frames:staged.built}))
  clearStaged()
  show('gallery','mine')
  notify($('#now').textContent+' 已上桌')
  scheduleStarPrompt(2500)
 }catch(err){
  hint.classList.add('error')
  hint.textContent=err.message||'导入失败'
 }finally{$('#matteApply').disabled=false}
}
const LOCAL_EXTRA_PRESETS=[
 {key:'wave',label:'打招呼'},
 {key:'look',label:'东张西望'},
 {key:'surprise',label:'惊喜彩蛋'},
 {key:'sleep',label:'打个盹'},
 {key:'jump',label:'开心跳跳'},
 {key:'stretch',label:'伸懒腰'}
]
let localSlotItems=[]
function updateLocalSlotStatus(){$('#addLocalSlot').disabled=localSlotItems.length>=9}
function addLocalSlot(spec){
 const item={key:spec.key,label:spec.label,required:!!spec.required,frames:null,rate:12}
 localSlotItems.push(item)
 const cardEl=document.createElement('div')
 cardEl.className='slotCard'+(item.required?' is-req':'')
 const box=document.createElement('label')
 box.className='slotDrop'
 box.innerHTML=icon('plus')+'<span class="slotName">'+item.label+'</span>'+(item.required?'<em class="reqTag">必填</em>':'')+'<img hidden alt=""><input type="file" accept="image/png,image/jpeg,image/webp,image/gif" aria-label="本机动作 '+item.label+'">'
 cardEl.append(box)
 if(!item.required){
  const foot=document.createElement('div')
  foot.className='slotFoot'
  const nameIn=document.createElement('input')
  nameIn.type='text';nameIn.maxLength=16;nameIn.value=item.label;nameIn.placeholder='动作名';nameIn.className='slotLabelIn';nameIn.setAttribute('aria-label','本机动作名称')
  nameIn.oninput=()=>{item.label=nameIn.value.trim()||'自定义动作';box.querySelector('.slotName').textContent=item.label}
  const del=document.createElement('button')
  del.type='button';del.className='slotDel';del.title='移除此动作';del.setAttribute('aria-label','移除此动作');del.innerHTML=icon('trash')
  del.onclick=()=>{const idx=localSlotItems.indexOf(item);if(idx>=0)localSlotItems.splice(idx,1);cardEl.remove();updateLocalSlotStatus()}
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
   const type=({'png':'image/png','jpg':'image/jpeg','jpeg':'image/jpeg','webp':'image/webp','gif':'image/gif'})[ext]
   if(!type)throw Error('仅支持 PNG、JPG、WebP 或 GIF 文件')
   if(f.size>12*1024*1024)throw Error('单个动作文件不能超过 12 MB')
   const extracted=await extractRawFrames(f,type)
   const frames=[]
   for(const c of extracted.canvases){
    matteCanvas(c,'auto')
    if(!frames.length && !hasValidSilhouette(c))throw Error('未检测到有效透明或纯色底角色。')
    frames.push(c.toDataURL('image/png').split(',')[1])
   }
   item.frames=frames;item.rate=extracted.rate
   img.src='data:image/png;base64,'+frames[0];img.hidden=false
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
 if(!localSlotItems[0]||!localSlotItems[0].frames){hintEl.textContent='请至少放入待机动作。';return}
 const filled=localSlotItems.filter(s=>!!s.frames)
 const name=Array.from(($('#localMultiName').value||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
 $('#saveLocalMulti').disabled=true
 try{
  const frames={images:filled.map(s=>s.frames),rates:filled.map(s=>s.rate),labels:filled.length>1?filled.map(s=>s.label):null,rich:false}
  update(await req('importLocal',{name,frames}))
  $('#localMultiName').value='';resetLocalSlots();setPrivateMode(false)
  show('gallery','mine')
  notify($('#now').textContent+' 已上桌')
  scheduleStarPrompt(2500)
 }catch(err){
  hintEl.textContent=err.message||'保存失败'
 }finally{$('#saveLocalMulti').disabled=false}
}
const drop=$('#drop'), localFile=$('#localFile'), chooseFile=$('#chooseFile'), choosePack=$('#choosePack'), hint=$('#localHint')
chooseFile.onclick=()=>localFile.click()
choosePack.onclick=async()=>{
 if(chooseFile.disabled)return
 chooseFile.disabled=choosePack.disabled=true
 hint.classList.remove('error')
 hint.textContent='正在读取 .wpet…'
 try{
  const zp=await req('pickLocalPack')
  if(!zp){hint.textContent='';return}
  await installLocalZipPack(zp,zp.name||'我的桌宠')
 }catch(e){
  hint.classList.add('error')
  hint.textContent=/[\u4e00-\u9fa5]/.test(e.message)?e.message:'无法读取角色包。'
 }finally{chooseFile.disabled=choosePack.disabled=false}
}
localFile.onchange=()=>{const file=localFile.files[0];localFile.value='';if(file)void importLocal(file)}
for(let event of ['dragover','drop'])window.addEventListener(event,e=>e.preventDefault())
drop.ondragover=e=>{e.preventDefault();drop.classList.add('over')}
drop.ondragleave=e=>{if(!drop.contains(e.relatedTarget))drop.classList.remove('over')}
drop.ondrop=e=>{
 e.preventDefault();drop.classList.remove('over')
 if(e.dataTransfer.files.length!==1){notify('每次请放入一个文件');return}
 void importLocal(e.dataTransfer.files[0])
}
async function installLocalZipPack(zp,fallbackName){
 hint.textContent='正在解码…'
 const {images,rates}=await decodePackClips(zp.clips,'local-pack',zp.rates)
 const name=Array.from((zp.name||fallbackName||'我的桌宠').trim()).slice(0,20).join('')||'我的桌宠'
 const frames={images,rates}
 if(zp.labels)frames.labels=zp.labels
 if(zp.rich)frames.rich=true
 update(await req('importLocal',{name,frames}))
 hint.textContent=''
 if(!$('#upload').hidden&&!$('#privatePanel').hidden)show('gallery','mine')
 notify($('#now').textContent+' 已上桌')
 scheduleStarPrompt(2500)
}
async function runExternalImport(){
 const ext=await req('consumeExternalImport')
 if(!ext)return
 if(ext.kind==='pack'){await installLocalZipPack(ext.pack,ext.name);return}
 const blob=new Blob([bytes(ext.data)],{type:ext.mime})
 const fakeExt=ext.mime.includes('mp4')?'mp4':ext.mime.includes('webm')?'webm':ext.mime.includes('webp')?'webp':ext.mime.includes('gif')?'gif':ext.mime.includes('jpeg')?'jpg':'png'
 await importLocal(new File([blob],(ext.name||'我的桌宠')+'.'+fakeExt,{type:ext.mime}))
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
 hint.textContent='正在处理…'
 try{
  const ext=(file.name.split('.').pop()||'').toLowerCase()
  const baseName=Array.from(file.name.replace(/\.[^.]+$/,'').trim()||'我的桌宠').slice(0,20).join('')
  if(ext==='wpet'||ext==='zip'){
   if(file.size>96*1024*1024)throw Error('拖拽导入请控制在 96 MB 以内。')
   const b64=await fileToBase64(file)
   const zp=await req('unpackLocalPack',{cover:b64})
   await installLocalZipPack(zp,baseName)
   return
  }
  if(ext==='mp4'||ext==='webm'){
   const extracted=await extractVideoFrames(file)
   staged={rawCanvases:extracted.canvases,rate:extracted.rate,matteMode:'auto',slice6x3:false,built:null}
   $('#matteName').value=baseName
   rebuildStaged()
   $('#drop').hidden=true;$('#matteStage').hidden=false;hint.textContent=''
   return
  }
  const type=({'png':'image/png','jpg':'image/jpeg','jpeg':'image/jpeg','webp':'image/webp','gif':'image/gif'})[ext]
  if(!type)throw Error('支持 PNG / JPG / WebP / GIF / MP4 / WebM / .wpet。')
  if(file.size>12*1024*1024)throw Error('单张图片不能超过 12 MB。')
  const extracted=await extractRawFrames(file,type)
  const firstInfo=detectBgMode(extracted.canvases[0].getContext('2d',{willReadFrequently:true}).getImageData(0,0,extracted.canvases[0].width,extracted.canvases[0].height))
  const ar=extracted.origW/Math.max(1,extracted.origH)
  const looksLike6x3=extracted.canvases.length===1 && extracted.origW>=600 && ar>=1.75 && ar<=2.25
  if(firstInfo.mode==='raw' && !looksLike6x3){
   const frames=extracted.canvases.map(c=>c.toDataURL('image/png').split(',')[1])
   if(!hasValidSilhouette(extracted.canvases[0]))throw Error('未检测到可见角色。')
   update(await req('importLocal',{name:baseName,frames:{images:[frames],rates:[extracted.rate]}}))
   hint.textContent=''
   if(!$('#upload').hidden&&!$('#privatePanel').hidden)show('gallery','mine')
   notify($('#now').textContent+' 已上桌')
   scheduleStarPrompt(2500)
   return
  }
  staged={rawCanvases:extracted.canvases,rate:extracted.rate,matteMode:'auto',slice6x3:looksLike6x3,built:null}
  $('#matteName').value=baseName
  rebuildStaged(looksLike6x3)
  $('#drop').hidden=true;$('#matteStage').hidden=false;hint.textContent=''
 }catch(e){
  clearStaged()
  hint.classList.add('error')
  hint.textContent=/[\u4e00-\u9fa5]/.test(e.message)?e.message:'文件无法处理，请更换素材。'
 }finally{chooseFile.disabled=choosePack.disabled=false}
}
/* ===== Open Zero-Friction Community Share ===== */
const EXTRA_PRESETS=[
 {key:'click',label:'点击'},
 {key:'drag',label:'拖拽'},
 {key:'wave',label:'打招呼'},
 {key:'look',label:'东张西望'},
 {key:'surprise',label:'惊喜彩蛋'},
 {key:'sleep',label:'打个盹'},
 {key:'jump',label:'开心跳跳'},
 {key:'stretch',label:'伸懒腰'}
]
let slotItems=[],cover,pubSource='local',pickedSubmitPack=null
function updateSlotStatus(){$('#addSlot').disabled=slotItems.length>=9}
function addPublicSlot(spec){
 const item={key:spec.key,label:spec.label,required:!!spec.required,data:null}
 slotItems.push(item)
 const cardEl=document.createElement('div')
 cardEl.className='slotCard'+(item.required?' is-req':'')
 const box=document.createElement('label')
 box.className='slotDrop'
 box.innerHTML=icon('plus')+'<span class="slotName">'+item.label+'</span>'+(item.required?'<em class="reqTag">必填</em>':'')+'<img hidden alt=""><input type="file" accept="image/webp,image/png"'+(item.required?' required':'')+' aria-label="'+item.label+'">'
 cardEl.append(box)
 if(!item.required){
  const foot=document.createElement('div')
  foot.className='slotFoot'
  const nameIn=document.createElement('input')
  nameIn.type='text';nameIn.maxLength=16;nameIn.value=item.label;nameIn.placeholder='动作名';nameIn.className='slotLabelIn';nameIn.setAttribute('aria-label','自定义动作名称')
  nameIn.oninput=()=>{item.label=nameIn.value.trim()||'自定义动作';box.querySelector('.slotName').textContent=item.label}
  const del=document.createElement('button')
  del.type='button';del.className='slotDel';del.title='移除此动作';del.setAttribute('aria-label','移除此动作');del.innerHTML=icon('trash')
  del.onclick=()=>{const idx=slotItems.indexOf(item);if(idx>=0)slotItems.splice(idx,1);cardEl.remove();updateSlotStatus()}
  foot.append(nameIn,del)
  cardEl.append(foot)
 }
 $('#slots').append(cardEl)
 const input=box.querySelector('input'),img=box.querySelector('img')
 input.onchange=async()=>{
  const f=input.files[0];item.data=null;img.hidden=true
  if(!f){updateSlotStatus();return}
  try{
   if(f.size>12*1024*1024)throw Error('单个动作不能超过 12 MB')
   const isPng=/\.png$/i.test(f.name)
   const result=await decode(new Uint8Array(await f.arrayBuffer()),isPng?'image/png':'image/webp')
   const b64=await fileToBase64(f)
   if(input.files[0]!==f)return
   item.data=b64
   img.src=(isPng?'data:image/png;base64,':'data:image/webp;base64,')+b64;img.hidden=false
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
 addPublicSlot({key:'click',label:'点击',required:false})
 addPublicSlot({key:'drag',label:'拖拽',required:false})
}
resetPublicSlots()
$('#addSlot').onclick=()=>{
 if(slotItems.length>=9)return
 const preset=EXTRA_PRESETS.find(p=>!slotItems.some(s=>s.key===p.key))||{key:'action_'+(slotItems.length+1),label:'动作 '+(slotItems.length+1)}
 addPublicSlot({...preset,required:false})
}
function syncShareSelect(){
 const sel=$('#shareLocalSelect')
 if(!sel||!state)return
 const list=state.items.filter(x=>x.id>=3&&x.id<10000)
 const prev=sel.value
 sel.replaceChildren(...(list.length?list.map(x=>{
  const o=document.createElement('option');o.value=String(x.id);o.textContent=x.name;return o
 }):[Object.assign(document.createElement('option'),{value:'',textContent:'暂无可分享角色'})]))
 if(prev && list.some(x=>String(x.id)===prev))sel.value=prev
}
function renderReceipts(){
 const box=$('#receiptList')
 if(!box||!state)return
 const list=state.receipts||[]
 box.hidden=!list.length
 box.replaceChildren(...list.map(r=>{
  const row=document.createElement('div');row.className='receiptRow'
  const sp=document.createElement('span');sp.textContent=r.name||r.id
  const btn=document.createElement('button');btn.type='button';btn.className='link';btn.textContent='撤回'
  btn.onclick=async()=>{
   btn.disabled=true
   try{update(await req('withdrawSubmission',{submissionId:r.id}));notify('已撤回')}
   finally{btn.disabled=false}
  }
  row.append(sp,btn)
  return row
 }))
}
function setPublicSource(mode){
 pubSource=mode
 $('#pubLocalBox').hidden=mode!=='local'
 $('#pubSlotsBox').hidden=mode!=='slots'
 $('#pubPackBox').hidden=mode!=='pack'
 $('#pubModeLocal').setAttribute('aria-pressed',String(mode==='local'))
 $('#pubModeSlots').setAttribute('aria-pressed',String(mode==='slots'))
 $('#pubModePack').setAttribute('aria-pressed',String(mode==='pack'))
 $$('#slots input[type=file]').forEach((inp,i)=>{inp.required=mode==='slots' && i===0})
}
$('#pubModeLocal').onclick=()=>setPublicSource('local')
$('#pubModeSlots').onclick=()=>setPublicSource('slots')
$('#pubModePack').onclick=()=>setPublicSource('pack')
$('#pickSubmitPack').onclick=async()=>{
 const res=await req('pickSubmitPack')
 if(!res)return
 pickedSubmitPack=res
 $('#pickSubmitPack span').textContent=res.fileName
 $('#submitPackInfo').textContent=(res.labels||[]).join(' · ')
 const nick=$('#send').elements.nick
 if(nick && !nick.value.trim() && res.name)nick.value=String(res.name).slice(0,30)
}
$('#send').onsubmit=async e=>{
 e.preventDefault()
 let f=e.target.elements
 let payload
 if(pubSource==='local'){
  const localId=Number($('#shareLocalSelect').value)
  if(!localId){notify('请先制作或选择一个角色');return}
  payload={name:f.nick.value.trim(),author:f.author.value.trim(),description:f.about.value.trim(),localId}
 }else if(pubSource==='pack'){
  if(!pickedSubmitPack){notify('请先选择 .wpet 或 .zip 角色包');return}
  payload={name:f.nick.value.trim(),author:f.author.value.trim(),description:f.about.value.trim(),usePack:true}
 }else{
  const filled=slotItems.filter(s=>!!s.data)
  if(!slotItems[0]?.data || !cover){notify('请至少上传待机动作');return}
  payload={name:f.nick.value.trim(),author:f.author.value.trim(),description:f.about.value.trim(),data:filled.map(s=>s.data),keys:filled.map(s=>s.key),labels:filled.map(s=>s.label),cover,usePack:false}
 }
 $('#post').disabled=true
 try{
  const receipt=await req('submit',payload)
  if(receipt?.id){
   const published=receipt.status==='auto_published'||receipt.status==='approved'
   const label=published?'已发布到角色广场':receipt.status==='pending_review'?'已提交，待检查':'已提交'
   $('#receipt').textContent=label+' · '+receipt.id
   e.target.reset();pickedSubmitPack=null;resetPublicSlots();setPublicSource('local')
   $('#pickSubmitPack span').textContent='选择 .wpet / .zip'
   $('#submitPackInfo').textContent=''
   update(await req('state',{id:innerWidth}))
  }
 }finally{$('#post').disabled=false}
}
const updateText=$('#updateText'), checkUpdate=$('#checkUpdate'), installUpdate=$('#installUpdate'), rollback=$('#rollback')
const automatic=$('#autoUpdate')
const storage={
 get(k){try{return localStorage.getItem(k)}catch{return null}},
 set(k,v){try{localStorage.setItem(k,v)}catch{}}
}
let checking=false
function updateBusy(busy) {checking=busy;checkUpdate.disabled=installUpdate.disabled=rollback.disabled=busy}
async function findUpdate(manual) {
 if(checking || state.test || !state.portable)return
 updateBusy(true);updateText.textContent='正在检查…'
 try {
  storage.set('wp-last-check',String(Date.now()))
  const release=await req('updates')
  const newer=!!release?.version
  storage.set('wp-next',newer?release.version:'')
  $('#gear').classList.toggle('has-update',newer)
  updateText.textContent=newer?'可用 v'+release.version+' · '+Math.ceil(release.size/1048576)+' MB':'当前为 '+state.displayVersion+'，暂无新版'
  checkUpdate.hidden=newer;installUpdate.hidden=!newer
 } catch(e) {
  updateText.textContent=manual?(e.message||'暂时连不上更新服务'):(state.displayVersion+' · 暂未查到更新')
  checkUpdate.hidden=false;installUpdate.hidden=true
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
 updateText.textContent=state.displayVersion
 const last=Number(storage.get('wp-last-check')||0)
 const due=!last || Date.now()<last || Date.now()-last>=86400000
 if(automatic.checked && due)void findUpdate(false)
 else if(automatic.checked && storage.get('wp-next') && storage.get('wp-next')!==state.version){
  $('#gear').classList.add('has-update');updateText.textContent='有新版可用，请检查'
 }
}
let starTimer=null, starSessionClosed=false
const starCard=$('#starCard')
function showStarCard(force){
 if(!starCard)return false
 if(!force && (starSessionClosed || storage.get('wp-star-done')==='1'))return false
 starCard.hidden=false;return true
}
function hideStarCard(persist){
 clearTimeout(starTimer);starTimer=null;starSessionClosed=true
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
 const shot=async key=>{await wait(350);await req('take',{key})}
 try{
  verify(!$('#gallery').hidden&&category==='mine','initial gallery mine shortcut')
  verify($$('#list article').length===4&&$('#list').textContent.includes('奶糖'),'mine initial built-ins')
  verify($$('#list .shareBtn').length===0,'zero share btn on built-ins')
  verify(!!$('#createPetCard')&&$$('#filters small').length===0&&$$('.badge').length===0,'clean tabs + zero badges + create card')
  verify(!$('#mineTools').hidden&&$$('#mineSubFilters button').length===4,'mine source sub-filters')
  $('#sub-local').click();verify($$('#list article').length===0,'mine sub local empty initially')
  $('#sub-builtin').click();verify($$('#list article').length===4,'mine sub builtin 4')
  $('#sub-all').click()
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
  // Check 3 Doubao prompt templates
  verify($$('#promptTabs button').length===3,'3 doubao prompt tabs')
  $('[data-tpl="sheet"]').click();verify($('#promptPreview').textContent.includes('6×3'),'sheet prompt preview')
  $('[data-tpl="video"]').click();verify($('#promptPreview').textContent.includes('绿幕'),'video prompt preview')
  $('[data-tpl="single"]').click()
  await shot('upload')
  // Check open public share UI (zero email, zero MP4)
  $('#publicMode').click()
  verify(!$('#publicPanel').hidden&&$('#privatePanel').hidden,'public share mode')
  verify(!$('#send input[type=email]')&&!$('#video'),'zero email and zero mp4 in open share')
  $('#pubModeSlots').click()
  verify($$('#slots input[type=file]').length===3,'public slots')
  $('#addSlot').click()
  verify($$('#slots input[type=file]').length===4,'add extra action slot')
  await shot('public')
  $('#slots .slotDel').click()
  verify($$('#slots input[type=file]').length===3,'remove extra action slot')
  $('#privateMode').click()
  // Test 1: Matte v3 green-screen auto-keying + live preview + 立即上桌
  let cGreen=document.createElement('canvas');cGreen.width=cGreen.height=240
  let cg=cGreen.getContext('2d')
  cg.fillStyle='#00FF00';cg.fillRect(0,0,240,240)
  cg.fillStyle='#ffffff';cg.beginPath();cg.arc(120,120,64,0,Math.PI*2);cg.fill()
  cg.fillStyle='#ff88aa';cg.beginPath();cg.arc(100,110,10,0,Math.PI*2);cg.fill()
  const greenFile=new File([await new Promise(ok=>cGreen.toBlob(ok))],'豆包绿幕.png',{type:'image/png'})
  await importLocal(greenFile)
  verify(!$('#matteStage').hidden && staged && staged.built && staged.built.images.length===1,'matte v3 preview staged')
  await shot('preview-matte')
  $('#matteApply').click()
  await until(()=>state.items.length===1 && state.items[0].name==='豆包绿幕','matte v3 installed')
  verify(state.active===state.items[0].id,'matte pet active')
  // Test 2: 6x3 sprite sheet auto-detection & slicing (3 actions)
  show('upload');uploadMode(false)
  let cSheet=document.createElement('canvas');cSheet.width=1200;cSheet.height=600
  let cs=cSheet.getContext('2d')
  cs.fillStyle='#00FF00';cs.fillRect(0,0,1200,600)
  for(let r=0;r<3;r++)for(let c=0;c<6;c++){
   cs.fillStyle=r===0?'#ffffff':r===1?'#ffdd88':'#aaddff'
   cs.beginPath();cs.arc(c*200+100,r*200+110-c*4,46,0,Math.PI*2);cs.fill()
  }
  const sheetFile=new File([await new Promise(ok=>cSheet.toBlob(ok))],'豆包三动作.png',{type:'image/png'})
  await importLocal(sheetFile)
  verify(!$('#matteStage').hidden && staged && staged.slice6x3 && staged.built.images.length===3,'6x3 auto slice 3 actions')
  $('#matteApply').click()
  await until(()=>state.items.length===2 && state.items.some(x=>x.name==='豆包三动作' && x.actions===3),'6x3 pet installed')
  // Test 3: Minimal management — rename, group, delete active pet, clean cache
  show('gallery','mine')
  const sheetItem=state.items.find(x=>x.name==='豆包三动作')
  openEditPet(sheetItem)
  await shot('edit-pet')
  $('#editName').value='豆包小团子';$('#editGroup').value='cartoon'
  $('#editForm').requestSubmit()
  await until(()=>state.items.some(x=>x.id===sheetItem.id && x.name==='豆包小团子' && x.group==='cartoon'),'rename+group')
  // Delete active pet -> must safely fall back to 奶糖
  const greenItem=state.items.find(x=>x.name==='豆包绿幕')
  update(await req('adopt',{id:greenItem.id}))
  update(await req('deletePet',{id:greenItem.id}))
  verify(state.active===kitten.id && !state.items.some(x=>x.id===greenItem.id),'delete active fallback kitten')
  // Test 4: Transparent PNG, GIF, animated WebP & .wpet export roundtrip
  show('upload');uploadMode(false)
  let src=$('#drop img');await src.decode()
  let canvas=document.createElement('canvas');canvas.width=canvas.height=320
  let ctx=canvas.getContext('2d')
  const asFile=async name=>new File([await new Promise(ok=>canvas.toBlob(ok))],name,{type:'image/png'})
  ctx.clearRect(0,0,320,320);ctx.drawImage(src,0,0,320,320)
  let file=await asFile('示例.png')
  await importLocal(file)
  verify(state.items.length===2&&state.active===state.items.find(x=>x.name==='示例').id,'transparent local PNG')
  verify(!$('#gallery').hidden&&category==='mine','route back to mine after import')
  await until(()=>!!covers.get(state.items.find(x=>x.name==='示例').key),'local cover')
  const exp=await req('exportWpetTest',{id:state.items.find(x=>x.name==='示例').id})
  verify(exp&&exp.ok&&exp.clips===1&&exp.bytes>100,'export wpet roundtrip')
  await shot('imported')
  show('upload')
  await importLocal(file);verify(state.items.length===2,'import duplicate')
  const gif=new Uint8Array([71,73,70,56,57,97,2,0,2,0,128,0,0,0,0,0,217,161,64,33,249,4,1,0,0,0,0,44,0,0,0,0,2,0,2,0,0,2,4,4,195,16,5,0,59])
  const animated=bytes(await req('sampleWebp'))
  await importLocal(new File([animated],'动图.webp',{type:'image/webp'}))
  verify(state.items.length===3&&$('#now').textContent==='动图','animated WebP')
  await importLocal(new File([gif],'透明示例.gif',{type:'image/gif'}))
  verify(state.items.length===4&&$('#now').textContent==='透明示例','GIF')
  // Test 5: Clean cache + built-in walk + search + 11 downloads
  const cleanRes=await req('cleanCache')
  verify(cleanRes && cleanRes.state,'cleanCache ok')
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
  verify(state.items.length===15,'gallery downloads + local')
  show('gallery','mine')
  $('#note').hidden=true
  await shot('test')
  $('main').scrollTop=$('main').scrollHeight
  await shot('test-bottom')
  await req('done',{name:'PASS 1.5 doubao prompts(3), JS Matte v3, 6x3 auto-slice, open zero-MP4/zero-email share UI, source filters, rename+group, active delete fallback, cache clean, 11 downloads & reload, community='+(remote?.length??'offline'),id:0})
 }catch(e){await req('done',{id:3,name:e.stack+' '+e.message})}
}
