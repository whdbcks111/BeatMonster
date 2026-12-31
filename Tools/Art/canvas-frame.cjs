"use strict";
// 시트에서 잘라 낸 그림에 게임과 같은 여백을 더한다. 색과 선은 바꾸지 않는다.
const {PNG} = require("pngjs");
const {frames} = require("../../Assets/Resources/BeatArt/CanvasFrames.json");
const canvases = new Map(frames.map(f => [f.name, f]));

function encodeFrame(name, source) {
    const frame = canvases.get(name);
    if (!frame) return PNG.sync.write(source);
    const {canvasWidth:width, canvasHeight:height} = frame;
    if (source.width > width || source.height > height)
        throw new Error(name + " 그림이 " + width + " × " + height + " 캔버스를 넘습니다.");
    const image = new PNG({width, height, fill:true});
    if (source.gamma) image.gamma = source.gamma;
    const same = source.width === (frame.placedWidth || frame.width) &&
        source.height === (frame.placedHeight || frame.height);
    const left = same ? frame.left : Math.floor((width-source.width)/2);
    const boss = width === 768 && height === 640;
    const bottom = same ? frame.bottom : boss ? 0 : Math.floor((height-source.height)/2);
    PNG.bitblt(source, image, 0, 0, source.width, source.height, left, height-bottom-source.height);
    return PNG.sync.write(image,{colorType:6,deflateLevel:7,filterType:4});
}

module.exports = {encodeFrame};
