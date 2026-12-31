//! 작업실에서 저장된 작화본을 읽는다. 표준 출력으로 바뀐 셀만 보낸다.
use csp_format::{
    ClipFile, Layer, LayerKind, animation::FrameState, model::LayerNode, render::render_frame,
};
use serde::Deserialize;
use std::{
    collections::{BTreeMap, HashSet},
    hash::{DefaultHasher, Hash, Hasher},
    io::{self, Write},
};
type Result<T> = std::result::Result<T, Box<dyn std::error::Error>>;

#[derive(Deserialize)]
struct Request {
    size: (u32, u32),
    known: BTreeMap<String, String>,
    guides: bool,
}

// 팔레트의 접힘, 선택, 현재 프레임과 밑그림은 작화 픽셀에 영향을 주지 않는다.
// 전체 캔버스를 풀기 전에 원래 배율의 압축 블록과 합성 속성을 대조한다.
fn fingerprint(f: &ClipFile, layer: &Layer, hash: &mut DefaultHasher) -> Result<bool> {
    if !matches!(layer.kind, LayerKind::Raster | LayerKind::Folder) {
        return Err(format!("{} 레이어를 래스터로 바꿔 주세요.", layer.name).into());
    }
    (
        layer.layer_type,
        layer.visible,
        layer.opacity,
        layer.blend,
        layer.clipping,
        layer.pixel_origin(),
        layer.mask_enabled,
        layer.mask_offset,
        layer.mask_render_offset,
    )
        .hash(hash);
    for (key, value) in layer.row.iter() {
        if key.starts_with("DrawColor") || key.starts_with("LayerEffect") {
            format!("{key}{value:?}").hash(hash);
        }
    }
    let mut painted = false;
    for (id, mask) in [(layer.render_mipmap, false), (layer.mask_mipmap, true)] {
        if id == 0 || (!mask && layer.kind == LayerKind::Folder) {
            continue;
        }
        let base = f.mipmap_base(id)?.ok_or("작화 픽셀을 읽을 수 없습니다.")?;
        (mask, base.parameter.width, base.parameter.height).hash(hash);
        if let Some(data) = base.data {
            for block in data.blocks {
                block.zlib.hash(hash);
                painted |= !mask && block.zlib.is_some();
            }
        }
    }
    Ok(painted)
}

fn subtree(f: &ClipFile, node: &LayerNode, hash: &mut DefaultHasher) -> Result<bool> {
    let mut painted = fingerprint(f, &node.layer, hash)?;
    node.children.len().hash(hash);
    for child in &node.children {
        painted |= subtree(f, child, hash)?;
    }
    Ok(painted)
}

fn main() -> Result<()> {
    let path = std::env::args_os()
        .nth(1)
        .ok_or("작화 파일을 지정하세요.")?;
    let req: Request = serde_json::from_reader(io::stdin().lock())?;
    let f = ClipFile::open(path)?;
    let (w, h) = req.size;
    if (f.canvas.width_px, f.canvas.height_px) != req.size
        || !(1..=4096).contains(&w)
        || !(1..=4096).contains(&h)
    {
        return Err("셀 목록과 캔버스 크기가 다릅니다.".into());
    }
    let root = &f.layers.root;
    let name = if req.guides {
        "밑그림"
    } else {
        "덧그리기"
    };
    let mut groups = root.children.iter().filter(|n| n.layer.name == name);
    let group = groups.next().ok_or("작화 트랙을 찾지 못했습니다.")?;
    let names: HashSet<_> = group.children.iter().map(|n| &n.layer.name).collect();
    if groups.next().is_some()
        || names.len() != group.children.len()
        || names.len() != req.known.len()
        || req.known.keys().any(|key| !names.contains(key))
    {
        return Err("셀 목록에 있는 이름과 작화 폴더를 확인하세요.".into());
    }
    let mut state = FrameState::default();
    for node in &root.children {
        if node.layer.main_id != group.layer.main_id {
            state.hidden.insert(node.layer.main_id);
        }
    }
    state
        .hidden
        .extend(group.children.iter().map(|n| n.layer.main_id));
    let mut parent = DefaultHasher::new();
    fingerprint(&f, &group.layer, &mut parent)?;
    let mut sizes = Vec::new();
    let mut payload = Vec::new();
    for cel in &group.children {
        let layer = &cel.layer;
        let mut hash = parent.clone();
        let painted = subtree(&f, cel, &mut hash)?;
        let key = format!("{:016x}", hash.finish());
        if key == req.known[&layer.name] {
            continue;
        }
        let start = payload.len();
        if req.guides {
            // 예제 맵은 작업실에 별도 PNG가 없어서 원화의 투명 여백까지 읽는다.
            if layer.kind != LayerKind::Raster {
                return Err("예제 그림의 원본 레이어를 확인하세요.".into());
            }
            let image = f.layer_pixels_in_box(layer, (0, 0, w.into(), h.into()))?;
            payload.extend(image.to_png()?);
        } else if painted && group.layer.visible && layer.visible {
            state.hidden.remove(&layer.main_id);
            let (image, report) = render_frame(&f, &state, Default::default())?;
            state.hidden.insert(layer.main_id);
            if !report.unknown_blend.is_empty() || !report.effects_skipped.is_empty() {
                return Err(
                    format!("{} 셀에 지원하지 않는 합성 효과가 있습니다.", layer.name).into(),
                );
            }
            if image.pixels.chunks_exact(4).any(|p| p[3] != 0) {
                payload.extend(image.to_png()?);
            }
        }
        sizes.push((&layer.name, key, payload.len() - start));
    }
    // 길이가 0이면 이전 그림을 지운 셀이다. 목록에서 빠진 셀은 그대로 둔다.
    let mut out = io::stdout().lock();
    writeln!(out, "{}", serde_json::to_string(&sizes)?)?;
    out.write_all(&payload)?;
    Ok(())
}
