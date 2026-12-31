"""비트몬스터의 원화를 클립 스튜디오 PRO용 덧그리기 파일로 만든다."""
import argparse
import csv
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import zipfile

sys.dont_write_bytecode = True
from clip import CACHE, compiler, inspect_clip, need

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def extract_example(root,work):
    with zipfile.ZipFile(root/"Assets/StreamingAssets/StageExamples/Hare.bmstage") as package:
        level=json.loads(package.read("level.json").decode("utf-8-sig"))
        layers=[item for item in level["layers"] if item["slot"]=="BossAnimation"]
        by_id={a["id"]:a for a in layers}
        ordered=[by_id[level["customBoss"][name]] for name in ("idle","ready","strike","defeat")]
        ordered.extend(item for item in layers if item["frames"]>1)
        if len(ordered)!=5:
            raise ValueError("토끼 원화와 애니메이션 목록을 확인하세요.")
        for idx,item in enumerate(ordered):
            item["png"]=f"hare{idx}.png"
            info=package.getinfo(item["fileName"])
            if info.file_size>16*1024*1024:
                raise ValueError("예제 이미지의 크기를 확인하세요.")
            (work/item["png"]).write_bytes(package.read(info))
        (work/"hare.json").write_text(json.dumps(ordered),encoding="utf-8")


def describe(folder, jobs):
    shutil.copyfile(HERE.parent/"references/drawing.txt",folder/"시작하기.txt")
    if (folder/"예제 맵").is_dir():
        shutil.copyfile(ROOT/"Assets/StreamingAssets/StageExamples/Hare-LICENSE.txt",
                        folder/"예제 맵/Hare-LICENSE.txt")
    with (folder/"셀 목록.csv").open("x",encoding="utf-8-sig",newline="") as stream:
        writer=csv.writer(stream)
        writer.writerow(["작화 파일","동작","초당 프레임","너비","높이","셀","시작 칸","끝 칸","원본 파일"])
        for job in jobs:
            for i,(start,idx) in enumerate(job["keys"]):
                end=job["keys"][i+1][0] if i+1<len(job["keys"]) else job["frames"]
                label,path=job["cels"][idx]
                writer.writerow([job["file"]+".clip",job["title"],job["fps"],*job["size"],label,start+1,end,path])


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out",type=Path,required=True,help="작업할 새 폴더")
    parser.add_argument("--only",help="분류 또는 파일을 경로로 지정합니다. 예) 플레이어/Hold")
    parser.add_argument("--check",action="store_true",help="처음 만든 파일의 셀과 타임라인을 읽기만 합니다.")
    args=parser.parse_args()
    target=args.out.resolve()
    need(not target.is_relative_to((ROOT/"Assets").resolve()),"Assets 바깥의 폴더를 지정하세요.")
    if not args.check:
        need(not target.exists(),"다른 이름의 새 폴더를 지정하세요. 작업한 파일을 덮어쓰지 않습니다.")
    with tempfile.TemporaryDirectory(prefix="bm-clip-") as tmp:
        work=Path(tmp)
        extract_example(ROOT,work)
        env=os.environ.copy()
        env["NODE_PATH"]=os.pathsep.join(filter(None,[str(CACHE/"node/node_modules"),env.get("NODE_PATH")]))
        subprocess.run(["node",HERE/"sources.cjs",work],cwd=ROOT,env=env,check=True)
        jobs=json.loads((work/"jobs.json").read_text(encoding="utf-8"))
        if args.only:
            prefix=args.only.replace("\\","/").removesuffix(".clip").rstrip("/")
            jobs=[j for j in jobs if j["file"]==prefix or j["file"].startswith(prefix+"/")]
        need(jobs,"폴더 이름이나 파일 이름을 확인하세요.")
        if not args.check:
            binary=compiler()
            target.mkdir(parents=True,exist_ok=False)
        layers=0
        for i,job in enumerate(jobs,1):
            dst=(target/(job["file"]+".clip")).resolve()
            need(dst.is_relative_to(target),"작화 폴더 바깥의 경로입니다.")
            if not args.check:
                dst.parent.mkdir(exist_ok=True,parents=True)
                subprocess.run([binary,work/job["source"],dst],check=True)
            result=inspect_clip(dst,verify=True,expected=job)
            layers+=result["layer_count"]
            print(f'{i:2}  {job["file"]}  {len(job["cels"])}셀  {job["frames"]}프레임',flush=True)
        if not args.check:
            describe(target,jobs)
        print(f'{len(jobs)}개 확인, {sum(len(j["cels"]) for j in jobs)}셀, '
              f'{sum(j["frames"] for j in jobs)}프레임, 레이어 {layers}개')


if __name__=="__main__":
    try:
        main()
    except (ValueError,OSError,subprocess.CalledProcessError,ImportError) as exc:
        sys.exit(str(exc))
