"""Build a local day/night model review page after tools/unity.ps1."""
import csv
import json
from pathlib import Path

folder = Path(__file__).resolve().parents[1] / "Checks"
with (folder / "landmarks.csv").open(encoding="utf-8-sig") as f:
    inventory = {row["id"]: row for row in csv.DictReader(f)}
groups = {
    "上海与迪拜": "Shanghai-top Shanghai JinMao Burj",
    "欧洲、西亚与非洲": "Colosseum ElJem BlueMosque Khazneh Stonehenge Djenne Axum",
    "东亚、南亚与东南亚": "AngkorWat Borobudur Himeji Dayan Shwedagon Boudha",
    "美洲与大洋洲": "Tikal TikalII MachuPicchu Teotihuacan Tongariki Exhibition Beehive"
}
items = []
for region, keys in groups.items():
    for key in keys.split():
        entry = inventory[key.split("-")[0]].copy()
        for light in ("day", "night"):
            if not (folder / f"{key}-{light}.png").exists():
                raise FileNotFoundError(f"Missing {key}-{light}.png. Run tools/unity.ps1 first.")
        if key == "Shanghai-top":
            entry["name"] += " · 塔冠"
        items.append(dict(entry, region=region, key=key))
template = """<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>ReCity · 世界地标巡览</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#11181e;color:#f2f5f6;font:15px system-ui,"Microsoft Yahei",sans-serif}
header,footer,nav,.toolbar{display:flex;align-items:center;gap:14px}header,footer{padding:17px 3%;justify-content:space-between}
header{border-bottom:1px solid #304048}header b{font-size:20px;letter-spacing:.03em}header b span{color:#96dec6}
main{display:grid;grid-template-columns:224px minmax(0,1fr);gap:24px;margin:20px 3%}
aside{overflow:auto;max-height:calc(100vh - 145px);scrollbar-color:#47616a transparent}
article{min-width:0}h1{font-size:clamp(18px,2vw,30px);margin:0}h2{font-size:13px;color:#90b0b8;margin:20px 10px 8px}
h2:first-child{margin-top:4px}button{background:#25353e;border:1px solid #445660;cursor:pointer;color:inherit;padding:9px 13px;font:inherit;border-radius:7px}
button:hover{background:#364c54}button[aria-pressed=true]{background:#a2e2c8;color:#132621;border-color:#a2e2c8}
aside button{width:96%;text-align:left;background:none;border-color:transparent;margin:2px 0}
img{display:block;width:100%;max-height:69vh;object-fit:contain;background:#0b1115;border-radius:9px}
nav{margin:0 0 14px;justify-content:space-between;flex-wrap:wrap}.toolbar{gap:6px}
footer,small{color:#adc0c8;font-size:13px;flex-wrap:wrap}footer{border-top:1px solid #304048}p{line-height:1.85;color:#c6d4d7;margin:10px 0}
@media(max-width:770px){main{grid-template-columns:1fr}aside{white-space:nowrap;overflow:auto}aside h2{display:none}aside button{width:auto}header{flex-wrap:wrap}}
</style>
<header><b>ReCity <span>1.1.0</span>　世界地标巡览</b><div class="toolbar"><button id="day">日景</button><button id="night">夜景</button></div></header>
<main><aside></aside><article>
<nav><h1></h1><div class="toolbar"><button id="prev" aria-label="上一处">←</button><small id="count"></small><button id="next" aria-label="下一处">→</button></div></nav>
<a id="zoom" target="_blank" rel="noopener"><img alt=""></a><p id="metrics"></p>
<small>点击图片查看原图。用 ← → 切换机位，按 N 切换日夜。</small>
</article></main>
<footer><span>Unity 2019.4 编辑器预览 · 简化地形与光照。KSP 实机效果会有差异。</span><span>OpenFreeMap · © OpenMapTiles · © OpenStreetMap contributors</span></footer>
<script>
const entries=ENTRIES, $=s=>document.querySelector(s), buttons=[]
let index=0, night=false, group=''
entries.forEach((e,i)=>{
  if(e.region!==group){
    const title=document.createElement('h2')
    title.textContent=group=e.region
    $('aside').append(title)
  }
  const button=document.createElement('button')
  button.textContent=e.name
  button.onclick=()=>show(i)
  $('aside').append(button)
  buttons.push(button)
})
function show(i){
  index=(i+entries.length)%entries.length
  const e=entries[index], src=e.key+(night?'-night':'-day')+'.png'
  $('h1').textContent=e.name
  $('img').alt=e.name
  $('img').src=$('#zoom').href=src
  $('#count').textContent=(index+1)+' / '+entries.length
  $('#metrics').textContent='纬度 '+e.latitude+'　经度 '+e.longitude+'　高度 '+e.height+' m　近景 '+Number(e.near).toLocaleString()+' 面　远景 '+Number(e.far).toLocaleString()+' 面'
  $('#day').setAttribute('aria-pressed',!night)
  $('#night').setAttribute('aria-pressed',night)
  buttons.forEach((b,j)=>b.setAttribute('aria-pressed',index===j))
  buttons[index].scrollIntoView({block:'nearest',inline:'nearest'})
}
$('#prev').onclick=()=>show(index-1)
$('#next').onclick=()=>show(index+1)
$('#day').onclick=()=>{night=false;show(index)}
$('#night').onclick=()=>{night=true;show(index)}
document.addEventListener('keydown',e=>{
  if(e.key==='ArrowLeft')show(index-1)
  if(e.key==='ArrowRight')show(index+1)
  if(e.key.toLowerCase()==='n'){night=!night;show(index)}
})
show(0)
</script></html>"""
target = folder / "Tour.html"
target.write_text(template.replace("ENTRIES", json.dumps(items, ensure_ascii=False)), encoding="utf-8")
print("Verified", 2 * len(items), "images for", target)
