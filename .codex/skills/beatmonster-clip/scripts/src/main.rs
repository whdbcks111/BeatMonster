use csp_format::{
    ClipFile, LayerKind, NewCanvas, RgbaImage,
    animation::FrameState,
    cmt::{self, Document, Node, Value as V},
    edit::{NewLayer, new_external_id, new_uuid},
    render::render_frame,
    rusqlite::params,
};
use serde::Deserialize;
use std::{fs, path::Path};
type Result<T> = std::result::Result<T, Box<dyn std::error::Error>>;

// 아래에서 위로 쌓는다. 타임라인에는 이 세 레이어를 담는 폴더만 지정한다.
const PAINT_LAYERS: [&str; 3] = ["밑색", "그림자", "선화"];

#[derive(Deserialize)]
struct Scene {
    guide_alpha: Option<f64>,
    width: u32,
    height: u32,
    title: String,
    fps: f64,
    frames: i64,
    cels: Vec<Part>,
    keys: Vec<(i64, usize)>,
}
#[derive(Deserialize)]
struct Part {
    name: String,
    file: Option<String>,
    x: Option<i64>,
    y: Option<i64>,
    alpha: Option<f64>,
    layers: Option<Vec<Part>>,
}

fn node(name: &str, props: &[(&str, &str)], children: Vec<Node>) -> Node {
    let mut n = Node::new(name, V::Null);
    n.attributes = props
        .iter()
        .map(|(k, v)| (k.to_string(), v.to_string()))
        .collect();
    n.children = children;
    n
}

fn mixer(ver: &str, end: f64, name: &str) -> Result<Vec<u8>> {
    let full = ver == "0110";
    let array = if full {
        V::DoubleArray(vec![0.])
    } else {
        V::SingleArray(vec![0.])
    };
    let span = |key: &str| {
        node(
            key,
            &[],
            vec![
                Node::new("Start", V::Double(0.)),
                Node::new("End", V::Double(end)),
                Node::new("Rate", V::Double(60.)),
            ],
        )
    };
    let mut cel = node("Param", &[("Name", "ImageCelName"), ("Tag", name)], vec![]);
    cel.value = V::Int32(0);
    let mut mark = Node::new("Param", V::Int32(0));
    mark.attributes.push(("Name".into(), "ImageCelMark".into()));
    let info = node(
        "AnimInfo",
        &[],
        vec![
            mark,
            cel,
            node(
                "FCurve",
                &[("Type", "ImageCelName")],
                vec![
                    Node::new("Frame", array.clone()),
                    Node::new("Value", array),
                    Node::new("Interp", V::StringArray(vec!["Constant".into()])),
                    Node::new("Tag", V::StringArray(vec![name.to_string()])),
                ],
            ),
        ],
    );
    let motion = node(
        "MotionBlend",
        &[],
        vec![
            Node::new("ShiftBlend", V::Double(-0.)),
            Node::new("NextBlend", V::Double(0.)),
            Node::new("BlendEnable", V::Byte(0)),
        ],
    );
    let time = node("TimeInfo", &[], vec![Node::new("Rate", V::Double(60.))]);
    let main = node(
        "ActionNodeClip",
        &[("Name", "")],
        vec![span("TimeClip"), span("MotionClip"), motion, time, info],
    );
    let root = node(
        "celsysdocument",
        &[("version", "1.0.0")],
        vec![
            node(
                "Version-Information",
                &[],
                vec![
                    Node::new("Software", V::String("CLIP STUDIO".into())),
                    Node::new("Version", V::String("2.1.0".into())),
                ],
            ),
            node(
                "General",
                &[("Version", if full { "2.1.0" } else { "2.0.0" })],
                vec![main],
            ),
        ],
    );
    Ok(Document {
        version: ver.to_string(),
        root,
    }
    .to_bytes()?)
}

fn source_layer(f: &mut ClipFile, dir: &Path, parent: i64, p: &Part) -> Result<i64> {
    let id = match (&p.file, &p.layers) {
        (Some(path), None) => {
            let layer = f.add_layer(parent, NewLayer::Raster, &p.name)?;
            let image = RgbaImage::from_png(&fs::read(dir.join(path))?)?;
            let x = p.x.unwrap_or(0);
            let y = p.y.unwrap_or(0);
            if x < 0
                || y < 0
                || x > f.canvas.width as i64 - i64::from(image.width)
                || y > f.canvas.height as i64 - i64::from(image.height)
            {
                return Err(format!("캔버스를 벗어나는 레이어입니다. {}", p.name).into());
            }
            f.set_layer_pixels(layer, &image, (x, y))?;
            layer
        }
        (None, Some(parts)) => {
            let layer = f.add_layer(parent, NewLayer::Folder, &p.name)?;
            for part in parts {
                source_layer(f, dir, layer, part)?;
            }
            layer
        }
        _ => return Err("셀의 원본 레이어가 없습니다.".into()),
    };
    if let Some(alpha) = p.alpha
        && alpha != 1.
    {
        if !(0.0..=1.0).contains(&alpha) {
            return Err("레이어의 불투명도는 0부터 1 사이여야 합니다.".into());
        }
        f.set_layer_opacity(id, alpha)?;
    }
    Ok(id)
}

fn timeline(f: &mut ClipFile, s: &Scene, active: i64) -> Result<()> {
    let db = f.database();
    db.execute_batch("ALTER TABLE Layer ADD COLUMN AnimationFolder INTEGER DEFAULT NULL;
 ALTER TABLE Canvas ADD COLUMN TimeLineNameFormat INTEGER;
 ALTER TABLE Canvas ADD COLUMN TimeLineEditMode INTEGER;
 ALTER TABLE Canvas ADD COLUMN OnionSkinStatus INTEGER;
 ALTER TABLE Canvas ADD COLUMN TimeLineResizeQuality INTEGER;
 ALTER TABLE Canvas ADD COLUMN TimeLineUseNameFormat INTEGER;
 ALTER TABLE Canvas ADD COLUMN TimeLineFrameDisplay INTEGER;
 UPDATE Canvas SET TimeLineNameFormat=0,TimeLineEditMode=1,OnionSkinStatus=1,TimeLineResizeQuality=3,TimeLineUseNameFormat=0,TimeLineFrameDisplay=1;
 UPDATE AnimationCutBank SET FirstTimeLine=1, CurrentIndex=0, Enable=1;
 CREATE TABLE TimeLine(_PW_ID INTEGER PRIMARY KEY AUTOINCREMENT,MainId INTEGER,BankId INTEGER,NextTimeLine INTEGER,
 NextScenario INTEGER,FirstTrack INTEGER,LabelFirstIndex INTEGER,TimeLineUuid BLOB,TimeLineName TEXT,
 SceneIndexForName INTEGER,CutIndexForName INTEGER, FrameRate REAL,StartFrame REAL,EndFrame REAL,
 SmallestStartFrame REAL,BiggestEndFrame REAL,CurrentFrame REAL,GuidelineFrameRate INTEGER);
 CREATE TABLE Track(_PW_ID INTEGER PRIMARY KEY AUTOINCREMENT, MainId INTEGER, BankId INTEGER,ItemId INTEGER,TrackNextIndex INTEGER,
 TrackActionMixer BLOB,TrackActionMixerSize INTEGER,TrackActionMixer2 BLOB,TrackActionMixer2Size INTEGER,TrackValueMap BLOB,TrackUuid BLOB,
 LayerUuidWithTrack BLOB,TrackLayerObjectUuid BLOB,TrackKind INTEGER,TrackOpen INTEGER,TrackOptionFlag INTEGER,
 TrackContentOpen INTEGER,ActionMixerPlayType INTEGER,TrackLabelFirstIndex INTEGER,PoseCorrectionObject BLOB);
 UPDATE ElemScheme SET MaxIndex=1 WHERE TableName='TimeLine';
 UPDATE ElemScheme SET MaxIndex=2 WHERE TableName='Track';")?;
    // 눈금 간격 0은 파일 검사기를 통과해도 PAINT PRO 5.2.1에서 팔레트를 열 때 문제가 생긴다.
    db.execute(
        "INSERT INTO TimeLine VALUES(NULL,1,2,0,0,1,0,?1,?2,1,1,?3,0,?4,0,?4,0,?5)",
        params![
            new_uuid().as_slice(),
            &s.title,
            s.fps,
            s.frames,
            (s.fps / 2.).round().clamp(1., 6.) as i64
        ],
    )?;
    db.execute("UPDATE Layer SET LayerSelect=1 WHERE MainId=?1", [active])?;
    db.execute("UPDATE Canvas SET CanvasCurrentLayer=?1", [active])?;
    Ok(())
}

fn track(f: &mut ClipFile, s: &Scene, folder: i64, idx: i64, names: &[String]) -> Result<()> {
    let id0 = new_external_id();
    let id1 = new_external_id();
    // 두 형식의 믹서 모두 초당 60틱을 쓴다.
    let dur = s.frames as f64 * 60. / s.fps;
    let len = |f: &mut ClipFile, id: &str, v: &str| -> Result<i64> {
        let bytes = mixer(v, dur, &names[0])?;
        f.set_external(id, cmt::pack(&bytes)?);
        Ok(bytes.len() as i64)
    };
    let l0 = len(f, &id0, "0100")?;
    let l1 = len(f, &id1, "0110")?;
    let hex = f
        .layers
        .get(folder)
        .unwrap()
        .uuid
        .as_ref()
        .unwrap()
        .replace('-', "");
    let uuid: Vec<u8> = (0..16)
        .map(|i| u8::from_str_radix(&hex[2 * i..2 * i + 2], 16).unwrap())
        .collect();
    let db = f.database();
    db.execute(
        "UPDATE Layer SET AnimationFolder=1 WHERE MainId=?1",
        [folder],
    )?;
    db.execute("INSERT INTO Track (MainId,BankId,ItemId,TrackNextIndex,TrackActionMixer,TrackActionMixerSize,TrackActionMixer2,TrackActionMixer2Size,
 TrackUuid,LayerUuidWithTrack,TrackKind,TrackOpen,TrackOptionFlag,TrackContentOpen,ActionMixerPlayType,TrackLabelFirstIndex)
 VALUES(?1,2,1,?2,?3,?4,?5,?6,?7,?8,2000,0,768,0,NULL,NULL)",params![idx,if idx==1{2}else{0},id0.as_bytes(),l0,id1.as_bytes(),l1,new_uuid().as_slice(),uuid])?;

    Ok(())
}
fn run(src: &Path, out: &Path) -> Result<()> {
    let s: Scene = serde_json::from_slice(&fs::read(src)?)?;
    validate(&s)?;
    let dir = src.parent().unwrap();
    let mut f = ClipFile::create(&NewCanvas {
        width: s.width,
        height: s.height,
        paper: None,
        ..Default::default()
    })?;
    let root = f.canvas.root_folder;
    let default_id = f.layers.root.children[0].layer.main_id;
    let b = f.add_layer(root, NewLayer::Folder, "밑그림")?;
    f.remove_layer(default_id)?;
    let a = f.add_layer(root, NewLayer::Folder, "덧그리기")?;
    for cel in &s.cels {
        source_layer(&mut f, dir, b, cel)?;
    }
    for cel in &s.cels {
        let folder = f.add_layer(a, NewLayer::Folder, &cel.name)?;
        for name in PAINT_LAYERS {
            f.add_layer(folder, NewLayer::Raster, name)?;
        }
    }
    let first = &f.layers.root.find(a).unwrap().children[0];
    let first_folder = first.layer.main_id;
    let active = first.children.last().unwrap().layer.main_id;
    f.set_layer_opacity(b, s.guide_alpha.unwrap_or(0.55))?;
    f.set_layer_draft(b, true)?;
    timeline(&mut f, &s, active)?;
    let names: Vec<_> = s.cels.iter().map(|c| c.name.clone()).collect();
    track(&mut f, &s, b, 1, &names)?;
    track(&mut f, &s, a, 2, &names)?;
    f.reload()?;
    let keys: Vec<_> = s.keys.iter().map(|&(i, k)| (i, names[k].clone())).collect();
    for folder in [a, b] {
        f.set_cel_keys(1, folder, &keys)?;
    }
    use csp_format::animation::{MapEntry, MapValue, value_map_bytes};
    let values = value_map_bytes(&[
        MapEntry {
            name: "ImageCelMark".to_string(),
            tag: "".to_string(),
            value: MapValue::Int(0),
        },
        MapEntry {
            name: "ImageCelName".to_string(),
            tag: names[0].clone(),
            value: MapValue::Int(0),
        },
    ]);
    f.database()
        .execute("UPDATE Track SET TrackValueMap=?1", [values])?;
    f.database().execute(
        "UPDATE Layer SET LayerFolder=17 WHERE LayerFolder=1 AND MainId NOT IN (?1, ?2, ?3)",
        [root, a, first_folder],
    )?;
    f.reload()?;
    let state = f.animation()?.unwrap().frame_state(&f, 0, 0.)?;
    let (image, _) = render_frame(&f, &state, Default::default())?;
    f.set_preview(&image)?;
    let bytes = f.to_bytes()?;
    let read = ClipFile::from_bytes(bytes.clone())?;
    check_frames(&read, &s)?;
    let [guide, draw] = read.layers.root.children.as_slice() else {
        return Err("작화 폴더가 없습니다.".into());
    };
    if guide.children.len() != s.cels.len() || draw.children.len() != s.cels.len() {
        return Err("셀 수가 다릅니다.".into());
    }
    for (i, p) in s.cels.iter().enumerate() {
        check_source(&read, dir, &guide.children[i], p)?;
        let cel = &draw.children[i];
        if cel.layer.name != p.name
            || cel.layer.kind != LayerKind::Folder
            || cel.children.len() != PAINT_LAYERS.len()
        {
            return Err(format!("{} 작화 셀의 구성이 다릅니다.", p.name).into());
        }
        for (part, name) in cel.children.iter().zip(PAINT_LAYERS) {
            let layer = &part.layer;
            if layer.name != name
                || layer.kind != LayerKind::Raster
                || layer.locked
                || !layer.visible
                || read
                    .layer_pixels_in_box(layer, (0, 0, s.width.into(), s.height.into()))?
                    .pixels
                    .chunks_exact(4)
                    .any(|px| px[3] != 0)
            {
                return Err(format!("{}의 {name} 레이어를 확인하세요.", p.name).into());
            }
        }
    }
    publish(&bytes, out)?;
    Ok(())
}

// 원본을 다시 저장한 뒤에도 두 트랙이 같은 셀을 가리키는지 모든 노출을 검사한다.
fn check_frames(file: &ClipFile, s: &Scene) -> Result<()> {
    let anim = file.animation()?.ok_or("타임라인이 없습니다.")?;
    let tl = &anim.timelines[0];
    if tl.guideline <= 0
        || tl.frame_rate != s.fps
        || tl.end_frame != s.frames as f64
        || tl.tracks.len() != 2
    {
        return Err("타임라인의 프레임 수, 눈금 또는 속도가 다릅니다.".into());
    }
    let mut keys = s.keys.iter().peekable();
    let mut expected = 0;
    for frame in 0..s.frames {
        if let Some(&&(at, index)) = keys.peek()
            && frame == at
        {
            expected = index;
            keys.next();
        }
        let state = anim.frame_state(file, 0, frame as f64)?;
        let name = &s.cels[expected].name;
        if state.cels.len() != 2
            || !state.cels.values().all(|&opt| {
                opt.and_then(|id| file.layers.get(id))
                    .is_some_and(|c| c.name == *name)
            })
        {
            return Err(format!(
                "{}번째 프레임의 셀이 {}와 일치하지 않습니다.",
                frame + 1,
                name
            )
            .into());
        }
    }
    Ok(())
}

// PSD에서 잘라낸 레이어는 왼쪽 위 좌표부터 원본 픽셀을 대조한다.
fn check_source(
    file: &ClipFile,
    dir: &Path,
    n: &csp_format::model::LayerNode,
    p: &Part,
) -> Result<()> {
    if n.layer.name != p.name {
        return Err(format!("레이어 순서가 다릅니다. {}", p.name).into());
    }
    if let Some(parts) = &p.layers {
        if n.children.len() != parts.len() {
            return Err("레이어 수가 다릅니다.".into());
        }
        for (child, part) in n.children.iter().zip(parts) {
            check_source(file, dir, child, part)?;
        }
    } else {
        let src = RgbaImage::from_png(&fs::read(dir.join(p.file.as_ref().unwrap()))?)?;
        let x = p.x.unwrap_or(0);
        let y = p.y.unwrap_or(0);
        let got = file.layer_pixels_in_box(
            &n.layer,
            (x, y, x + i64::from(src.width), y + i64::from(src.height)),
        )?;
        if got
            .pixels
            .chunks_exact(4)
            .zip(src.pixels.chunks_exact(4))
            .any(|(a, b)| a != b && (a[3] != 0 || b[3] != 0))
        {
            return Err(format!("밑그림 픽셀이 원본과 다릅니다. {}", p.name).into());
        }
    }
    Ok(())
}

fn publish(bytes: &[u8], out: &Path) -> Result<()> {
    use std::io::Write;
    if out.extension().and_then(|s| s.to_str()) != Some("clip") {
        return Err("대상은 새 .clip 파일이어야 합니다.".into());
    }
    let mut stream = fs::File::create_new(out)?;
    stream.write_all(bytes)?;
    stream.sync_all()?;
    Ok(())
}

fn valid_fps(fps: f64) -> bool {
    fps.is_finite() && (1.0..=60.).contains(&fps)
}
fn validate(s: &Scene) -> Result<()> {
    use std::collections::HashSet;
    if s.guide_alpha.is_some_and(|v| !(0.0..=1.0).contains(&v)) {
        return Err("밑그림의 불투명도는 0부터 1 사이여야 합니다.".into());
    }
    let mut names = HashSet::new();
    let mut seen = HashSet::new();
    if !valid_fps(s.fps)
        || !(1..=24).contains(&s.frames)
        || s.width == 0
        || s.height == 0
        || s.width > 8192
        || s.height > 8192
        || s.title.trim().is_empty()
        || s.cels.len() > 24
        || s.cels.is_empty()
    {
        return Err(
            "PRO 작화 사본에는 제목, 1~24프레임, 1~60fps, 가로세로 각 1~8192px가 필요합니다."
                .into(),
        );
    }
    for c in &s.cels {
        if c.name.trim().is_empty() || c.name.len() > 240 || !names.insert(&c.name) {
            return Err("셀 이름은 짧고 서로 달라야 합니다.".into());
        }
    }
    let mut last = -1;
    for &(frame, index) in &s.keys {
        if frame <= last || frame >= s.frames || index >= s.cels.len() {
            return Err("키의 순서 또는 셀 인덱스를 확인하세요.".into());
        }
        seen.insert(index);
        last = frame;
    }
    if s.keys.first() != Some(&(0, 0)) || seen.len() != s.cels.len() {
        return Err("첫 키는 [0,0]이고 모든 셀을 한 번 이상 지정해야 합니다.".into());
    }
    Ok(())
}

// 기존 파일을 수정할 때는 셀과 용지로만 구성된 단일 타임라인만 다룬다.
fn retime(src: &Path, out: &Path, fps: f64) -> Result<()> {
    use csp_format::animation::TrackKind;
    if !valid_fps(fps) {
        return Err("1~60fps를 입력하세요.".into());
    }
    let mut f = ClipFile::open(src)?;
    let a = f.animation()?.ok_or("타임라인이 없습니다.")?;
    let [tl] = a.timelines.as_slice() else {
        return Err("단일 타임라인 파일만 지원합니다.".into());
    };
    if tl.guideline <= 0
        || tl.start_frame != 0.
        || tl.end_frame > 24.
        || tl.end_frame <= 0.
        || !tl.tracks.iter().any(|t| t.kind == TrackKind::Cels)
        || tl
            .tracks
            .iter()
            .any(|t| !matches!(t.kind, TrackKind::Cels | TrackKind::Paper))
    {
        return Err("이 파일은 클립 스튜디오에서 직접 프레임 레이트를 변경하세요.".into());
    }
    f.set_frame_rate(tl.main_id, fps)?;
    f.renew_file_id();
    let bytes = f.to_bytes()?;
    let other = ClipFile::from_bytes(bytes.clone())?;
    let b = other
        .animation()?
        .ok_or("변경 후 타임라인을 읽을 수 없습니다.")?;
    if b.timelines[0].frame_rate != fps {
        return Err("프레임 레이트가 다릅니다.".into());
    }
    for i in 0..tl.end_frame as i64 {
        if a.frame_state(&f, 0, i as f64)?.cels != b.frame_state(&other, 0, i as f64)?.cels {
            return Err("변경 후 셀 순서가 달라졌습니다.".into());
        }
    }
    publish(&bytes, out)
}

// 작화 트랙 안의 각 셀을 한 번만 합성한다. 원본 파일의 가시성은 바꾸지 않는다.
fn export_folders(src: &Path, track: i64, out: &Path) -> Result<()> {
    use std::io::Write;
    let f = ClipFile::open(src)?;
    let root = &f.layers.root;
    let group = root
        .children
        .iter()
        .find(|n| n.layer.main_id == track)
        .ok_or("최상위 작화 폴더를 지정하세요.")?;
    if !group.layer.visible {
        return Err("내보낼 작화 폴더의 눈을 켜 주세요.".into());
    }
    let mut state = FrameState::default();
    state.hidden.extend(
        root.children
            .iter()
            .map(|n| n.layer.main_id)
            .filter(|id| *id != track),
    );
    state
        .hidden
        .extend(group.children.iter().map(|n| n.layer.main_id));
    for cel in &group.children {
        let id = cel.layer.main_id;
        state.hidden.remove(&id);
        let (image, report) = render_frame(&f, &state, Default::default())?;
        state.hidden.insert(id);
        if !report.unknown_blend.is_empty() || !report.effects_skipped.is_empty() {
            return Err(format!(
                "{}에 지원하지 않는 합성 모드나 효과가 있습니다.",
                cel.layer.name
            )
            .into());
        }
        if image.pixels.chunks_exact(4).any(|p| p[3] != 0) {
            fs::File::create_new(out.join(format!("{id}.png")))?.write_all(&image.to_png()?)?;
        }
    }
    Ok(())
}

fn main() -> Result<()> {
    let args: Vec<_> = std::env::args_os().collect();
    match args.as_slice() {
        [_, cmd, src, id, out] if cmd == "--folders" => export_folders(
            Path::new(src),
            id.to_str().ok_or("트랙 ID")?.parse()?,
            Path::new(out),
        ),
        [_, src, out] => run(Path::new(src), Path::new(out)),
        [_, src, out, rate] => retime(
            Path::new(src),
            Path::new(out),
            rate.to_str().ok_or("fps")?.parse()?,
        ),
        _ => Err(
            "입력 JSON과 새 .clip 경로 또는 원본 .clip과 새 .clip 경로, fps를 지정하세요.".into(),
        ),
    }
}
