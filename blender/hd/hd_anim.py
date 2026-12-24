# 第三步：把 Quaternius 動作（CC0）轉到新骨架，並加上持步槍姿勢；輸出 FBX。blender -b -P hd_anim.py -- 工作資料夾 輸出資料夾
import bpy, math, sys, glob, os
from mathutils import Vector, Matrix, Quaternion
W, OUT = sys.argv[-2:]; os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=W + r'\soldier_baked.blend'); S = bpy.context.scene; S.render.fps = 30
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); TB = rig.data.bones
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import hd_armfix
for o_ in [o for o in bpy.data.objects if o.type == 'MESH']: hd_armfix.relax(o_, rig)
order = []
def walk(b): order.append(b.name); [walk(c) for c in b.children]
[walk(b) for b in TB if not b.parent]
RP = {n: TB[n].head_local.copy() for n in order}; RR = {n: TB[n].matrix_local.to_quaternion() for n in order}; PAR = {n: TB[n].parent.name if TB[n].parent else None for n in order}
NEXT = dict(pelvis='spine_01', spine_01='spine_02', spine_02='spine_03', spine_03='neck_01', neck_01='head')
for s in 'lr':
    NEXT.update({f'clavicle_{s}': f'upperarm_{s}', f'upperarm_{s}': f'lowerarm_{s}', f'lowerarm_{s}': f'hand_{s}', f'hand_{s}': f'middle_01_{s}', f'thigh_{s}': f'calf_{s}', f'calf_{s}': f'foot_{s}', f'foot_{s}': f'ball_{s}'})
    for k in ('index', 'middle', 'ring', 'pinky', 'thumb'): NEXT[f'{k}_01_{s}'] = f'{k}_02_{s}'; NEXT[f'{k}_02_{s}'] = f'{k}_03_{s}'
SRCN = {'head': 'Head', 'Root': 'root'}; SRC = {}
for u in ('ual1', 'ual2'):
    f = glob.glob(r'C:\ting\game\_tools\downloads\%s\x\**\*Standard.glb' % u, recursive=True)[0]; old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f)
    nw = [o for o in bpy.data.objects if o not in old]; SRC[u] = next(o for o in nw if o.type == 'ARMATURE')
    for o in nw:
        if o.type != 'ARMATURE': bpy.data.objects.remove(o)
def rest(src):
    M = src.matrix_world; hp = {b.name: M @ b.head_local for b in src.data.bones}; rr = {b.name: (M @ b.matrix_local).to_quaternion() for b in src.data.bones}; return hp, rr
ALIGN = {}
for u, s in SRC.items():
    hp, rr = rest(s); al = {}
    for n in order:
        sn = SRCN.get(n, n)
        if sn not in hp: continue
        if n in NEXT and SRCN.get(NEXT[n], NEXT[n]) in hp:
            a = RP[NEXT[n]] - RP[n]; b = hp[SRCN.get(NEXT[n], NEXT[n])] - hp[sn]; q = a.rotation_difference(b)
            if n.startswith('hand'):   # 手掌連同掌面方向一起對齊
                t = n[-1]; f1 = lambda P, d: ((P[f'pinky_01_{t}'] - P[f'index_01_{t}']) - d * (P[f'pinky_01_{t}'] - P[f'index_01_{t}']).dot(d)).normalized()
                bd = b.normalized(); x = q @ f1(RP, a.normalized()); y = f1(hp, bd); q = Quaternion(bd, math.atan2(x.cross(y).dot(bd), x.dot(y))) @ q
            if n.startswith(('pelvis', 'spine', 'foot')): q = Quaternion()
            al[n] = q
        else: al[n] = al.get(PAR[n], Quaternion()) if not n.startswith(('head', 'ball')) else Quaternion()
    ALIGN[u] = (al, hp, rr)
def setact(s, a):
    s.animation_data_create(); s.animation_data.action = a
    if hasattr(s.animation_data, 'action_slot') and a.slots: s.animation_data.action_slot = a.slots[0]
def sample(u, name, t):
    """來源動作在第 t 秒的姿勢 → 每塊骨頭的世界旋轉差 D 與骨盆位置"""
    s = SRC[u]; a = next(x for x in bpy.data.actions if x.name.split('.')[0] == name and x.get('u', u) == u); 
    if s.animation_data is None or s.animation_data.action != a: setact(s, a)
    f0, f1 = a.frame_range; f = f0 + t * S.render.fps; f = min(f, f1); S.frame_set(int(f), subframe=f % 1); dg = bpy.context.evaluated_depsgraph_get(); e = s.evaluated_get(dg); M = e.matrix_world; al, hp, rr = ALIGN[u]; D = {}
    for n in order:
        sn = SRCN.get(n, n)
        if sn in rr: D[n] = (M @ e.pose.bones[sn].matrix).to_quaternion() @ rr[sn].inverted() @ al[n]
        else: D[n] = D[PAR[n]] if PAR[n] else Quaternion()
    k = RP['pelvis'].z / hp['pelvis'].z; pv = (M @ e.pose.bones['pelvis'].matrix).translation - hp['pelvis']; return D, RP['pelvis'] + pv * k
def dur(u, name): a = next(x for x in bpy.data.actions if x.name.split('.')[0] == name); return (a.frame_range[1] - a.frame_range[0]) / S.render.fps
def fk(D, pv):
    P = {}
    for n in order: P[n] = pv.copy() if n == 'pelvis' else RP[n].copy() if not PAR[n] else P[PAR[n]] + D[PAR[n]] @ (RP[n] - RP[PAR[n]])
    return P
SUB = {}
def sub(n):
    if n not in SUB: SUB[n] = [x for x in order if x == n or (PAR[x] and x in below(n))]
    return SUB[n]
def below(n):
    r = set()
    for x in order:
        p = PAR[x]
        while p:
            if p == n: r.add(x); break
            p = PAR[p]
    return r
def turn(D, n, q):
    for x in sub(n): D[x] = q @ D[x]
def shrug(D, pv, s, target):
    """手抬高或往前伸時，鎖骨跟著抬起、往前帶；肩膀才不會只靠上臂硬折"""
    P = fk(D, pv); v = (target - P[f'upperarm_{s}']).normalized(); g = 1 if s == 'l' else -1; up = max(0, min(1, (v.z + .75) / 1.1)); fw = max(0, min(1, -v.y)); c = f'clavicle_{s}'
    turn(D, c, Quaternion((0, 0, 1), math.radians(-8 * fw * g)) @ Quaternion((0, 1, 0), math.radians(-13 * up * g)))
def ik(D, pv, s, target, pole):
    P = fk(D, pv); a, b, c = f'upperarm_{s}', f'lowerarm_{s}', f'hand_{s}'; L1 = (RP[b] - RP[a]).length; L2 = (RP[c] - RP[b]).length; v = target - P[a]; d = min(v.length, (L1 + L2) * .985); MISSD[s] = max(MISSD.get(s, 0), v.length - d); v.normalize()
    ca = (L1 * L1 + d * d - L2 * L2) / (2 * L1 * d); h = L1 * math.sqrt(max(0, 1 - ca * ca)); pl = pole - v * pole.dot(v); pl.normalize(); el = P[a] + v * L1 * ca + pl * h; tg = P[a] + v * d
    D[a] = (D[a] @ (RP[b] - RP[a])).rotation_difference(el - P[a]) @ D[a]; D[b] = (D[b] @ (RP[c] - RP[b])).rotation_difference(tg - el) @ D[b]
# 手掌握槍方向
def handrot(s, d, palm):
    a = (RP[f'middle_01_{s}'] - RP[f'hand_{s}']).normalized(); ac = (RP[f'pinky_01_{s}'] - RP[f'index_01_{s}']).normalized(); p = a.cross(ac); p = p if p.z < 0 else -p; p = (p - a * p.dot(a)).normalized()
    d = d.normalized(); palm = (palm - d * palm.dot(d)).normalized(); R = lambda x, y: Matrix((x, y, x.cross(y))).transposed(); return (R(d, palm) @ R(a, p).inverted()).to_quaternion()
HR = handrot('r', Vector((.16, -.70, -.60)), Vector((1, .20, .05))); HL = handrot('l', Vector((-.62, -.76, .10)), Vector((-.12, .05, 1)))
def curl(D, s, ang, thumb=20):
    h = D[f'hand_{s}']; a = (RP[f'middle_01_{s}'] - RP[f'hand_{s}']).normalized(); ac = (RP[f'pinky_01_{s}'] - RP[f'index_01_{s}']).normalized(); p = a.cross(ac); p = p if p.z < 0 else -p; ax = a.cross(p).normalized()
    for k in ('index', 'middle', 'ring', 'pinky'):
        for j in (1, 2, 3): D[f'{k}_0{j}_{s}'] = h @ Quaternion(ax, math.radians(ang * j * .92))
    # 拇指繞過槍身，扣在另一側
    for j, (x, y, z) in enumerate(((-.62, .42, .66), (-.05, .55, .83), (.45, .62, .64)), 1):
        n = f'thumb_0{j}_{s}'; r = (RP[f'thumb_0{j + 1}_{s}'] if j < 3 else TB[n].tail_local) - RP[n]; t = h @ (ac * x + a * y + p * z); D[n] = (h @ r).rotation_difference(t) @ h
def untwist(D, s, k=.55):
    """手腕的扭轉分一半給前臂，袖口才不會擰成一團"""
    b, c = f'lowerarm_{s}', f'hand_{s}'; f = (D[b] @ (RP[c] - RP[b])).normalized(); q = D[c] @ D[b].inverted(); a = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(f), q.w); a = math.atan2(math.sin(a), math.cos(a)); D[b] = Quaternion(f, a * k) @ D[b]
MISSD = {}
FORE = Vector((0, -.25, .003)); OFFR = RP['weapon'] - RP['hand_r']
hl = (RP['middle_01_l'] - RP['hand_l']); acl = (RP['pinky_01_l'] - RP['index_01_l']).normalized(); pl_ = hl.normalized().cross(acl); pl_ = pl_ if pl_.z < 0 else -pl_; OFFL = hl * .86 + pl_ * .030
def hold(D, pv, G, Q, left=True, pr=Vector((-.55, .5, -.8)), pl=Vector((.5, .1, -1)), grip=None):
    hq = Q @ (grip or HR); shrug(D, pv, 'r', G - hq @ OFFR); ik(D, pv, 'r', G - hq @ OFFR, pr); D['hand_r'] = hq; untwist(D, 'r'); curl(D, 'r', 50)
    D['weapon'] = Q
    G = fk(D, pv)['weapon']      # 右手搆不到時槍會跟著手，左手以實際的槍為準
    if left: lq = Q @ HL; shrug(D, pv, 'l', G + Q @ FORE - lq @ OFFL); ik(D, pv, 'l', G + Q @ FORE - lq @ OFFL, pl); D['hand_l'] = lq; untwist(D, 'l'); curl(D, 'l', 54)
def euler(yaw, pitch, roll=0): return Quaternion((0, 0, 1), math.radians(yaw)) @ Quaternion((1, 0, 0), math.radians(-pitch)) @ Quaternion((0, 1, 0), math.radians(roll))
def carry(D, pv, t=0):
    q = D['spine_03'].slerp(Quaternion(), .72); D['head'] = D['head'].slerp(Quaternion((1, 0, 0), math.radians(4)), .8); P = fk(D, pv); hold(D, pv, P['spine_03'] + q @ Vector((-.150, -.235, -.185)), q @ euler(50, 27, -14), pl=Vector((1, .1, -.8)))
def aim(D, pv, kick=0, low=0):
    for b, a in (('spine_01', -12), ('spine_02', -14), ('spine_03', -16)): turn(D, b, Quaternion((0, 0, 1), math.radians(a)))
    turn(D, 'spine_01', Quaternion((1, 0, 0), math.radians(7)))
    P = fk(D, pv); face = Quaternion((0, 0, 1), math.radians(4)) @ Quaternion((0, 1, 0), math.radians(-16)) @ Quaternion((1, 0, 0), math.radians(9 - low * .3)); D['neck_01'] = Quaternion((0, 0, 1), math.radians(-14)) @ D['neck_01']; D['head'] = face
    P = fk(D, pv); eye = P['head'] + face @ Vector((-.034, -.085, .075)); Q = euler(1.5, 0 - low + kick * 5)
    G = Vector((eye.x - .012, eye.y - .150, eye.z - .072)) + Vector((0, kick * .035, kick * .008 - low * .003)); hold(D, pv, G, Q, pr=Vector((-1, .25, -.55)), pl=Vector((.35, 0, -1)))
CL = {}
def clip(name, n, fn): MISSD.clear(); CL[name] = [fn(i / 30, i / max(1, n - 1)) for i in range(n)]; print('REACH', name, {k: round(v, 3) for k, v in MISSD.items() if v > .004})
def base(u, a, post=None, speed=1):
    def f(t, x):
        D, pv = sample(u, a, t * speed)
        if post: post(D, pv, x)
        return D, pv
    return f
def loop(name, u, a, post=None): clip(name, max(2, round(dur(u, a) * 30) + 1), base(u, a, post))
C = lambda D, pv, x: carry(D, pv)
loop('Idle', 'ual1', 'Idle_Loop', C); loop('Walk', 'ual1', 'Walk_Loop', C); loop('Run', 'ual1', 'Jog_Fwd_Loop', C); loop('Sprint', 'ual1', 'Sprint_Loop', C); loop('Crouch', 'ual1', 'Crouch_Idle_Loop', C)
loop('Aim', 'ual1', 'Idle_Loop', lambda D, pv, x: aim(D, pv)); loop('CrouchAim', 'ual1', 'Crouch_Idle_Loop', lambda D, pv, x: aim(D, pv))
clip('Shoot', 14, base('ual1', 'Idle_Loop', lambda D, pv, x: aim(D, pv, math.exp(-x * 5) * min(1, x * 12))))
def bolt(D, pv, x):
    k = math.sin(math.pi * min(1, max(0, (x - .12) / .76))); aim(D, pv, 0, 14 * min(1, k * 2)); 
    if .15 < x < .85:
        P = fk(D, pv); Q = D['weapon']; r = math.sin((x - .15) / .7 * math.pi * 2) * .5 + .5; ik(D, pv, 'r', P['weapon'] + Q @ Vector((-.075, .05 + .08 * (1 - r), .075)) - D['hand_r'] @ OFFR, Vector((-1, .25, -.55)))
        P2 = fk(D, pv)
clip('Bolt', 36, base('ual1', 'Idle_Loop', bolt))
def stab(D, pv, x):
    k = 1 if .30 < x < .42 else max(0, min(1, x / .30)) ** 2 if x <= .3 else max(0, 1 - (x - .42) / .58) ** 1.5; back = math.sin(min(1, x / .25) * math.pi) * .10 if x < .25 else 0
    for b, a in (('spine_01', -12), ('spine_02', -12), ('spine_03', -8)): turn(D, b, Quaternion((0, 0, 1), math.radians(a - 6 + 10 * k)))
    turn(D, 'spine_01', Quaternion((1, 0, 0), math.radians(6 + 12 * k))); D['head'] = Quaternion((1, 0, 0), math.radians(8)); P = fk(D, pv); hold(D, pv, P['spine_03'] + Vector((-.09, -.16 - .20 * k + back, -.15 + .05 * k)), euler(3, 6))
clip('Stab', 26, base('ual1', 'Idle_Loop', stab))
loop('Hit', 'ual1', 'Hit_Chest', C); loop('Death', 'ual1', 'Death01'); loop('Slash', 'ual2', 'Sword_Regular_A'); loop('SwordIdle', 'ual1', 'Sword_Idle'); loop('Sit', 'ual1', 'Sitting_Idle_Loop')
# 單手武器、手槍與騎馬
loop('Idle1', 'ual1', 'Idle_Loop'); loop('Walk1', 'ual1', 'Walk_Loop'); loop('Run1', 'ual1', 'Jog_Fwd_Loop'); loop('Sprint1', 'ual1', 'Sprint_Loop'); loop('Hit1', 'ual1', 'Hit_Chest')
loop('SlashB', 'ual2', 'Sword_Regular_B'); loop('Over', 'ual1', 'Sword_Attack'); loop('Block', 'ual2', 'Sword_Block'); loop('PAim', 'ual1', 'Pistol_Idle_Loop'); loop('PShoot', 'ual1', 'Pistol_Shoot'); loop('PReload', 'ual1', 'Pistol_Reload')
def ride(D, pv, x):
    for s, g in (('l', 1), ('r', -1)):
        q = Quaternion((0, 0, 1), math.radians(36 * g)); D[f'thigh_{s}'] = q @ Quaternion((1, 0, 0), math.radians(-56)); D[f'calf_{s}'] = q @ Quaternion((1, 0, 0), math.radians(14)); D[f'foot_{s}'] = D[f'ball_{s}'] = Quaternion((0, 0, 1), math.radians(22 * g))
    pv.x, pv.y, pv.z = RP['pelvis']
def rideC(D, pv, x): ride(D, pv, x); carry(D, pv)
loop('Ride', 'ual1', 'Idle_Loop', ride); loop('RideC', 'ual1', 'Idle_Loop', rideC)
for k in ('Slash', 'SlashB', 'Over', 'Stab', 'Block', 'PShoot'):
    ps = [fk(D, pv)['hand_r'] for D, pv in CL[k]]; v = [(b - a).length for a, b in zip(ps, ps[1:])]; i = max(range(len(v)), key=v.__getitem__); print('PEAK', k, len(ps), round(i / len(v), 2), ' '.join('%.0f' % (x * 1000) for x in v[::2]))
for s in SRC.values(): bpy.data.objects.remove(s)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
# 死亡時槍留在手裡；寫進關鍵影格
for b in rig.pose.bones: b.rotation_mode = 'QUATERNION'
rig.animation_data_create()
for name, fr in CL.items():
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data.action = act; prev = {}
    for i, (D, pv) in enumerate(fr):
        for n in order:
            pb = rig.pose.bones[n]; dp = D[PAR[n]] if PAR[n] else Quaternion(); q = RR[n].inverted() @ dp.inverted() @ D[n] @ RR[n]
            if n in prev and prev[n].dot(q) < 0: q.negate()
            prev[n] = q.copy(); pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=i)
            if n == 'pelvis': pb.location = RR[n].inverted() @ (pv - RP[n]); pb.keyframe_insert('location', frame=i)
    print('CLIP', name, len(fr))
S.frame_start = 0; bpy.ops.wm.save_as_mainfile(filepath=W + r'\soldier_anim.blend')
for m in (o.data.materials[0] for o in bpy.data.objects if o.type == 'MESH'): pass
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT + r'\Soldier.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.3, use_mesh_modifiers=False, mesh_smooth_type='FACE', use_tspace=False, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
print('DONE')
