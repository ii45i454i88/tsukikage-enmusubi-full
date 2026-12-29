# -*- coding: utf-8 -*-
"""分析重绘立绘的白色背景连通区域（用于把白底转成透明底）"""
from PIL import Image
import numpy as np
from collections import deque
import sys

def load_resized(path, W=1500, H=2250):
    im = Image.open(path).convert("RGB")
    if im.size != (W, H):
        im = im.resize((W, H), Image.LANCZOS)
    return im

def near_white_mask(arr, thr=242):
    mn = arr.min(axis=2)
    return mn >= thr

def bfs(mask, W, H, seeds, mark):
    """在 mask(bytearray) 上做 BFS：访问过的像素写入 mark 并清零 mask 对应位。返回像素数、包围盒。"""
    q = deque()
    for s in seeds:
        if mask[s] and mark[s] == 0:
            mask[s] = 0
            mark[s] = 1
            q.append(s)
    cnt = 0
    minx = miny = 10**9
    maxx = maxy = -1
    while q:
        i = q.popleft()
        cnt += 1
        y, x = divmod(i, W)
        if x < minx: minx = x
        if x > maxx: maxx = x
        if y < miny: miny = y
        if y > maxy: maxy = y
        if x > 0 and mask[i - 1]:
            mask[i - 1] = 0; mark[i - 1] = 1; q.append(i - 1)
        if x < W - 1 and mask[i + 1]:
            mask[i + 1] = 0; mark[i + 1] = 1; q.append(i + 1)
        if y > 0 and mask[i - W]:
            mask[i - W] = 0; mark[i - W] = 1; q.append(i - W)
        if y < H - 1 and mask[i + W]:
            mask[i + W] = 0; mark[i + W] = 1; q.append(i + W)
    return cnt, (minx, miny, maxx + 1, maxy + 1)

def analyze(path):
    W, H = 1500, 2250
    im = load_resized(path)
    arr = np.asarray(im).astype(np.int16)
    mn = arr.min(axis=2)
    mask = bytearray((mn >= 242).astype(np.uint8).ravel().tobytes())
    mark = bytearray(W * H)
    seeds = []
    for x in range(W):
        seeds.append(x); seeds.append((H - 1) * W + x)
    for y in range(H):
        seeds.append(y * W); seeds.append(y * W + W - 1)
    cnt, bb = bfs(mask, W, H, seeds, mark)
    print(path.split("\\")[-1], "border background px:", cnt, "bbox:", bb)
    # 剩余未访问的近白区域（被人物包围的白色）
    rest = [i for i in range(W * H) if mask[i]]
    print("  enclosed near-white px:", len(rest))
    comps = []
    for i in rest:
        if mask[i]:
            c, b = bfs(mask, W, H, [i], mark)
            comps.append((c, b))
    comps.sort(reverse=True)
    vals = mn.reshape(-1)
    for c, b in comps[:12]:
        # 平均白度
        ys = slice(b[1], b[3]); xs = slice(b[0], b[2])
        sub = mn[ys, xs]
        print("   enclosed comp area=%d bbox=%s" % (c, b))

if __name__ == "__main__":
    for p in sys.argv[1:]:
        analyze(p)