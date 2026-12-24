# 腋下與肩膀的權重：從皮膚抄來的權重一塊一塊不連續，抬手時衣服會對折。這裡先把側腰的手臂權重拿掉，再沿著布面抹勻。
import bpy, numpy as np
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def islands(n, e):
    p = np.arange(n)
    while True:      # 標籤傳播：每一輪取鄰居最小的編號，再跳到自己的根
        q = p.copy(); np.minimum.at(q, e[:, 0], p[e[:, 1]]); np.minimum.at(q, e[:, 1], p[e[:, 0]]); q = q[q]
        if (q == p).all(): return p
        p = q
def relax(o, rig, reach=.045, smooth=True):
    me = o.data; n = len(me.vertices); names = [g.name for g in o.vertex_groups]; B = rig.data.bones
    if 'upperarm_l' not in names or n < 200: return
    W = np.zeros((n, len(names)), 'f'); co = np.empty(n * 3, 'f'); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); e = np.empty(len(me.edges) * 2, 'i'); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    W /= np.maximum(W.sum(1, keepdims=True), 1e-6); old = W.copy(); lab = islands(n, e); cnt = np.bincount(lab, minlength=n)[lab]; big = cnt > max(60, n * .012); el = np.linalg.norm(co[e[:, 0]] - co[e[:, 1]], axis=1)
    sp = [names.index(k) for k in ('spine_02', 'spine_03')]; rigid = W[:, [i for i, k in enumerate(names) if k in ('weapon', 'head')]].sum(1) > .5; mask = np.zeros(n, 'f'); side = np.zeros(n, 'f')
    for s in 'lr':
        a = np.array(B['upperarm_' + s].head_local); b = np.array(B['lowerarm_' + s].head_local); d = b - a; L = np.linalg.norm(d); d /= L; t = (co - a) @ d; near = co - a - np.outer(np.clip(t, 0, L), d); far = np.linalg.norm(near, axis=1); g = 1 if a[0] > 0 else -1
        arm = [names.index(k + s) for k in ('upperarm_', 'lowerarm_') if k + s in names]; low = ss(.085, .125, far) * ss(a[2] - .03, a[2] - .10, co[:, 2]) * (co[:, 0] * g < abs(a[0]) + .10); cut = W[:, arm] * low[:, None]; k = ss(-.10, .10, co[:, 2] - np.array(B['spine_03'].head_local)[2])
        W[:, arm] -= cut; W[:, sp[1]] += cut.sum(1) * k; W[:, sp[0]] += cut.sum(1) * (1 - k); mask = np.maximum(mask, ss(.27, .16, np.linalg.norm(co - a, axis=1)) * ss(.115, .06, t)); side = np.maximum(side, ss(.07, .10, far) * ss(a[2] + .02, a[2] - .05, co[:, 2]) * ss(a[2] - .36, a[2] - .27, co[:, 2]) * ss(.085, .125, co[:, 0] * g) * ss(abs(a[0]) + .05, abs(a[0]) + .01, co[:, 0] * g) * ss(.17, .13, np.abs(co[:, 1] - a[1]))); mask = np.maximum(mask, ss(.10, .05, np.linalg.norm(co - b, axis=1)) * .6)
    mask = mask * big * ~rigid; near_e = (mask[e[:, 0]] > 0) & (mask[e[:, 1]] > 0); step = float(np.median(el[near_e])) if near_e.any() else .02; it = int(np.clip((reach / step) ** 2 * 2, 2, 160)); deg = np.zeros(n, 'f'); np.add.at(deg, e.ravel(), 1); deg = np.maximum(deg, 1)[:, None]; act = np.where((old.sum(0) > 0))[0]; X = W[:, act]
    for _ in range(it):
        q = np.zeros_like(X); np.add.at(q, e[:, 0], X[e[:, 1]]); np.add.at(q, e[:, 1], X[e[:, 0]]); X = X + mask[:, None] * .5 * (q / deg - X)
    W[:, act] = X; ch = np.where((mask > 0) | (np.abs(W - old).max(1) > 1e-4))[0]; top = np.argsort(-W[ch], axis=1)[:, :4]
    for r, i in enumerate(ch):
        i = int(i); w = W[i, top[r]]; w = w / w.sum()
        for g in list(me.vertices[i].groups): o.vertex_groups[g.group].remove([i])
        for k, x in zip(top[r], w):
            if x > .004: o.vertex_groups[int(k)].add([i], float(x), 'REPLACE')
    if me.shape_keys or not smooth: print('ARMFIX', o.name, n, 'weights', len(ch)); return
    side = side * big * ~rigid; Y = co.copy()
    ek = {}
    for p_ in me.polygons:
        for k_ in p_.edge_keys: ek[k_] = ek.get(k_, 0) + 1
    rim = np.zeros(n, bool)      # 布邊不能動，否則會裂開
    for (i_, j_), c in ek.items():
        if c == 1: rim[i_] = rim[j_] = True
    m_ = (side * ~rim * .5)[:, None]
    for _ in range(int(np.clip((.014 / step) ** 2 * 2, 1, 10))):
        q = np.zeros_like(Y); np.add.at(q, e[:, 0], Y[e[:, 1]]); np.add.at(q, e[:, 1], Y[e[:, 0]]); Y += m_ * (q / deg - Y)
    me.vertices.foreach_set('co', Y.ravel()); me.update()
    print('ARMFIX', o.name, n, 'changed', len(ch), 'iter', it, 'step', round(step, 4))