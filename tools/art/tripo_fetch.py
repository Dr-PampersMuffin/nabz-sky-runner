"""Re-download the outputs of Tripo tasks that already finished (costs no credits).
Usage: python3 tools/art/tripo_fetch.py <asset_id> <task_id> [<asset_id> <task_id> ...]"""
import os, sys, requests
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tripo import call, folder

a = sys.argv[1:]
for asset, task in zip(a[::2], a[1::2]):
    d = call("GET", f"/task/{task}")
    out = d.get("output", {})
    url = out.get("pbr_model") or out.get("model")
    if d.get("status") != "success" or not url:
        print(asset, "not available:", d.get("status")); continue
    p = os.path.join(folder(asset), "model_pbr.glb")
    with requests.get(url, timeout=600, stream=True) as r:
        r.raise_for_status()
        with open(p, "wb") as f:
            for ch in r.iter_content(1 << 20): f.write(ch)
    if out.get("rendered_image"):
        open(os.path.join(folder(asset), "preview.webp"), "wb").write(requests.get(out["rendered_image"], timeout=120).content)
    print(asset, "ok", os.path.getsize(p), "bytes")
