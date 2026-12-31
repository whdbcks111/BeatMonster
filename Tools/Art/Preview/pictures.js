// 원본은 처음 읽은 상태로 두고, 작업 파일은 새 PNG를 끝까지 읽은 뒤 교체한다.
class Pictures {
    constructor(assets, changed, notify, connected) {
        this.assets = assets
        this.items = assets.map(() => ({serial: 0}))
        this.changed = changed
        this.notify = notify
        this.connected = connected
        this.clips = {}
        this.files = new Map()
        this.root = document.documentElement.dataset
        this.sameRoot = this.root.work === this.root.original
        this.live = false
        this.refreshing = false
        this.session = 0
        this.generation = 0
        this.watching = new Set()
        this.pathIds = new Map()
        this.sourceIds = new Map()
        this.names = new Map()
        assets.forEach((asset, i) => {
            if (asset.src) this.sourceIds.set(asset.src, i)
            if (asset.parent != null) return
            this.pathIds.set(this.norm(asset.path), i)
            const basename = this.norm(asset.path.split('/').pop())
            this.names.set(basename, this.names.has(basename) ? -1 : i)

        })
    }

    norm(path) {
        return path.replaceAll('\\', '/').normalize('NFC').toLowerCase()
    }

    find(path) {
        const parts = this.norm(path).split('/')
        const start = parts.indexOf('assets')
        if (start >= 0) return this.pathIds.get(parts.slice(start).join('/'))
        const suffix = '/' + parts.join('/')
        for (const [full, id] of this.pathIds) {
            if (full.endsWith(suffix) && parts.length > 1) return id
        }
        const match = this.names.get(parts.at(-1))
        return match === -1 ? undefined : match
    }

    address(i, original = false, rev = '') {
        const prefix = original ? this.root.original : this.root.work
        const query = original && this.sameRoot && location.protocol !== 'file:' ? '?original=1' : rev ? '?v=' + rev : ''
        return prefix + this.assets[i].path.split('/').map(encodeURIComponent).join('/') + query
    }

    clipPath(i) {
        if (this.items[i].override || this.files.has(i)) return
        return this.clips.active?.[this.assets[i].path]
    }

    displayPath(i) {
        const p = this.items[i].override
        if (p) return p.name
        if (this.files.has(i)) return this.folderName + '/' + this.files.get(i).path
        if (this.clipPath(i)) return this.clipPath(i)
        return (this.sameRoot ? '' : '작업용/') + this.assets[i].path
    }

    effective(i) {
        return this.files.has(i) ? i : this.assets[i]?.parent ?? i
    }

    src(i) {
        return this.image(i)?.src || this.address(i)
    }

    image(i, original = false) {
        const item = this.items[this.effective(i)]
        return original ? item.base : item.override?.image || item.work || item.base
    }

    async decode(url) {
        const pic = new Image()
        pic.decoding = 'async'
        pic.src = url
        await pic.decode()
        if (!pic.naturalWidth || !pic.naturalHeight) throw Error('빈 그림입니다.')
        return pic
    }

    async fileImage(file) {
        if (!/\.png$/i.test(file.name) || file.size > 64 * 1024 * 1024) throw Error('64MB 이하의 PNG를 선택하세요.')
        const header = new DataView(await file.slice(0, 24).arrayBuffer())
        if (header.byteLength < 24 || header.getUint32(0) !== 0x89504e47 || header.getUint32(4) !== 0x0d0a1a0a)
            throw Error('PNG를 읽지 못했습니다.')
        if (header.getUint32(16) * header.getUint32(20) > 4096 * 4096 * 4) throw Error('그림 크기를 줄여 주세요.')
        const url = URL.createObjectURL(file)
        try {
            return await this.decode(url)
        } catch (error) {
            URL.revokeObjectURL(url)
            throw error
        }
    }

    release(pic) {
        if (pic?.src?.startsWith('blob:')) URL.revokeObjectURL(pic.src)
    }

    async load(i, force = false, rev = '') {
        i = this.effective(i)
        const item = this.items[i]
        const entry = this.files.get(i)
        if (!force && item.loaded && !item.error && (!rev || rev === item.rev)) return
        if (item.loading && !force) return item.loading
        const serial = ++item.serial
        const job = (async () => {
            let pic
            try {
                if (!item.base) {
                    const base = await this.decode(this.address(i, true, this.session))
                    if (serial !== item.serial) return
                    item.base = base
                }
                if (entry) {
                    const file = await entry.get()
                    rev = file.lastModified + '-' + file.size
                    if (!force && item.loaded && item.rev === rev && !item.error) return
                    pic = await this.fileImage(file)
                } else if (this.sameRoot && !force && !rev && !item.loaded) {
                    pic = item.base
                } else {
                    pic = await this.decode(this.address(i, false, rev || Date.now()))
                }
                if (serial !== item.serial) {
                    this.release(pic)
                    return
                }
                const prev = item.work
                item.work = pic
                item.loaded = true
                item.rev = rev
                item.error = null
                this.changed(i)
                this.release(prev)
            } catch (error) {
                if (item.serial !== serial) return
                item.error = '그림을 읽는 중이에요. 저장이 끝나면 다시 확인할게요.'
                this.changed(i)
            } finally {
                if (item.serial === serial) item.loading = null
            }
        })()
        item.loading = job
        return job
    }

    async prepare(ids) {
        this.watching = new Set([...ids].map(i => this.effective(i)))
        await Promise.all([...this.watching].map(i => this.load(i)))
    }

    async put(i, file) {
        const image = await this.fileImage(file)
        this.release(this.items[i].override?.image)
        this.items[i].override = {image, name:file.name}
        this.changed(i)
    }

    reset(i) {
        this.release(this.items[i].override?.image)
        this.items[i].override = null
        this.changed(i)
    }

    // 폴더를 연결할 때 맵의 파일 이름이 바뀌었어도 level.json의 source를 우선한다.
    async connect(entries, name, live) {
        // 작업실 전체를 고른 경우 원본까지 덮어 읽지 않는다.
        const work = entries.filter(e => this.norm(e.path).startsWith('작업용/assets/'))
        if (work.length) entries = work
        if (entries.filter(e => /(^|\/)level\.json$/i.test(e.path)).length > 1)
            throw Error('여러 맵이 들어 있어요. 고칠 맵 하나의 폴더를 선택하세요.')
        const found = new Map()
        const paths = new Map(entries.map(e => [this.norm(e.path), e]))
        let map = null
        for (const entry of entries) {
            if (!/(^|\/)level\.json$/i.test(entry.path)) continue
            const level = await entry.get()
            if (level.size > 24 * 1024 * 1024) continue
            const contents = JSON.parse((await level.text()).replace(/^\uFEFF/, ''))
            const base = entry.path.slice(0, -'level.json'.length)
            for (const layer of contents.layers || []) {
                const i = this.sourceIds.get(layer.source)
                const png = paths.get(this.norm(base + layer.fileName))
                if (i !== undefined && png && /\.png$/i.test(png.path)) found.set(i, png)
            }
            if (found.size) map = contents.bossId
        }
        for (const entry of entries) {
            if (!/\.png$/i.test(entry.path)) continue
            const i = this.find(entry.path)
            if (i !== undefined && !found.has(i)) found.set(i, entry)
        }
        if (!found.size) throw Error('연결할 그림이 없습니다. 작업용 폴더나 맵의 level.json이 든 폴더를 선택하세요.')
        this.changeFolder(found, name, live)
        return map
    }

    changeFolder(found = new Map(), name = '', live = false) {
        const changed = new Set([...found.keys(), ...this.files.keys()])
        this.session++
        this.files = found
        this.folderName = name
        this.live = live
        for (const i of changed) {
            const item = this.items[i]
            item.serial++
            item.loaded = false
            item.loading = null
            item.rev = ''
            item.error = null
            this.release(item.work)
            item.work = null
        }
    }

    async choose() {
        let root = await window.showDirectoryPicker({mode:'read'})
        // 프로젝트를 열었을 때 Library나 다른 작업 폴더까지 읽지 않는다.
        for (const name of ['작업용','Assets']) {
            try { root = await root.getDirectoryHandle(name) }
            catch (e) { if (e.name !== 'NotFoundError' && e.name !== 'TypeMismatchError') throw e }
        }
        const rows = []
        const walk = async (dir, base, depth) => {
            if (depth > 10) return
            for await (const [name, handle] of dir.entries()) {
                if (handle.kind === 'directory') {
                    if (/^(\.|Library$|Temp$|Logs$|Packages$|ProjectSettings$|Plugins$|node_modules$|Build$)/i.test(name)) continue
                    await walk(handle, base + name + '/', depth + 1)
                } else if (/\.png$|^level\.json$/i.test(name)) {
                    rows.push({path:base + name, get:async () => (await dir.getFileHandle(name)).getFile()})
                    if (rows.length > 5000) throw Error('폴더가 너무 큽니다. 작업 중인 하위 폴더만 선택하세요.')
                }
            }
        }
        await walk(root, '', 0)
        return this.connect(rows, root.name, true)
    }

    async fixed(files) {
        const rows = [...files].map(file => ({
            path:file.webkitRelativePath.split('/').slice(1).join('/'), get:() => file
        }))
        return this.connect(rows, files[0].webkitRelativePath.split('/')[0], false)
    }

    async refresh(ids, force = false) {
        if (this.refreshing && !force) return
        this.refreshing = true
        const serial = ++this.generation
        const active = new Set([...ids].map(i => this.effective(i)))
        const current = new Set([...active, ...this.watching].map(i => this.effective(i)))
        try {
            let versions
            if (location.protocol !== 'file:' && (force || !this.retryAt || Date.now() >= this.retryAt)) {
                try {
                    const reply = await fetch('versions', {cache:'no-store'})
                    if (!reply.ok) throw Error()
                    versions = await reply.json()
                    this.retryAt = 0
                } catch {
                    this.retryAt = Date.now() + 2500
                }
                const clips = versions?.__clips || (this.clips.count ? {...this.clips, offline:true} : {})
                if (JSON.stringify(clips) !== JSON.stringify(this.clips)) {
                    const changed = new Set([...Object.keys(this.clips.active || {}), ...Object.keys(clips.active || {})])
                    this.clips = clips
                    this.connected?.()
                    for (const path of changed) {
                        const i = this.pathIds.get(this.norm(path))
                        if (i != null) this.changed(i)
                    }
                }
            }
            if (this.clips.offline) return
            const tasks = []
            for (const i of current) {
                const item = this.items[i]
                if (item.loading || item.override && !force) continue
                if (this.files.has(i)) {
                    if (!this.live && item.loaded && !force) continue
                    if (this.live && item.loaded && !item.error && !force) {
                        tasks.push((async () => {
                            const entry = this.files.get(i)
                            try {
                                const file = await entry.get()
                                if (entry !== this.files.get(i) || item.rev === file.lastModified + '-' + file.size) return
                            } catch { /* 파일을 교체하는 동안에는 다음 읽기에서 다시 시도한다. */ }
                            if (entry === this.files.get(i)) await this.load(i, true)
                        })())
                    } else tasks.push(this.load(i, force))
                } else if (versions) {
                    const rev = versions[this.assets[i].path]
                    if (force || !item.loaded || item.error || item.rev !== rev) tasks.push(this.load(i, force, rev))
                } else if (force || active.has(i) || item.error) {
                    // 로컬 파일로 연 경우 읽기 권한 없이도 화면에 있는 파일만 다시 디코딩한다.
                    tasks.push(this.load(i, true))
                }
            }
            await Promise.all(tasks)
        } finally {
            if (serial === this.generation) this.refreshing = false
        }
    }
}
