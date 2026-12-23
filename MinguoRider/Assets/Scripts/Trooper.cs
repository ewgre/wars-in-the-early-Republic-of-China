using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質士兵：真人比例、蒙皮、布料皺褶貼圖、三級精細度。動作片段在 Blender 就做好（blender/hd）。</summary>
public class Trooper : MonoBehaviour
{
    static GameObject prefab; static Material body, brow;
    Animation anim; string now;
    public static Trooper Spawn(Vector3 pos, float yaw)
    {
        if (!prefab) { prefab = Resources.Load<GameObject>("HD/Soldier"); body = Resources.Load<Material>("HD/SoldierMat"); brow = Resources.Load<Material>("HD/BrowMat"); }
        var g = Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0)); g.name = "Trooper"; return g.AddComponent<Trooper>();
    }
    void Awake()
    {
        anim = GetComponentInChildren<Animation>(); anim.cullingType = AnimationCullingType.BasedOnRenderers;
        var rs = GetComponentsInChildren<SkinnedMeshRenderer>(); var old = GetComponentInChildren<LODGroup>(); if (old) DestroyImmediate(old);
        foreach (var r in rs) { r.sharedMaterial = r.name.StartsWith("Brow") ? brow : body; r.updateWhenOffscreen = false; if (r.name.StartsWith("Brow")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        Renderer[] L(int i) => rs.Where(r => r.name.EndsWith("LOD" + i) || i == 0 && r.name.StartsWith("Brow")).ToArray();
        foreach (SkinnedMeshRenderer r in L(1)) r.quality = SkinQuality.Bone2; foreach (SkinnedMeshRenderer r in L(2)) r.quality = SkinQuality.Bone1;
        var g = gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(.30f, L(0)), new LOD(.09f, L(1)), new LOD(.006f, L(2)) }); g.RecalculateBounds();
    }
    /// <summary>播放片段；phase 讓一群人不會動作完全同步。</summary>
    public void Play(string clip, float fade = .18f, float phase = -1)
    {
        if (now == clip) return; now = clip; anim.CrossFade(clip, fade); if (phase >= 0) anim[clip].normalizedTime = phase;
    }
    public IEnumerable<string> Clips => from AnimationState s in anim select s.name;
    /// <summary>停在片段的某一刻（拍照用）。</summary>
    public void Freeze(string clip, float at) { now = clip; anim.Play(clip); anim[clip].normalizedTime = at; anim[clip].speed = 0; anim.Sample(); }
    public int Tris(int lod) => GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.EndsWith("LOD" + lod)).Sum(r => r.sharedMesh.triangles.Length / 3);
}