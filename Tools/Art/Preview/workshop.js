'use strict'
const $ = id => document.getElementById(id)
const all = selector => [...document.querySelectorAll(selector)]
const {assets:baseAssets,stages,categories,variants=[]} = window.BM_ART
const examples = window.BM_EXAMPLES || []
const assets = baseAssets.concat(variants.map(v=>({...baseAssets[v.parent],...v})),examples)
if (examples.length) categories.push('예제 맵')
const layout = window.BM_LAYOUT
const icons = {
    play:'M6 4l13 8-13 8z',
    pause:'M8 5v14M16 5v14',
    step:'M5 5l9 7-9 7zM19 5v14',
    back:'M19 5l-9 7 9 7zM5 5v14',
    left:'M15 5l-7 7 7 7',right:'M9 5l7 7-7 7',
    swords:'M3 3l5 1 12 13-3 3L4 8zM13 20l7-7M19 19l2 2M15 9l5-5 1 4-4 4M9 14l-5 5 2 2 5-5M4 13l6 6',
    panels:'M3 4h18v16H3zM3 9h18M10 9v11',
    photo:'M3 4h18v16H3zM3 16l5-5 5 5 3-3 5 5M17 8a1 1 0 1 1-2 0 1 1 0 1 1 2 0',
    compare:'M12 2v20M9 5H3v14h6M15 5h6v14h-6M16 9l2 2-2 2M8 9l-2 2 2 2',
    folder:'M3 7V5a1 1 0 0 1 1-1h6l3 3h7a1 1 0 0 1 1 1v11H3zM3 10h18',
    search:'M16 10a6 6 0 1 1-12 0 6 6 0 1 1 12 0M15 15l6 6',
    expand:'M9 4H4v5M15 4h5v5M4 15v5h5M15 20h5v-5',
    collapse:'M4 9h5V4M15 4v5h5M4 15h5v5M15 20v-5h5',
    help:'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0M9 9a3 3 0 1 1 5 2l-2 2v1M12 17v.1',
    refresh:'M20 10a8 8 0 1 0-1 6M20 4v6h-6',
    return:'M8 5l-5 5 5 5M4 10h11a5 5 0 0 1 0 10h-3',
    eye:'M2 12Q12-3 22 12Q12 27 2 12M15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
    spark:'M9 4c1 5 3 7 7 8-5 1-6 2-7 8-1-5-2-7-7-8 5-1 6-3 7-8zM18 2v6M15 5h6M19 15v6M16 18h6',
    cast:'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
    grid:'M3 3h18v18H3zM9 3v18M15 3v18M3 9h18M3 15h18',
    copy:'M8 8h12v13H8zM4 17H3V3h13v2',
    zoom:'M16 10a6 6 0 1 1-12 0 6 6 0 0 1 12 0M15 15l6 6M7 10h6M10 7v6',
    minus:'M5 12h14',plus:'M5 12h14M12 5v14',
    close:'M6 6l12 12M6 18L18 6',
    target:'M19 12a7 7 0 1 1-14 0 7 7 0 1 1 14 0M12 2v5M12 17v5M2 12h5M17 12h5',
    pointer:'M5 3l15 8-7 2-3 7zM13 13l7 7'
}
function icon(node, key, text, label) {
    const svg = document.createElementNS('http://www.w3.org/2000/svg','svg')
    svg.setAttribute('viewBox','0 0 24 24')
    svg.setAttribute('aria-hidden','true')
    svg.setAttribute('class','i')
    const p = document.createElementNS(svg.namespaceURI,'path')
    p.setAttribute('d',icons[key])
    svg.append(p)
    node.replaceChildren(svg,text || '')
    if (label || !text && node.title) {
        node.title = label || node.title
        node.setAttribute('aria-label',node.title)
    }
}
function button(text, fn, title) {
    const b=document.createElement('button')
    b.textContent=text
    b.onclick=fn
    if (title) b.title=title
    return b
}
function mark(el, on) { el.setAttribute('aria-pressed',String(Boolean(on))) }
function isOn(el) { return el.getAttribute('aria-pressed') === 'true' }
function clamp(n,min,max) { return Math.max(min,Math.min(max,n)) }
function show(el, on) { el.hidden = !on }
function setText(id, text) { if ($(id).textContent!==text) $(id).textContent=text }
function selectOption(el, value, text) { el.add(new Option(text,value)) }
function number(n) { return String(n).padStart(2,'0') }
function code(i) { return (1+Math.floor(i/4))+'-'+(1+i%4) }
function file(i) { return assets[i].path.split('/').pop() }
let toastId
function notify(text) {
    setText('toast',text)
    show($('toast'),true)
    clearTimeout(toastId)
    toastId=setTimeout(()=>show($('toast'),false),3200)
}

const pages={select:'스테이지 선택',TitleScene:'타이틀',Settings:'설정',Pause:'일시정지',Results:'결과',CalibrationScene:'박자 보정',LevelEditor:'레벨 에디터'}
const movementClips=[
    ['거리 재기','Rack'],
    ['다리 위 전진','Mill'],
    ['가시 덤불 밀기','Thicket'],
    ['칼끝 겨누기','SpringCap'],
    ['잠수와 물보라','River'],
    ['돌다리 건너기','Viaduct'],
    ['갱도 추격','Mine'],
    ['고갯길 추격','Pass'],
    ['초소 지키기','Lookout'],
    ['거미줄 당기기','Workshop'],
    ['봉화 지키기','Beacon'],
    ['도개교 내리기','Deck'],
    ['빗장 풀기','Gate'],
    ['달빛 아래 결투','Cloister'],
    ['옆거울 깨기','TallGlass'],
    ['왕좌 무너뜨리기','Throne']
]
const clips=[
    [['방패로 밀기','ShieldDash'],['깃살 세 발','FanPlume']],
    [['팔 늘이기','FistPress'],['주먹과 점액','CoilFist']],
    [['뿌리 솟기','Taproot'],['가시와 열매','ThornVine']],
    [['연속 돌진','MushroomLunge'],['검기와 포자','Cap']],
    [['물수제비와 급류','RippleStone'],['갈라지는 물방울','DoubleWave']],
    [['두 번 베는 바위','AmberBoulder'],['큰 바위 받치기','Crusher']],
    [['집게 받치기','Clamp'],['톱니와 포탄','Cog']],
    [['급강하','DrakeDive'],['벼락과 돌풍','ThunderCloud']],
    [['엄니로 들이받기','TuskRush'],['초소의 궁수','MarchVane']],
    [['매듭과 독침','CrossSting'],['거미줄 끊기','ThreadHeart']],
    [['불길 받아내기','FireStream'],['여우불','FoxMask']],
    [['쇠뇌 일제사격','CutArrow'],['작살줄 끊기','RopeKnot']],
    [['방패 돌진','ShieldRam'],['떨어지는 철창','Grille']],
    [['돌아오는 칼바람','MoonReturn'],['연속 급강하','OwlSwoop']],
    [['회랑의 파편','TwinShard'],['거울 속 돌진','MirrorLunge']],
    [['기사와 종소리','ShieldKnight'],['왕의 사슬','CrownLink']]
]
const state = {view:'battle',stage:8,page:'select',clip:0,frame:0,id:0,soloFrame:0,playing:false,
    group:'전체',zoom:0,delta:[0,0],compare:false,sequence:false,ink:0,custom:new Map()}
const pictures = new Pictures(assets,onPicture,notify,connection)
const player = new ArtworkStage($('canvas'),pictures)
const searchIndex = []
const scopeByView = new Map(), uses = assets.map(()=>[]), lists = new Map(), strip = []
let refreshTicket=0, paintRequest=0, playStart=0, startFrame=0, lastTime=0
let detailImages=false, currentList=new Map(), visibleThumbs=new Set()
function pageKey() { return state.page==='select'?'select-'+stage().id:state.page }
function stage() { return stages[state.stage] }
function ranges() { return layout[stage().id] }
function movie() { return ranges()[state.clip] }
function moment() { return movie().frames[state.frame] }
function gridFor(i=state.id) { return state.custom.get(i) || assets[i].grid || [1,1,1,12] }
function groupFor(i) { return lists.get(assets[i].seq) || [i] }
function frameCount() { return gridFor()[2]>1 ? gridFor()[2] : groupFor(state.id).length }
function getFrame(n=state.soloFrame) {
    const [cols,rows,count]=gridFor()
    return count>1 ? [state.id,ArtworkStage.sheet(cols,rows,n)] : [groupFor(state.id)[n]??state.id,null]
}
function soloImage() { return state.sequence?getFrame():[state.id,null] }
function previousImage() {
    if (!state.sequence || !$('trace').checked) return null
    const count=frameCount()
    return count>1?getFrame((state.soloFrame+count-1)%count):null
}
function duration() { return state.view==='battle'?movie().frames.length:state.view==='solo' && state.sequence?frameCount():1 }
function rate() { return Number($('rate').value)*(state.view==='battle'?15:gridFor()[3]) }
function remember() {
    const key=state.view==='solo'?assets[state.id].path:state.view==='page'?state.page+'/'+stage().id:stage().id+'/'+state.clip
    try { history.replaceState(null,'','#'+state.view+'/'+encodeURI(key)) } catch {}
}
function indexArt() {
    for (const [i,a] of assets.entries()) {
        if (!a.seq) continue
        if (!lists.has(a.seq)) lists.set(a.seq,[])
        lists.get(a.seq).push(i)
    }
    function addPage(pageID,page,stageID) {
        const refs=new Set(layout[pageID].scene.map(r=>r[0]))
        for (const mark of layout[pageID].timeline?.marks || []) refs.add(mark[0])
        for (const r of layout[pageID].ui) if (r[6]!=null) refs.add(r[6])
        for (const i of refs) uses[i].push({page,stage:stageID})
        scopeByView.set(pageID,refs)
    }
    stages.forEach((s,si)=>{
        lists.set('Boss/'+s.boss,s.poses)
        const refs=new Set([...s.poses,...s.used])
        for (const i of s.used) if (assets[i].parent!=null) refs.add(assets[i].parent)
        for (const row of layout['hud-'+s.id].ui) {
            if (row[6]!=null) {
                refs.add(row[6])
                uses[row[6]].push({stage:si,clip:0,frame:0})
            }
        }
        layout[s.id].forEach((clip,ci)=>{
            const best=new Map()
            clip.frames.forEach((frame,fi)=>{
                for (const [id,x,y,w,h,,tint] of frame[0]) {
                    if (x<0 || x>1280 || y<0 || y>720) continue
                    const opacity=tint?parseInt(tint.slice(-2),16):255
                    const score=w*Math.abs(h)*opacity*(1-Math.abs(640-x)/2200)
                    if ((best.get(id)?.score||0) < score) best.set(id,{stage:si,clip:ci,frame:fi,score})
                }
            })
            best.forEach((hit,i)=>{
                uses[i].push(hit)
                if (assets[i].parent!=null) uses[assets[i].parent].push({...hit,variant:i})
            })
        })
        scopeByView.set(s.id,refs)
        addPage('select-'+s.id,'select',si)
    })
    for (const p in pages) if(p!=='select') addPage(p,p)
    for (const [i,a] of assets.entries()) {
        const terms=[a.name,a.path,a.src,...(a.roles||[]).flat()]
        const related=new Set(uses[i].map(hit=>hit.stage))
        stages.forEach((s,si)=>{
            const own=s.poses.includes(i) || s.base.includes(i)
            if (!own && !related.has(si)) return
            terms.push(code(si),s.name)
            for (const [id,skill,action] of s.shots||[]) {
                if (id===i || assets[id].parent===i) terms.push(assets[id].name,skill,action)
            }
            if (own || a.group==='보스' || a.group==='탄막') terms.push(s.title,s.boss,s.keywords)
        })
        searchIndex[i]=terms.join(' ').normalize('NFC').toLowerCase()
    }
}
function scope() {
    return scopeByView.get(state.view==='page'?pageKey():stage().id)
}
// 같은 PNG를 다른 색으로 쓴 맵은 편집기의 표식 이름을 보여 주고 파일은 원본을 연다.
function artName(i) {
    const shot=stage().shots?.find(([id])=>id===i || assets[id].parent===i && pictures.effective(id)===i)
    return assets[shot?.[0]??i].name
}
function rank(id) {
    const a=assets[id],s=stage()
    if (id===s.base[0]) return -20
    if (s.base.includes(id)) return s.base.indexOf(id)-20
    if (s.poses.includes(id)) return s.poses.indexOf(id)-15
    if (state.view==='page' && a.group.includes('UI')) return -10
    if (state.view==='page' && a.group==='에디터') return -9
    return categories.indexOf(a.group)
}
function whiteInk(i) {
    return /\/(EditorControls|Markers|NextStage|PrevStage|Exit|Open|AddEvent|AddNote|Copy|Delete|Duplicate|LeftArrow|Paste|PauseBtn|PlayBtn|PlayOnGameScene|RightArrow|SaveAsBtn|SaveBtn|SnapIcon|StopBtn|ZoomInBtn|ZoomOutBtn|MusicalNote|VerticalGradient|Flare|Dot|Block)\.png$/.test(assets[i].path)
}
function badge(i) {
    const node=currentList.get(i)
    if (!node) return
    const src=pictures.src(i)
    if (node.firstChild.getAttribute('src')!==src) node.firstChild.src=src
    node.classList.toggle('contrast',whiteInk(i))
    node.classList.toggle('changed',Boolean(pictures.items[i].override || pictures.files.has(i) || pictures.clipPath(i)))
    mark(node,state.id===i)
}
const seen = new IntersectionObserver(rows=>{
    for (const row of rows) {
        const id=+row.target.dataset.id
        if (currentList.get(id)!==row.target) continue
        if (row.isIntersecting) visibleThumbs.add(id)
        else visibleThumbs.delete(id)
    }
},{root:$('assets')})
function renderList(locate=false) {
    const root=$('assets')
    currentList.clear()
    visibleThumbs.clear()
    seen.disconnect()
    const search = $('search').value.normalize('NFC').toLowerCase().split(/\s+/).filter(Boolean)
    const active = scope()
    const shown=[]
    for (const [i,a] of assets.entries()) {
        if (pictures.effective(i)!==i) continue
        if ($('only').checked && !active.has(i)) continue
        if (state.group!=='전체' && a.group!==state.group) continue
        if (!search.every(word=>searchIndex[i].includes(word))) continue
        shown.push(i)
    }
    shown.sort((a,b)=>rank(a)-rank(b) || assets[a].name.localeCompare(assets[b].name,'ko',{numeric:true}))
    const nodes=document.createDocumentFragment()
    for (const i of shown) {
        const el=button('',()=>chooseArt(i,true),artName(i)+'\n'+assets[i].path)
        el.className='asset'
        el.dataset.id=i
        const img=document.createElement('img')
        img.alt=''
        img.decoding='async'
        img.loading='lazy'
        img.draggable=false
        const caption=document.createElement('span')
        caption.textContent=artName(i)
        el.append(img,caption)
        currentList.set(i,el)
        badge(i)
        nodes.append(el)
        seen.observe(el)
    }
    if (!shown.length) {
        const empty=document.createElement('div')
        empty.className='empty'
        empty.textContent='일치하는 그림이 없어요.'
        empty.append(document.createElement('br'),button('전체 그림에서 찾기',()=>{
            $('only').checked=false
            state.group='전체'
            renderList()
        }))
        nodes.append(empty)
    }
    root.replaceChildren(nodes)
    root.scrollTop=0
    const slots=variants.filter((_,n)=>pictures.files.has(baseAssets.length+n)).length
    setText('count',shown.length+' / '+(baseAssets.length+examples.length+slots))
    setText('scope',state.view==='page'?'이 화면에 쓰인 그림':'이 스테이지에 쓰인 그림')
    all('#groups button').forEach(el=>mark(el,el.textContent===state.group))
    if (locate) scrollToArt()
}
function scrollToArt() {
    const el=currentList.get(state.id)
    if (!el) return
    const root=$('assets'), rect=el.getBoundingClientRect(), box=root.getBoundingClientRect()
    if (rect.top<box.top || rect.bottom>box.bottom) root.scrollTop+=rect.top-box.top-20
}
function onPicture(i) {
    badge(i)
    if (i===state.id || groupFor(state.id).includes(i)) detailImages=true
    if (i===logo) $('mark').src=pictures.src(i)
    for (const thumb of document.querySelectorAll(':is(#scenes,#castGrid) [data-id="'+i+'"]')) thumb.src=pictures.src(i)
    queuePaint()
}
function queuePaint() {
    if (!paintRequest) paintRequest=requestAnimationFrame(paint)
}
function evaluateClip(c,frame) {
    return c.from+(c.to-c.from)*frame/(c.frames.length-1)
}
function paint() {
    paintRequest=0
    const battle=state.view==='battle', solo=state.view==='solo'
    const grid=isOn($('grid'))?gridFor():null
    const view={
        frame:state.frame,edges:isOn($('edges')),compare:state.compare,divider:Number($('split').value)/1000,
        ui:!battle || isOn($('hud')),editor:state.view==='page' && state.page==='LevelEditor',
        page:battle?layout['hud-'+stage().id]:layout[pageKey()],
        pose:battle?moment():null,total:ranges().at(-1).frames.at(-1)[3],
        solo:solo?[...soloImage(),state.zoom,state.delta,grid,previousImage(),state.ink,Number($('tipSide').value)]:null
    }
    player.draw(view)
    const frame=battle?state.frame:state.soloFrame
    $('time').value=frame
    if (battle) setText('clock',evaluateClip(movie(),frame).toFixed(2)+'박')
    if (solo) {
        setText('clock',(frame+1)+' / '+frameCount())
        setText('fit',state.zoom?Math.round(state.zoom*100)+'%':'맞춤')
    }
    if (detailImages) {
        updateDetails()
        for (const cell of strip) updateCell(cell)
        detailImages=false
    }
    const [idx,uv]=state.sequence && solo?getFrame():[state.id,null]
    const tile=$('tile').getContext('2d')
    tile.clearRect(0,0,520,364)
    ArtworkStage.fit(tile,pictures.image(idx),260,182,480,330,uv)
    for (const entry of strip) mark(entry.node,entry.index===state.soloFrame)
}
function stop() {
    if (state.playing && state.view==='solo') remember()
    state.playing=false
    icon($('play'),'play','','재생')
    icon($('runSheet'),'play','재생')
}
function toggle() {
    if (state.playing) {
        stop()
        return
    }
    if (duration()<=1) return
    state.playing=true
    startFrame=state.view==='battle'?state.frame:state.soloFrame
    playStart=performance.now()
    icon($('play'),'pause','','일시정지')
    if (state.view==='solo') icon($('runSheet'),'pause','멈춤')
    requestAnimationFrame(loop)
}
function loop(t) {
    if (!state.playing || t===lastTime) return
    lastTime=t
    const index=(startFrame+Math.floor(Math.max(0,t-playStart)*rate()/1000))%duration()
    if (index!==(state.view==='battle'?state.frame:state.soloFrame)) seek(index,false)
    requestAnimationFrame(loop)
}
function seek(value,pause=true) {
    if (pause) stop()
    const count=duration()
    const n=(Number(value)+count)%count
    if (state.view==='battle') state.frame=n
    else if (state.view==='solo') {
        state.soloFrame=n
        if (state.sequence && gridFor()[2]===1 && getFrame(n)[0]!==state.id) {
            const old=state.id
            state.id=getFrame(n)[0]
            badge(old)
            badge(state.id)
            setText('assetTitle',assets[state.id].name)
            setText('kind',assets[state.id].group)
            locations()
            updateDetails()
        }
        if (!state.playing) remember()
        if (!state.playing && strip[n]) {
            $('filmstrip').scrollLeft=Math.max(0,strip[n].node.offsetLeft-strip[0].node.offsetLeft-$('filmstrip').clientWidth/2)
        }
    }
    queuePaint()
}
function stageAssets() {
    const ids=new Set([state.id,...groupFor(state.id)])
    if (state.view==='battle') {
        for (const frame of movie().frames) for (const row of frame[0]) ids.add(row[0])
        for (const ui of layout['hud-'+stage().id].ui) if (ui[6]!=null) ids.add(ui[6])
    } else if (state.view==='page') for (const i of scope()) ids.add(i)
    return ids
}
function onScreen() {
    if ($('castSheet').open) {
        // 로컬 파일을 폴링할 때는 보이는 보스와 바로 옆 줄만 다시 읽는다.
        const grid=$('castGrid'), view=grid.getBoundingClientRect(), shown=new Set()
        for (const card of grid.children) {
            const area=card.getBoundingClientRect()
            if (area.bottom<view.top-64 || area.top>view.bottom+64) continue
            for (const img of card.querySelectorAll('img')) shown.add(Number(img.dataset.id))
        }
        return shown
    }
    const ids=new Set([state.id,...visibleThumbs,logo])
    if (state.view==='battle') {
        for (const row of moment()[0]) ids.add(row[0])
        for (const ui of layout['hud-'+stage().id].ui) if (ui[6]!=null) ids.add(ui[6])
    } else if (state.view==='page') for (const i of scope()) ids.add(i)
    if (state.view==='solo') for (const i of groupFor(state.id)) ids.add(i)
    return ids
}
async function prepare() {
    const ticket=++refreshTicket
    const delay=setTimeout(()=>{ if (ticket===refreshTicket) show($('busy'),true) },175)
    await pictures.prepare(stageAssets())
    clearTimeout(delay)
    if (ticket!==refreshTicket) return
    show($('busy'),false)
    detailImages=true
    queuePaint()
}
function updateDetails() {
    const i=state.id, info=assets[i], img=pictures.image(i), data=pictures.items[i]
    const [cols,rows,count]=gridFor()
    const w=img?.width || info.w, h=img?.height || info.h
    let warning=data.error
    if (!warning && (w%cols || h%rows)) warning='그림이 칸 수로 나누어지지 않아요.'
    if (!warning && (w!==info.w || h!==info.h)) warning='원본은 '+info.w+' × '+info.h+'입니다. 게임에서 여백과 중심을 확인하세요.'
    if (!warning && data.override) warning='이 창에서만 바뀌었어요. 되돌리면 저장된 그림이 보입니다.'
    setText('size',w+' × '+h+(count>1?'   '+count+'장':'')+(info.ppu?'   '+info.ppu+' PPU':''))
    $('size').title = info.guide ? '원화는 왼쪽 '+info.guide[0]+'px, 위 '+info.guide[1]+'px에서 시작해요. 크기는 '+info.guide[2]+' × '+info.guide[3]+'px입니다.' : ''
    setText('warning',warning || '')
    show($('warning'),Boolean(warning))
    $('reset').disabled=!data.override
    const parts=pictures.displayPath(i).split('/')
    const name=document.createElement('b')
    name.textContent=parts.pop()
    $('path').replaceChildren(parts.length?parts.join('/')+'/':'',name)
    $('path').title=pictures.displayPath(i)
}
function updateCell({node,index}) {
    const [id,uv]=getFrame(index)
    const img=pictures.image(id)
    const ctx=node.firstChild.getContext('2d')
    ctx.clearRect(0,0,88,88)
    ArtworkStage.fit(ctx,img,44,44,84,84,uv)
}
function filmstrip() {
    const [cols,rows,count,fps]=gridFor()
    $('columns').value=cols
    $('rows').value=rows
    $('frames').value=count
    $('frames').max=cols*rows
    $('fps').value=fps
    strip.length=0
    const n=frameCount()
    show($('anim'),n>1)
    show($('traceRow'),state.view==='solo' && state.sequence && n>1)
    if (n<=1) return
    const isSheet=count>1
    setText('animTitle',(isSheet?'시트 ':'동작 ')+n+'장')
    const area=$('filmstrip')
    area.replaceChildren()
    // 큰 사용자 시트에서도 전체 개수만큼 캔버스를 동시에 만들지 않는다.
    for (let k=0;k<Math.min(n,128);k++) {
        const [id]=getFrame(k)
        const label=isSheet?number(k+1)+'번째 칸':assets[id].name
        const b=button('',()=>{
            if (!isSheet) chooseArt(id,false)
            openSolo(true,k)
        },label)
        b.setAttribute('aria-label',label)
        b.className=whiteInk(id)?'frame contrast':'frame'
        const canvas=document.createElement('canvas')
        canvas.width=canvas.height=88
        b.append(canvas)
        area.append(b)
        strip.push({node:b,index:k})
    }
    if (n>128) {
        const more=document.createElement('small')
        more.textContent='나머지 칸은 재생 막대로 확인하세요.'
        area.append(more)
    }
    area.scrollLeft=Math.max(0,state.soloFrame*53-110)
}
function locateUse(hit) {
    stop()
    if (hit.stage!==undefined) state.stage=hit.stage
    if (hit.page) {
        state.view='page'
        state.page=hit.page
    } else {
        state.view='battle'
        state.clip=hit.clip
        state.frame=hit.frame
    }
    renderAll(true)
}
function locations() {
    const root=$('uses')
    root.replaceChildren()
    const entries=uses[state.id].filter(hit=>hit.variant==null || !pictures.files.has(hit.variant))
    entries.sort((a,b)=>Number(b.stage===state.stage)-Number(a.stage===state.stage))
    const added=new Set()
    for (const hit of entries) {
        const key=hit.page || String(hit.stage)
        if (added.has(key)) continue
        added.add(key)
        const label=hit.page?pages[hit.page]:code(hit.stage)+' '+stages[hit.stage].name
        root.append(button(label,()=>locateUse(hit)))
    }
    show($('where'),true)
    if (!entries.length) {
        const empty=document.createElement('small')
        empty.textContent='기록한 장면에는 없는 그림입니다. 그림만 보기에서 확인하세요.'
        root.append(empty)
    }
}
function showDetails() {
    const info=assets[state.id]
    setText('assetTitle',artName(state.id))
    $('proof').classList.toggle('contrast',whiteInk(state.id))
    const role=info.roles?.find(row=>row[0]===stage().id)
    setText('kind',role?role[1]:info.group)
    updateDetails()
    locations()
    filmstrip()
    detailImages=true
}
function selectArt(i) {
    const old=state.id
    state.id=i
    state.zoom=0
    state.delta=[0,0]
    state.soloFrame=gridFor()[2]>1?0:Math.max(0,groupFor(i).indexOf(i))
    state.sequence=gridFor()[2]===1 ? groupFor(i).length>1 : state.view==='solo' && !!state.ink
    badge(old)
    badge(i)
}
function chooseArt(i, jump) {
    stop()
    selectArt(i)
    if (state.view==='solo') {
        renderAll(false)
        return
    }
    if (jump) {
        const options=uses[i].filter(hit=>hit.variant==null || !pictures.files.has(hit.variant))
        const here=state.view==='page'?options.find(u=>u.page===state.page && (u.stage==null || u.stage===state.stage)):
            options.find(u=>u.stage===state.stage && !u.page && u.clip===state.clip)
        if (here && !here.page) state.frame=here.frame
        if (!here) {
            const hit=options.find(u=>u.stage===state.stage) || options[0]
            if (hit) return locateUse(hit)
            return openSolo(false)
        }
    }
    showDetails()
    prepare()
    queuePaint()
}
function openSolo(sequence, frame=state.soloFrame) {
    stop()
    state.view='solo'
    for(const el of all('.swatches button')) mark(el,el.dataset.bg===(whiteInk(state.id)?'dark':'check'))
    state.sequence=(sequence || state.ink>0 || gridFor()[2]===1) && frameCount()>1
    state.soloFrame=frame
    state.zoom=0
    state.delta=[0,0]
    renderAll(false)
}
function timeUI() {
    const solo=state.view==='solo'
    const total=duration()
    show($('timeRow'),total>1)
    $('time').max=total-1
    show($('scenes'),state.view==='battle')
    if (state.view==='battle') {
        const s=stage(), items=[...clips[state.stage],['마지막 일격'],movementClips[state.stage]]
        $('scenes').replaceChildren(...ranges().map((range,index)=>{
            const el=button('',()=>switchClip(index))
            const thumb=document.createElement('img')
            thumb.alt=''
            const [label,key]=items[index]
            const pick=key ? s.used.find(i=>assets[i].src==='Journey/'+key) ?? s.base[1] : s.poses[3]
            thumb.src=pictures.src(pick)
            thumb.dataset.id=pick
            const text=document.createElement('span')
            const title=document.createElement('b')
            title.textContent=label
            const caption=document.createElement('small')
            caption.textContent=range.from+' ~ '+Math.ceil(range.to)+'박'
            text.append(title,caption)
            el.append(thumb,text)
            mark(el,index===state.clip)
            return el
        }))
    }
    const hint=solo?'두 손가락이나 휠로 확대하고 그림을 끌어 옮기세요.':state.view==='page'?
        '버튼이나 그림을 누르면 해당 PNG를 찾습니다.':'화면에서 그림을 눌러 보세요. 재생 막대를 움직이면 한 장씩 볼 수 있어요.'
    setText('hint',hint)
}
function renderAll(refreshList=true) {
    const battle=state.view==='battle', page=state.view==='page', solo=state.view==='solo'
    for (const el of all('[data-view]')) mark(el, el.dataset.view===state.view)
    $('stage').value=state.stage
    $('page').value=state.page
    show($('chooseStage'),battle || (page && state.page==='select'))
    show($('choosePage'),page)
    show($('cast'),battle)
    setText('bossName',stage().title)
    $('cast').setAttribute('aria-label',stage().title+' / 보스와 탄막 모아 보기')
    show($('soloTools'),solo)
    show($('inkTest'),solo)
    show($('edges'),battle)
    show($('hud'),battle)
    $('canvas').classList.toggle('pan',solo)
    $('surface').dataset.bg=solo?document.querySelector('.swatches [aria-pressed=true]').dataset.bg:'dark'
    if (battle) state.frame=clamp(state.frame,0,movie().frames.length-1)
    if (refreshList) renderList()
    showDetails()
    timeUI()
    remember()
    prepare()
    queuePaint()
}
function switchClip(index) {
    stop()
    state.clip=index
    state.frame=0
    renderAll(false)
    toggle()
}
function openCast() {
    stop()
    $('castSheet').showModal()
    fillCast(isOn($('castShots')))
}
function fillCast(shots) {
    mark($('castShots'),shots)
    mark($('castBase'),!shots)
    const grid=$('castGrid')
    grid.classList.toggle('shots',shots)
    grid.replaceChildren()
    const labels=['대기','베기','방어','버티기']
    stages.forEach((s,si)=>{
        const card=document.createElement('section')
        const title=document.createElement('h3')
        const number=document.createElement('small')
        number.textContent=code(si)
        title.append(number,s.title)
        if (shots) {
            const place=document.createElement('span')
            place.textContent=s.name
            title.append(place)
        }
        card.append(title)
        if (si===state.stage) card.setAttribute('aria-current','true')
        const entries=shots?s.shots:s.base.map((id,index)=>[id,labels[index]])
        if (shots) card.style.setProperty('--columns',entries.length>10?Math.ceil(entries.length/2):entries.length)
        entries.forEach(([id,role,action])=>{
            const i=pictures.effective(id)
            const name=assets[id].name
            const detail=shots?role+' / '+action:role
            const label=s.name+' / '+name+' / '+detail
            const item=button('',()=>{
                $('castSheet').close()
                state.stage=si
                state.group='전체'
                $('search').value=''
                selectArt(i)
                const hit=uses[id].find(h=>h.stage===si && !h.page)
                if (hit) locateUse(hit)
                else openSolo(false)
                scrollToArt()
            },label)
            item.setAttribute('aria-label',s.title+' '+(shots?name+' ':'')+detail+' 보기')
            const img=document.createElement('img')
            img.src=pictures.src(i)
            img.dataset.id=i
            img.alt=''
            item.append(img)
            if (shots) {
                const caption=document.createElement('strong')
                caption.textContent=name
                const tag=document.createElement('span')
                tag.className=action==='방어'?'guard':'cut'
                tag.textContent=action
                const skill=document.createElement('div')
                skill.append(role,tag)
                item.append(caption,skill)
            } else item.append(role)
            card.append(item)
        })
        grid.append(card)
    })
    grid.scrollTop=0
    grid.querySelector('[aria-current]')?.scrollIntoView({block:shots?'start':'nearest'})
    pictures.refresh(onScreen())
}
function switchStage(i) {
    stop()
    state.stage=(Number(i)+stages.length)%stages.length
    state.clip=0
    state.frame=Math.round(movie().frames.length*.25)
    selectArt(stage().base[0])
    if ($('only').checked) state.group='전체'
    renderAll()
}
function switchView(view) {
    stop()
    if (view==='solo') return openSolo(false)
    state.view=view
    if (view==='page' && !scope().has(state.id)) {
        const main=({TitleScene:'Logo',LevelEditor:'EditorControls',Results:'Star_Filled_Perfect',
            Settings:'Sheet',Pause:'Sheet',CalibrationScene:'Track',select:'Chosen'})[state.page]
        const first=layout[pageKey()].ui.find(r=>r[6]!=null && file(r[6])===main+'.png') ||
            layout[pageKey()].ui.find(r=>r[6]!=null && !assets[r[6]].path.includes('Gradient'))
        if(first) selectArt(first[6])
    }
    if (view==='battle' && !scope().has(state.id)) selectArt(stage().base[0])
    if ($('only').checked) {
        state.group='전체'
        $('search').value=''
    }
    renderAll()
}
function changeZoom(scale,center=[640,360],from=center) {
    const old=state.zoom||player.fitZoom||1
    state.zoom=clamp(old*scale,.025,48)
    // 확대 전후에 포인터 아래에 있던 그림의 한 점이 그대로 손가락을 따라간다.
    state.delta=state.delta.map((offset,i)=>{
        const origin=i===0?640:360
        return center[i]-origin-(from[i]-origin-offset)*state.zoom/old
    })
    queuePaint()
}
function setCompare() {
    state.compare=!state.compare
    mark($('compare'),state.compare)
    show($('divider'),state.compare)
    if (state.compare) {
        $('split').value=500
        $('divider').style.setProperty('--pos','50%')
    }
    queuePaint()
}
function expand() {
    const wide=document.body.classList.toggle('wide')
    mark($('expand'),wide)
    icon($('expand'),wide?'collapse':'expand','',wide?'목록 열기':'미리 보기 넓히기')
}
function gridChange(reset=false) {
    stop()
    if (reset) {
        state.custom.delete(state.id)
    } else {
        const read=(id,max)=>clamp(Math.round(Number($(id).value))||1,1,max)
        const cols=read('columns',64), rows=read('rows',64)
        const n=cols*rows
        const count=Number($('frames').max)===n?read('frames',n):n
        state.custom.set(state.id,[cols,rows,count,read('fps',120)])
    }
    state.soloFrame=0
    state.sequence=frameCount()>1
    openSolo(state.sequence,0)
}
function playback() {
    if (state.view==='solo' && duration()===1 && frameCount()>1) openSolo(true)
    if (duration()>1) toggle()
}
function connection() {
    const folder=pictures.files.size>0
    const clips=pictures.clips
    const latest=clips.latest && pictures.find(clips.latest)
    const warning=clips.offline?'미리보기 창을 다시 열어 주세요.':clips.error?clips.error+' 확인 필요':''
    const value=folder?pictures.folderName+'  '+pictures.files.size+'장'+(pictures.live?' 연결됨':' 불러옴'):
        warning || (clips.count?'CLIP과 PNG 자동 갱신':
        pictures.sameRoot?'프로젝트 PNG 자동 갱신':'작업용 PNG 자동 갱신')
    setText('connection',value)
    $('connection').title=warning?'실시간 미리보기 창에서 오류를 확인하세요.':
        clips.count?'셀 목록에 있는 CLIP을 저장하면 그린 셀이 바뀝니다.':'CLIP을 연결하려면 실시간 미리보기.cmd를 실행하세요.'
    show($('clipJump'),!folder && latest!=null && Boolean(pictures.clipPath(latest)))
    if (latest!=null) $('clipJump').title=assets[latest].name+' 열기'
    icon($('folder'),folder?'return':'folder',folder?'연결 끊기':'작업 폴더 열기')
    $('light').classList.toggle('warn',folder?!pictures.live:Boolean(warning))
}
async function linked(map) {
    if (pictures.effective(state.id)!==state.id) selectArt(pictures.effective(state.id))
    connection()
    const index=stages.findIndex(s=>s.boss===map)
    if (index>=0) switchStage(index)
    else {
        const match=[...pictures.files.keys()].find(i=>scope().has(i)) ?? pictures.files.keys().next().value
        if (match!=null && !pictures.files.has(state.id)) selectArt(match)
        renderAll()
    }
    await pictures.refresh(onScreen(),true)
    if (pictures.files.size) notify(pictures.live?'그림을 저장하면 자동으로 바뀝니다.':'이 폴더는 저장한 뒤 다시 열어 주세요.')
}
async function folder() {
    if (pictures.files.size) {
        pictures.changeFolder()
        return linked()
    }
    if (!window.showDirectoryPicker) return $('pickFolder').click()
    try { await linked(await pictures.choose()) }
    catch (error) {
        if (error.name==='AbortError') return
        if (error.name==='SecurityError') return $('pickFolder').click()
        notify(error.message)
    }
}
async function importFile(file) {
    if (!file) return
    const id=state.id
    try {
        await pictures.put(id,file)
        if (id===state.id && state.view!=='solo') {
            const active=state.view==='battle'?moment()[0].some(row=>pictures.effective(row[0])===id):scope().has(id)
            if (!active) chooseArt(id,true)
        }
        notify('그림을 바꿔 봤어요. 원본은 그대로입니다.')
    } catch (error) {
        notify(error.message || 'PNG 파일을 확인하세요.')
    }
}
function bindFiles() {
    $('folder').onclick=folder
    $('pickFolder').onchange=async e=>{
        const input=e.target
        if (!input.files.length) return
        try { await linked(await pictures.fixed(input.files)) }
        catch(error) { notify(error.message) }
        input.value=''
    }
    $('import').onclick=()=>{ stop(); $('pickFile').click() }
    $('pickFile').onchange=e=>{
        importFile(e.target.files[0])
        e.target.value=''
    }
    $('reset').onclick=()=>{
        pictures.reset(state.id)
        pictures.refresh(onScreen(),true)
    }
    $('copy').onclick=async()=>{
        try {
            let path=pictures.displayPath(state.id)
            if (location.protocol==='file:' && !pictures.items[state.id].override && !pictures.files.has(state.id)) {
                const href=new URL(pictures.address(state.id),location.href)
                path=decodeURIComponent(href.pathname).replace(/^\/(?=[A-Za-z]:)/,'')
                if (/^[A-Za-z]:/.test(path)) path=path.replaceAll('/','\\')
            }
            await navigator.clipboard.writeText(path)
            notify('그림 경로를 복사했어요.')
        } catch {
            const range=document.createRange()
            range.selectNodeContents($('path'))
            const sel=window.getSelection()
            sel.removeAllRanges()
            sel.addRange(range)
            notify('Ctrl+C로 복사하세요.')
        }
    }
    $('reload').onclick=async()=>{
        await pictures.refresh(onScreen(),true)
        notify(pictures.items[state.id].error || '화면에 있는 그림을 다시 읽었어요.')
    }
    document.addEventListener('dragover',e=>{
        e.preventDefault()
        show($('dropzone'),true)
    })
    document.addEventListener('dragleave',e=>{
        if(!e.relatedTarget) show($('dropzone'),false)
    })
    document.addEventListener('drop',e=>{
        e.preventDefault()
        show($('dropzone'),false)
        if (e.dataTransfer.files.length!==1) return notify('선택한 자리에 넣을 PNG 한 장을 놓아 주세요.')
        importFile(e.dataTransfer.files[0])
    })
}
function bindCanvas() {
    const canvas=$('canvas')
    const contacts=new Map()
    function grip() {
        const [a,b]=contacts.values()
        return b ? [(a[0]+b[0])*.5,(a[1]+b[1])*.5,Math.hypot(a[0]-b[0],a[1]-b[1])] : a
    }
    function position(e) {
        const r=canvas.getBoundingClientRect()
        return [(e.clientX-r.left)*1280/r.width,(e.clientY-r.top)*720/r.height]
    }
    canvas.onpointerdown=e=>{
        if (e.button!==0) return
        const [x,y]=position(e)
        if (state.view==='solo') {
            if (contacts.size>=2) return
            canvas.setPointerCapture(e.pointerId)
            contacts.set(e.pointerId,[x,y])
            return
        }
        const hit=player.pick(x,y)
        if (!hit) return
        chooseArt(hit.id,false)
        if (!currentList.has(hit.id)) {
            state.group='전체'
            $('search').value=''
            renderList()
        }
        scrollToArt()
        if (hit.uv && gridFor()[2]>1) {
            const [cols,rows]=gridFor()
            const frame=Math.round(hit.uv[0]*cols)+cols*Math.round((1-hit.uv[1]-hit.uv[3])*rows)
            state.soloFrame=clamp(frame,0,gridFor()[2]-1)
            $('filmstrip').scrollLeft=Math.max(0,state.soloFrame*53-100)
        }
    }
    canvas.onpointermove=e=>{
        if (state.view!=='solo' || !contacts.has(e.pointerId)) return
        const old=grip()
        contacts.set(e.pointerId,position(e))
        const now=grip()
        if (old[2]>3 && now[2]>3) changeZoom(now[2]/old[2],now,old)
        else {
            state.delta=[state.delta[0]+now[0]-old[0],state.delta[1]+now[1]-old[1]]
            queuePaint()
        }
    }
    canvas.onpointerup=canvas.onpointercancel=canvas.onlostpointercapture=e=>contacts.delete(e.pointerId)
    canvas.addEventListener('wheel',e=>{
        if (state.view!=='solo') return
        e.preventDefault()
        changeZoom(e.deltaY<0?1.18:1/1.18,position(e))
    },{passive:false})
    $('split').oninput=e=>{
        $('divider').style.setProperty('--pos',e.target.value/10+'%')
        queuePaint()
    }
    $('compare').onclick=setCompare
    $('expand').onclick=expand
    $('more').onclick=()=>changeZoom(1.25)
    $('less').onclick=()=>changeZoom(.8)
    $('fit').onclick=()=>{
        state.zoom=0
        state.delta=[0,0]
        queuePaint()
    }
    for (const b of all('#inkTest [data-role]')) b.onclick=()=>{
        state.ink=Number(b.dataset.role)
        for(const item of all('#inkTest [data-role]')) mark(item,b===item)
        show($('tipSide'),state.ink===3)
        if(state.ink && !state.sequence && gridFor()[2]>1) openSolo(true)
        queuePaint()
    }
    $('tipSide').onchange=queuePaint
    for (const id of ['grid','edges','hud']) $(id).onclick=()=>{
        mark($(id),!isOn($(id)))
        queuePaint()
    }
    for (const b of all('.swatches button')) {
        b.setAttribute('aria-label',b.title)
        b.onclick=()=>{
            for (const item of all('.swatches button')) mark(item,b===item)
            $('surface').dataset.bg=b.dataset.bg
        }
    }
}
function bind() {
    for (const el of all('[data-icon]')) icon(el,el.dataset.icon,el.textContent)
    for (const el of all('[data-view]')) el.onclick=()=>switchView(el.dataset.view)
    for (const group of ['전체',...categories]) {
        $('groups').append(button(group,()=>{
            state.group=group
            if (group==='예제 맵') $('only').checked=false
            renderList()
        }))
    }
    $('clipJump').onclick=()=>{
        const i=pictures.find(pictures.clips.latest)
        if (i==null) return
        if (!currentList.has(i)) {
            $('only').checked=false
            $('search').value=''
            state.group=assets[i].group
            renderList()
        }
        selectArt(i)
        openSolo(true)
        scrollToArt()
    }
    stages.forEach((s,i)=>selectOption($('stage'),i,code(i)+'   '+s.name))
    for (const [p,label] of Object.entries(pages)) selectOption($('page'),p,label)
    $('only').onchange=()=>renderList()
    $('search').oninput=()=>renderList()
    $('page').onchange=e=>{
        state.page=e.target.value
        switchView('page')
    }
    $('cast').onclick=openCast
    $('castBase').onclick=()=>fillCast(false)
    $('castGrid').addEventListener('scrollend',()=>{ if ($('castSheet').open) pictures.refresh(onScreen()) })
    $('castShots').onclick=()=>fillCast(true)
    show($('castShots').parentElement,stages.every(s=>s.shots?.length))
    $('closeCast').onclick=()=>$('castSheet').close()
    $('castSheet').onclose=()=>$('castGrid').replaceChildren()
    $('stage').onchange=e=>switchStage(e.target.value)
    $('next').onclick=()=>switchStage(state.stage+1)
    $('prev').onclick=()=>switchStage(state.stage-1)
    $('time').oninput=e=>seek(e.target.value)
    $('play').onclick=playback
    $('rate').onchange=()=>{ if (state.playing) {stop();toggle()} }
    $('step').onclick=()=>seek((state.view==='battle'?state.frame:state.soloFrame)+1)
    $('back').onclick=()=>seek((state.view==='battle'?state.frame:state.soloFrame)-1)
    $('showSolo').onclick=()=>openSolo(false)
    $('trace').onchange=queuePaint
    $('runSheet').onclick=()=>{
        if (state.view==='solo' && state.sequence && state.playing) stop()
        else {
            if (state.view!=='solo' || !state.sequence) openSolo(true)
            toggle()
        }
    }
    for(const id of ['columns','rows','frames','fps']) $(id).onchange=()=>gridChange()
    $('resetGrid').onclick=()=>gridChange(true)
    $('locate').onclick=()=>{
        if (!scope().has(state.id)) $('only').checked=false
        state.group='전체'
        $('search').value=''
        renderList(true)
    }
    $('guide').onclick=()=>{
        stop()
        $('help').showModal()
    }
    $('closeHelp').onclick=()=>$('help').close()
    setText('helpPath','CLIP을 그릴 때는 실시간 미리보기.cmd로 작업실을 여세요. 셀 목록에 적힌 이름 그대로 저장하면 덧그린 셀만 바뀝니다. 비어 있는 셀은 작업용 PNG가 보입니다. '+(pictures.sameRoot?
        '여기서는 프로젝트의 Assets 폴더를 읽습니다. 원본을 보존하려면 복사해 둔 작업 폴더를 열어 주세요. PNG를 같은 이름으로 저장하면 화면에 반영됩니다.':
        'PNG는 작업용 폴더에서 같은 이름으로 저장하세요. 원본 폴더와 게임 파일은 그대로 남습니다.'))
    document.addEventListener('keydown',e=>{
        if (e.ctrlKey || e.metaKey || e.altKey || e.isComposing || $('help').open || $('castSheet').open) return
        if (e.key==='Escape') {
            if (document.body.classList.contains('wide')) expand()
            else if (state.compare) setCompare()
            else if (state.view==='solo') switchView('battle')
            return
        }
        if (/^(INPUT|SELECT|TEXTAREA)$/.test(e.target.tagName) &&
            (e.target.type!=='checkbox' || e.code==='Space')) return
        if (e.key.toLowerCase()==='c') setCompare()
        else if (e.code==='Space' && !e.repeat) {
            e.preventDefault()
            playback()
        } else if (e.key==='ArrowLeft' || e.key==='ArrowRight') {
            if (duration()<=1) return
            e.preventDefault()
            seek((state.view==='battle'?state.frame:state.soloFrame)+(e.key==='ArrowRight'?1:-1))
        }
    })
    document.addEventListener('visibilitychange',()=>{
        if (document.hidden) stop()
        else pictures.refresh(onScreen())
    })
    bindCanvas()
    bindFiles()
}
const logo=assets.findIndex(a=>a.path.endsWith('/Logo.png'))
function start() {
    indexArt()
    if (layout.LevelEditor.timeline) {
        player.track=new Image()
        player.track.onload=queuePaint
        player.track.src='data:image/png;base64,'+layout.LevelEditor.timeline.png
    }
    bind()
    $('mark').src=pictures.src(logo)
    let route
    try { route=decodeURI(location.hash.slice(1)).split('/') } catch { route=[] }
    if (route[0]==='page' && Object.hasOwn(pages,route[1])) {
        state.view='page'
        state.page=route[1]
        state.stage=Math.max(0,stages.findIndex(s=>s.id===route[2]))
        selectArt(layout[pageKey()].ui.find(r=>r[6]!=null)?.[6]??logo)
    } else if (route[0]==='solo') {
        state.view='solo'
        selectArt(pictures.find(route.slice(1).join('/'))??logo)
        $('only').checked=false
    } else {
        const i=stages.findIndex(s=>s.id===route[1])
        if (i>=0) state.stage=i
        state.clip=clamp(parseInt(route[2],10)||0,0,ranges().length-1)
        state.frame=Math.round((movie().frames.length-1)*.25)
        selectArt(stage().poses.find(i=>moment()[0].some(r=>r[0]===i))??stage().base[0])
    }
    connection()
    renderAll()
    if (location.protocol!=='file:') pictures.refresh(onScreen())
    document.fonts.ready.then(queuePaint)
    setInterval(()=>{
        if (document.hidden || $('help').open) return
        pictures.refresh(onScreen())
    },location.protocol==='file:'?1150:620)
}
start()
