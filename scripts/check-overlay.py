"""在已启动的游戏中检查浮窗，不进入征程、不发放物品。"""
import sys
import time
import uuid
from pathlib import Path


def request(folder, *args):
    base = folder / uuid.uuid4().hex
    tmp, req, reply = (base.with_suffix(ext) for ext in (".tmp", ".req", ".reply"))
    try:
        session = (folder / "session").read_text().strip()
        tmp.write_text("\n".join((session, *args)), encoding="utf-8")
        tmp.rename(req)
        deadline = time.monotonic() + 7
        while time.monotonic() < deadline:
            if reply.exists():
                ok, _, result = reply.read_text(encoding="utf-8-sig").partition("\n")
                if ok != "OK":
                    raise RuntimeError(result)
                return result
            time.sleep(.1)
        raise TimeoutError("游戏未回执")
    finally:
        for file in (tmp, req, reply):
            file.unlink(missing_ok=True)


if __name__ == "__main__":
    folder = Path(sys.argv[1]) / "BepInEx" / "TrainerLink"
    print(request(folder, "overlay"))
    deadline = time.monotonic() + 8
    while True:
        state = request(folder, "status")
        if "panel rendered" in state:
            print(state)
            break
        if time.monotonic() >= deadline:
            raise RuntimeError(state)
    # 主菜单不加载物品库；进入征程后可另测目录。
    if "--items" in sys.argv[2:]:
        rows = request(folder, "list").splitlines()
        assert rows and all("\t" in row for row in rows), "未获取到有效物品列表"
        print(f"游戏返回了 {len(rows)} 条物品记录")
