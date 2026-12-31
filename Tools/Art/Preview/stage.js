// Unity 좌표를 1280 × 720으로 기록했다. 실제 입력이나 곡의 시간을 여기서 다시 계산하지 않는다.
class ArtworkStage {
    constructor(canvas, pictures) {
        this.canvas = canvas
        this.ctx = canvas.getContext('2d')
        this.pictures = pictures
        this.masks = new WeakMap()
        this.bounds = new WeakMap()
        this.hits = []
        this.time = 0
    }

    static sheet(cols, rows, index) {
        return [(index % cols) / cols, 1 - (1 + Math.floor(index / cols)) / rows, 1 / cols, 1 / rows]
    }

    static fit(ctx, img, x, y, width, height, uv = null, stretch = false) {
        if (!img?.width || !img.height || width <= 0 || height <= 0) return
        const [u,v,w,h] = uv || [0,0,1,1]
        const sw = img.width * w, sh = img.height * h
        if (sw <= 0 || sh <= 0) return
        const k = Math.min(width / sw, height / sh)
        const dw = stretch ? width : sw * k, dh = stretch ? height : sh * k
        ctx.drawImage(img, img.width * u, Math.max(0, img.height * (1 - v - h)), sw, sh,
            x - dw / 2, y - dh / 2, dw, dh)
    }

    // 그림 자체의 명암은 남긴다. 외곽선을 만들 때만 실루엣을 단색으로 쓴다.
    tinted(img, color, flat = false) {
        if (!flat && (!color || color === 'FFFFFF')) return img
        const key = color + (flat ? 's' : 't')
        let colors = this.masks.get(img)
        if (!colors) {
            colors = new Map()
            this.masks.set(img, colors)
        }
        if (colors.has(key)) return colors.get(key)
        const buffer = document.createElement('canvas')
        buffer.width = img.width
        buffer.height = img.height
        const ctx = buffer.getContext('2d')
        ctx.drawImage(img,0,0)
        ctx.fillStyle = '#' + color
        ctx.globalCompositeOperation = flat ? 'source-in' : 'multiply'
        ctx.fillRect(0,0,img.width,img.height)
        if (!flat) {
            ctx.globalCompositeOperation = 'destination-in'
            ctx.drawImage(img,0,0)
        }
        // 박마다 색이 달라지는 배경의 복사본을 계속 쌓지 않는다.
        const limit = Math.max(1, Math.min(12, Math.floor(2500000 / (img.width * img.height))))
        if (colors.size >= limit) colors.delete(colors.keys().next().value)
        colors.set(key, buffer)
        return buffer
    }

    flow(role, w, h) {
        const ctx = this.ctx
        const pair = role <= -4
        const colors = pair ? ['#202644','#6394be','#bae2fa'] :
            role === -2 ? ['#245284','#54c8eb','#d5ffff'] : ['#982c25','#ff8532','#ffeb81']
        const at = t => {
            const arc = Math.sin(t * Math.PI)
            const y = pair ? (role === -4 ? -.17 : .14) * h :
                Math.sin(t * 10 + this.time * .32) * h * .048
            return y * arc
        }
        ctx.lineCap = 'round'
        for (let k=0;k<3;k++) {
            ctx.beginPath()
            for (let j=0;j<=36;j++) {
                const t=j/36
                ctx.lineTo(w*(t-.5),at(t)-h*.026*k)
            }
            ctx.strokeStyle = colors[k]
            ctx.lineWidth = h * (pair ? [.125,.09,.023] : [.26,.20,.085])[k]
            ctx.stroke()
        }
    }

    // 원본 하늘과 땅은 한쪽 끝을 고정하고 바깥의 얇은 띠만 반복한다.
    landscape(img, w, h, nx, ny, border) {
        const ctx=this.ctx
        const pw=w/nx, ph=h/ny, low=border[0]>0
        const boundary=low?h/2-ph:-h/2
        for (let i=0;i<Math.ceil(nx);i++) {
            const left=-w/2+i*pw
            ctx.drawImage(img,left,boundary,pw+.25,ph)
            if (low) ctx.drawImage(img,0,0,img.width,1,left,-h/2,pw+.25,Math.max(0,h-ph)+1)
            else ctx.drawImage(img,0,img.height-1,img.width,1,left,boundary+ph-1,pw+.25,Math.max(0,h-ph)+1)
        }
    }

    // Unity가 기록한 진행 방향을 따른다. 굴러가는 바위는 왼쪽, 철창은 아래쪽이 앞이다.
    // 새 PNG나 새 칸을 처음 볼 때만 투명 여백을 잰다. 시트의 아래쪽이 v=0이다.
    inkBounds(pic,uv) {
        const full = [.5,.5,1,1]
        // HTML을 직접 연 브라우저는 같은 폴더라도 파일의 픽셀 읽기를 허용하지 않을 수 있다.
        if (pic.src?.startsWith('file:')) return full
        let frames = this.bounds.get(pic)
        if (!frames) this.bounds.set(pic,frames=new Map())
        const key = uv?.join('/') || 'full'
        if (frames.has(key)) return frames.get(key)
        const probe = this.probe ||= document.createElement('canvas')
        const width = Math.max(1,Math.min(768,Math.round(pic.width*(uv?.[2]||1))))
        const height = Math.max(1,Math.min(768,Math.round(pic.height*(uv?.[3]||1))))
        probe.width = width
        probe.height = height
        const ctx = probe.getContext('2d',{willReadFrequently:true})
        ArtworkStage.fit(ctx,pic,width/2,height/2,width,height,uv,true)
        let data
        try {
            data=ctx.getImageData(0,0,width,height).data
        } catch (e) {
            if (e.name!=='SecurityError') throw e
            frames.set(key,full)
            return full
        }
        let minX=width,minY=height,maxX=0,maxY=0
        for(let y=0;y<height;y++) {
            for(let x=0,i=4*width*y+3;x<width;x++,i+=4) {
                if (data[i]<24) continue
                minX=Math.min(x,minX)
                minY=Math.min(y,minY)
                maxX=Math.max(x+1,maxX)
                maxY=Math.max(y+1,maxY)
            }
        }
        const box = maxX<=minX || maxY<=minY ? full :
            [(minX+maxX)/(2*width),1-(minY+maxY)/(2*height),(maxX-minX)/width,(maxY-minY)/height]
        if (frames.size>=4096) frames.clear()
        // 게임의 HoldFraming과 같은 기준으로, 여백이 20~35%인 구간에서만 조금씩 옮긴다.
        const margin = Math.max(Math.abs(box[0]-.5)+(1-box[2])*.5,Math.abs(box[1]-.5)+(1-box[3])*.5)
        const t=Math.max(0,Math.min(1,(margin-.2)/.15))
        const result=box.map((v,i)=>full[i]+(v-full[i])*t*t*(3-2*t))
        frames.set(key,result)
        return result
    }

    // 한 장짜리 내장 그림에만 원화 좌표를 적용한다. 새 시트와 예전 크기의 맵 그림은 자체 칸을 쓴다.
    artWindow(id,pic,uv) {
        const asset = this.pictures.assets[id]
        if (!asset?.guide || asset.w!==pic.width || asset.h!==pic.height || uv && (uv[2]!==1 || uv[3]!==1)) return null
        const [x,y,w,h] = asset.guide
        return [x/asset.w,1-(y+h)/asset.h,w/asset.w,h/asset.h]
    }

    holdBorder(pic,w,h,uv,edge,measure=true,large=false,guide=null) {
        const [dx,dy,radius,alpha] = edge || [1,0,Math.min(5,w*.08,h*.08),1]
        if (alpha <= 0 || radius <= 0) return
        if (!this.edgeMask) {
            this.edgeMask = document.createElement('canvas')
            this.edgeStamp = document.createElement('canvas')
        }
        const resolution = large ? 896 : 448
        if (this.edgeMask.width !== resolution) {
            this.edgeMask.width = this.edgeMask.height = resolution
            this.edgeStamp.width = this.edgeStamp.height = resolution
        }
        const buf = this.edgeMask, m = buf.getContext('2d')
        const k = Math.min(large ? 6 : 1,buf.width/(Math.max(w,h)+radius*3+4))
        // 큰 시트에서 지금 보이는 한 칸만 뽑아 세 가지 선을 그릴 때 돌려 쓴다.
        const stamp = this.edgeStamp, s = stamp.getContext('2d')
        const sw = Math.min(stamp.width,Math.ceil(w*k*2),Math.ceil(pic.width*(uv?.[2] || 1)))
        const sh = Math.min(stamp.height,Math.ceil(h*k*2),Math.ceil(pic.height*(uv?.[3] || 1)))
        s.globalCompositeOperation = 'source-over'
        s.clearRect(0,0,stamp.width,stamp.height)
        ArtworkStage.fit(s,pic,sw/2,sh/2,sw,sh,uv,true)
        // 외곽선용 복사본의 희미한 안개만 줄인다. 여덟 방향으로 겹쳐도 네모난 띠가 남지 않는다.
        s.globalCompositeOperation = 'destination-in'
        s.drawImage(stamp,0,0,sw,sh,0,0,sw,sh)
        s.globalCompositeOperation = 'source-in'
        m.clearRect(0,0,buf.width,buf.height)
        m.save()
        m.translate(buf.width/2,buf.height/2)
        const band = (color,size) => {
            s.fillStyle = '#'+color
            s.fillRect(0,0,sw,sh)
            const r = radius*size*k
            for (let i=0;i<8;i++) {
                const a = i*Math.PI/4
                m.drawImage(stamp,0,0,sw,sh,Math.cos(a)*r-w*k/2,Math.sin(a)*r-h*k/2,w*k,h*k)
            }
        }
        band('251738',1.4)
        band('8734EF',1.14)
        band('F5F3FF',.43)
        const [u,v,gw,gh] = guide || [0,0,1,1]
        const x = dx/(w*k*gw), y = -dy/(h*k*gh)
        const [cx,cy,bw,bh]=measure ? this.inkBounds(pic,guide || uv) : [.5,.5,1,1]
        const span=Math.abs(dx)*bw+Math.abs(dy)*bh
        const center=dx*(cx+(u-.5)/gw)+dy*(cy+(v-.5)/gh)
        const length = 1/Math.max(.00000001,x*x+y*y)
        const first=(center-.42*span)*length, last=(center-.02*span)*length
        const ramp = m.createLinearGradient(first*x,first*y,last*x,last*y)
        ramp.addColorStop(0,'#fff')
        ramp.addColorStop(.25,'#ffffffd7')
        ramp.addColorStop(.75,'#ffffff28')
        ramp.addColorStop(1,'#fff0')
        m.globalCompositeOperation = 'destination-in'
        m.fillStyle = ramp
        m.fillRect(-buf.width/2,-buf.height/2,buf.width,buf.height)
        m.globalCompositeOperation = 'destination-out'
        ArtworkStage.fit(m,pic,0,0,w*k,h*k,uv,true)
        m.restore()
        this.ctx.save()
        this.ctx.globalAlpha *= .95*alpha
        this.ctx.drawImage(buf,-buf.width/(2*k),-buf.height/(2*k),buf.width/k,buf.height/k)
        this.ctx.restore()
    }

    sprite(row,preview=false) {
        const [source,x,y,w,rawH,angle=0,ink='',role=0,uv,tx=0,ty=0,glow=0,hit=0,edge] = row
        const id=this.pictures.effective(source)
        const pic = this.pictures.image(id, this.original)
        if (!pic || !w || !rawH) return
        const ctx = this.ctx, h = Math.abs(rawH)
        ctx.save()
        ctx.translate(x,y)
        if (angle) ctx.rotate(angle * Math.PI/180)
        if (rawH < 0) ctx.scale(1,-1)
        if (ink) ctx.globalAlpha = parseInt(ink.slice(6),16) / 255
        if (role < -1) {
            this.flow(role,w,h)
            ctx.restore()
            return
        }
        const guide=this.artWindow(id,pic,uv)
        if (!preview && !this.original && ctx.globalAlpha > .19 && w > 6 && h > 6)
            this.hits.push({id,x,y,w,h,a:angle,uv,guide,flip:rawH<0})
        const tex = this.tinted(pic,ink.slice(0,6))
        const draw = (image, x=0, y=0, width=w, height=h) => ArtworkStage.fit(ctx,image,x,y,width,height,uv,true)
        if (role === 3 && (this.edges || preview)) {
            this.holdBorder(pic,w,h,uv,edge,preview || (!this.original && pic!==this.pictures.image(id,true)),preview,guide)
        } else if ((role === 1 || role === 2) && (this.edges || preview)) {
            const outer = role === 1 ? 'FFCA4D' : '63E9FF'
            const short = guide ? Math.min(w*guide[2],h*guide[3]) : Math.min(w,h)
            const line = role===1 ? Math.min(1.7,short*.053) : Math.min(2.8,short*.064)
            const ring = this.tinted(pic,outer,true)
            const alpha = ctx.globalAlpha
            ctx.shadowColor = '#' + outer
            ctx.shadowBlur = 4 + 7*Math.min(1,glow)
            ctx.globalAlpha = .66 * alpha
            for (let i=0;i<8;i++) {
                const a = i*Math.PI/4
                draw(ring, Math.cos(a)*line, Math.sin(a)*line)
            }
            ctx.shadowBlur = 0
            ctx.globalAlpha = alpha
        }
        if (tx > 0 || ty > 0) {
            const nx=tx||1, ny=ty||1
            ctx.beginPath()
            ctx.rect(-w/2,-h/2,w,h)
            ctx.clip()
            const border=this.pictures.assets[id].border
            if (border && ny>1) {
                this.landscape(tex,w,h,nx,ny,border)
                ctx.restore()
                return
            }
            const mx = Math.ceil((nx-1)/2), my = Math.ceil((ny-1)/2)
            for (let ix=-mx;ix<=mx;ix++)
                for (let iy=-my;iy<=my;iy++) draw(tex,ix*w/nx,iy*h/ny,w/nx+.25,h/ny+.25)
        } else {
            if (role === -1) ctx.filter = 'url(#wave)'
            draw(tex)
        }
        if (hit > .01 && this.edges) {
            ctx.globalAlpha *= .6 * hit
            draw(this.tinted(pic,'FFFFFF',true))
        }
        ctx.restore()
    }

    label(text, name, w, h, size, color, align, pl, pr) {
        const ctx = this.ctx
        const left = align.includes('Left'), right = align.includes('Right')
        const x = left ? -w/2+pl : right ? w/2-pr : (pl-pr)/2
        const lines = text.replace(/<\/?(?:b|i|color|size)(?:=[^>]+)?>/g,'').split('\n')
        const line = Math.min(size*1.26,h/lines.length)
        const diff = Math.max(0,h - line*lines.length)
        const y = align.includes('Upper') ? -diff/2 : align.includes('Lower') ? diff/2 : 0
        const max = Math.max(4,w - pl - pr)
        const outline = ['WorldNameLabel','StageStory','BossNameLabel','Combo'].includes(name)
        ctx.font = (size >= 21 || outline ? '700 ' : '500 ') + Math.max(7, Math.min(line,size)) + 'px Paper, "Malgun Gothic", sans-serif'
        ctx.textAlign = left ? 'left' : right ? 'right' : 'center'
        ctx.textBaseline = 'middle'
        ctx.fillStyle = '#' + color
        lines.forEach((value,i) => {
            const by = y + (i-(lines.length-1)/2)*line
            if (outline) {
                ctx.strokeStyle = '#161829e0'
                ctx.lineJoin = 'round'
                ctx.lineWidth = Math.max(2.5,size*.125)
                ctx.strokeText(value,x,by,max)
            }
            ctx.fillText(value,x,by,max)
        })
    }

    ui(rows, pose) {
        const ctx = this.ctx
        const anchor = pose && rows.find(row=>row[0]==='HeartMiddle')
        const hp = rows.find(row=>row[0]==='BossBarCombo')
        for (const row of rows) {
            const [name,px,py,w,h,bg,id,ink,fit,uv,text,size,color,align,r,pl,pr,,a,sx,sy] = row
            if (!w || !h) continue
            let x = px+w/2, y = py+h/2
            if (anchor && /^Heart(Left|Right|Middle)$/.test(name)) {
                x += pose[1]-anchor[1]-anchor[3]/2
                y += pose[2]-anchor[2]-anchor[4]/2
            }
            ctx.save()
            ctx.translate(x,y)
            if (a) ctx.rotate(a*Math.PI/180)
            if (sx < 0 || sy < 0) ctx.scale(Math.sign(sx),Math.sign(sy))
            if (!bg.endsWith('00')) {
                let width=w
                if (name==='BossBarHP' && pose && hp) width=hp[3]*Math.max(0,1-pose[3]/this.hitCount)
                ctx.fillStyle='#'+bg
                ctx.beginPath()
                ctx.roundRect(-w/2,-h/2,width,h,Math.max(0,r))
                ctx.fill()
            }
            if (id != null) {
                const pic = this.pictures.image(id,this.original)
                if (pic) {
                    ctx.globalAlpha = parseInt(ink.slice(6),16)/255
                    ArtworkStage.fit(ctx,this.tinted(pic,ink.slice(0,6)),0,0,w,h,uv,!['Contain','ScaleToFit'].includes(fit))
                    if (!this.original && ctx.globalAlpha > .13) this.hits.push({id,x,y,w,h,a,uv})
                    ctx.globalAlpha = 1
                }
            }
            const value=pose && name==='Combo'?pose[3]+'  COMBO':text
            if (value) this.label(value,name,w,h,size,color,align,pl,pr)
            ctx.restore()
        }
    }

    solo(id, uv, zoom, delta, grid, previous, role=0, side=0) {
        const ctx = this.ctx
        const pic = this.pictures.image(id,this.original)
        if (!pic) return
        const w = pic.width*(uv?.[2] || 1), h = pic.height*(uv?.[3] || 1)
        const z = zoom || Math.min(1120/w,606/h)
        this.fitZoom = Math.min(1120/w,606/h)
        ctx.save()
        ctx.translate(640+delta[0],360+delta[1])
        ctx.imageSmoothingEnabled = z < 2
        // 두 장의 캔버스 중심과 픽셀 배율을 맞춰 손끝이 어느 만큼 이동했는지 본다.
        if (previous) {
            const [before, frame] = previous
            const ref = this.pictures.image(before,this.original)
            if (ref) {
                ctx.save()
                ctx.globalAlpha *= .26
                ArtworkStage.fit(ctx,ref,0,0,ref.width*(frame?.[2] || 1)*z,ref.height*(frame?.[3] || 1)*z,frame)
                ctx.restore()
            }
        }
        const guide = this.artWindow(id,pic,uv)
        if (role) {
            const gw = guide ? w*guide[2] : w, gh = guide ? h*guide[3] : h
            const scale=(role===3 ? 124 : 54)/Math.max(gw,gh)
            const [dx,dy]=[[1,0],[-1,0],[0,1],[0,-1]][side]
            const edge=[dx,dy,Math.min(4.7,.082*Math.min(gw,gh)*scale),1]
            ctx.save()
            ctx.scale(z/scale,z/scale)
            this.sprite([id,0,0,w*scale,h*scale,0,'',role,uv,0,0,.7,0,edge],true)
            ctx.restore()
        } else ArtworkStage.fit(ctx,pic,0,0,w*z,h*z,uv)
        if (grid) {
            ctx.beginPath()
            ctx.strokeStyle='#248574bf'
            ctx.lineWidth=1.6
            ctx.rect(-w*z/2,-h*z/2,w*z,h*z)
            const [cols,rows] = uv ? [1,1] : grid
            for (let x=1;x<cols;x++) {
                ctx.moveTo(w*z*(x/cols-.5),-h*z/2)
                ctx.lineTo(w*z*(x/cols-.5),h*z/2)
            }
            for (let y=1;y<rows;y++) {
                ctx.moveTo(-w*z/2,h*z*(y/rows-.5))
                ctx.lineTo(w*z/2,h*z*(y/rows-.5))
            }
            ctx.stroke()
            if (guide && cols===1 && rows===1) {
                const [u,v,gw,gh]=guide
                ctx.strokeStyle='#3260b9'
                ctx.lineWidth=2
                ctx.strokeRect((u-.5)*w*z,(.5-v-gh)*h*z,gw*w*z,gh*h*z)
            }
            ctx.beginPath()
            ctx.strokeStyle='#df6548da'
            ctx.lineWidth=1.5
            ctx.setLineDash([6,6])
            ctx.moveTo(0,-h*z/2-25)
            ctx.lineTo(0,h*z/2+25)
            ctx.moveTo(-w*z/2-25,0)
            ctx.lineTo(w*z/2+25,0)
            ctx.stroke()
        }
        ctx.restore()
    }

    draw(view) {
        const ctx = this.ctx
        this.hits.length = 0
        this.time = view.frame
        this.edges = view.edges
        this.hitCount = view.total || 1
        const draw = original => {
            this.original = original
            ctx.clearRect(0,0,1280,720)
            if (view.solo) {
                this.solo(...view.solo)
                return
            }
            ctx.fillStyle = view.editor ? '#1a1c1f' : '#27343c'
            ctx.fillRect(0,0,1280,720)
            const rows = view.pose ? view.pose[0] : view.page.scene
            for (const s of rows) this.sprite(s)
            if (view.ui) this.ui(view.page.ui,view.pose)
            if (view.page.timeline && this.track?.naturalWidth) {
                const {x,y,w,h,marks}=view.page.timeline
                ctx.save()
                ctx.translate(x,y)
                ctx.beginPath()
                ctx.rect(0,0,w,h)
                ctx.clip()
                ctx.drawImage(this.track,0,0,w,h)
                const start=this.hits.length
                for (const mark of marks) this.sprite(mark)
                for (let i=start;i<this.hits.length;i++) {
                    this.hits[i].x+=x
                    this.hits[i].y+=y
                }
                ctx.restore()
            }
        }
        draw(false)
        if (view.compare) {
            ctx.save()
            ctx.beginPath()
            ctx.rect(0,0,1280*view.divider,720)
            ctx.clip()
            draw(true)
            ctx.restore()
        }
    }

    pick(x,y) {
        // 외곽선과 큰 빛의 사각형에 뒤쪽의 탄이 가리지 않도록 작은 그림부터 찾는다.
        const hit = []
        for (const item of this.hits) {
            const a = (item.a||0)*Math.PI/180, dx=x-item.x, dy=y-item.y
            const [u,v,gw,gh]=item.guide || [0,0,1,1]
            const tx = ((dx*Math.cos(a)+dy*Math.sin(a))/item.w+.5-u)/gw-.5
            const ty = ((-dx*Math.sin(a)+dy*Math.cos(a))/item.h*(item.flip?1:-1)+.5-v)/gh-.5
            if (Math.abs(tx)>.5 || Math.abs(ty)>.5) continue
            const asset = this.pictures.assets[item.id]
            const plain = /\/(Block|Dot|Flare|VerticalGradient|SkyFade)\.png$/.test(asset.path)
            const k = (plain ? 1e8 : 0) + (tx*tx+ty*ty+.15)*item.w*gw*item.h*gh
            hit.push({...item,k})
        }
        hit.reverse().sort((a,b)=>a.k-b.k)
        return hit[0]
    }
}
