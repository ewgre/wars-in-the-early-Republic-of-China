using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// 只在近距離顯示。所有配件共用頂點色材質，整件行裝合為一個網格。
public static class TravelKit
{
    static readonly Mesh[] cache = new Mesh[5];
    /// <summary>美軍帆布背包：背包、捲毯、帆布帶，沒有皮件。</summary>
    public static Mesh Haversack(Matrix4x4 rest) => cache[4] ? cache[4] : cache[4] = Make(rest.inverse, 4);
    public static void Add(Transform spine, Matrix4x4 rest, LODGroup group, int look)
    {
        if (!spine || !group || Web.Phone) return;
        var levels = group.GetLODs();
        if (levels.Length == 0) return;
        var obj = new GameObject("TravelKit");
        obj.layer = spine.gameObject.layer;
        obj.transform.SetParent(spine, false);
        if (!cache[look]) cache[look] = Make(rest.inverse, look);
        obj.AddComponent<MeshFilter>().sharedMesh = cache[look];
        var r = obj.AddComponent<MeshRenderer>();
        r.sharedMaterial = Art.Dynamic;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        levels[0].renderers = levels[0].renderers.Concat(new Renderer[]{r}).ToArray();
        group.SetLODs(levels);
    }
    static Mesh Make(Matrix4x4 bone, int look)
    {
        var v = new List<Vector3>(); var t = new List<int>(); var colours = new List<Color32>();
        Color32 C(byte r, byte g, byte b) => new Color32(r,g,b,255);
        var leather = C(83,54,32); var edge = C(44,32,24); var brass = C(183,138,65);
        var fabric = look == 0 ? C(111,113,86) : look == 1 ? C(93,100,107) : look == 2 ? C(144,106,73) : C(60,78,94);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 colour)
        {
            int n=v.Count;
            v.Add(bone.MultiplyPoint3x4(a)); v.Add(bone.MultiplyPoint3x4(b));
            v.Add(bone.MultiplyPoint3x4(c)); v.Add(bone.MultiplyPoint3x4(d));
            for(int i=0;i<4;i++) colours.Add(colour);
            t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
        }
        void Box(Vector3 p,Vector3 size,Color32 colour, float tilt=0)
        {
            var rot=Quaternion.AngleAxis(tilt,Vector3.forward);
            var x=rot*Vector3.right*size.x*.5f;var y=rot*Vector3.up*size.y*.5f;var z=Vector3.forward*size.z*.5f;
            void Face(Vector3 o, Vector3 a, Vector3 b) => Quad(o-a-b,o+a-b,o+a+b,o-a+b,colour);
            Face(p+z,x,y);Face(p-z,-x,y);Face(p+x,y,z);Face(p-x,-y,z);Face(p+y,z,x);Face(p-y,-z,x);
        }
        void Roll(float x,float length,float radius,Color32 colour)
        {
            int sides=Web.On ? 8 : 18;
            var p=new Vector3(x,1.417f,-.232f);var end=Vector3.right*length*.5f;
            Vector3 Around(int i) => Quaternion.AngleAxis(360f*i/sides,Vector3.right)*Vector3.up*radius;
            for(int i=0;i<sides;i++)
            {
                var a=Around(i);var b=Around(i+1);
                Quad(p-end+a,p-end+b,p+end+b,p+end+a,colour);
                Quad(p+end,p+end+a,p+end+b,p+end,colour);
                Quad(p-end,p-end+b,p-end+a,p-end,colour);
            }
        }
        if(look==4)
        {
            var tan=C(150,134,92); var dark=C(118,105,70); var roll=C(82,80,54); var web=C(132,120,78);
            Box(new Vector3(0,1.275f,-.188f),new Vector3(.262f,.258f,.138f),tan);
            Box(new Vector3(0,1.352f,-.262f),new Vector3(.27f,.118f,.022f),dark);
            Box(new Vector3(0,1.093f,-.178f),new Vector3(.236f,.112f,.112f),dark);
            Roll(0,.372f,.056f,roll);
            foreach(int side in new[]{-1,1})
            {
                float a=.083f*side;
                Box(new Vector3(.162f*side,1.262f,-.206f),new Vector3(.086f,.33f,.098f),roll);
                Box(new Vector3(.162f*side,1.19f,-.206f),new Vector3(.092f,.022f,.104f),web);
                Box(new Vector3(.162f*side,1.33f,-.206f),new Vector3(.092f,.022f,.104f),web);
                Roll(a,.022f,.059f,web);
                Box(new Vector3(a,1.25f,-.276f),new Vector3(.022f,.25f,.009f),web);
                Box(new Vector3(a,1.093f,-.237f),new Vector3(.02f,.115f,.008f),web);
                if(!Web.On)Box(new Vector3(a,1.302f,-.283f),new Vector3(.032f,.024f,.007f),C(84,78,56));
            }
        }
        else if(look<2)
        {
            Box(new Vector3(0,1.245f,-.19f),new Vector3(.306f,.272f,.142f),fabric);
            Box(new Vector3(0,1.323f,-.269f),new Vector3(.315f,.106f,.021f),fabric);
            Roll(0,.398f,.072f,look==0?C(87,91,76):C(104,96,77));
            foreach(int side in new[]{-1,1})
            {
                float a=.102f*side;
                Roll(a,.024f,.075f,edge);
                Box(new Vector3(a,1.25f,-.283f),new Vector3(.024f,.26f,.011f),leather);
                if (!Web.On)
                {
                    Box(new Vector3(a,1.24f,-.293f),new Vector3(.039f,.033f,.008f),brass);
                    Box(new Vector3(a,1.24f,-.298f),new Vector3(.023f,.016f,.006f),edge);
                }
            }
        }
        else
        {
            // 斜背布包、包蓋滾邊、盤扣與縫線。
            var c=new Vector3(.104f,1.109f,-.161f);
            Box(c,new Vector3(.215f,.19f,.088f),fabric,-8);
            Box(c+new Vector3(0,.048f,-.05f),new Vector3(.218f,.099f,.022f),fabric,-8);
            Box(c+new Vector3(0,0,-.063f),new Vector3(.215f,.009f,.006f),edge,-8);
            Box(c+new Vector3(.018f,-.018f,-.067f),new Vector3(.022f,.05f,.012f),leather,-8);
            Box(c+new Vector3(.018f,-.028f,-.076f),new Vector3(.013f,.012f,.006f),brass);
            
            // 背帶從包蓋沿背部向內收，越過肩頭後埋進衣領，避免端點懸空。
            var path=new[]{new Vector3(.082f,1.18f,-.166f),new Vector3(-.043f,1.313f,-.148f),
                new Vector3(-.1f,1.369f,-.144f),new Vector3(-.125f,1.404f,-.115f),
                new Vector3(-.125f,1.412f,-.083f),new Vector3(-.112f,1.373f,-.04f)};
            var last=Vector3.zero;
            for(int i=0;i<path.Length;i++){
                var a=path[Mathf.Max(0,i-1)];var b=path[i];
                var w=Vector3.Slerp(new Vector3(.74f,.67f,0),Vector3.right,Mathf.Clamp01((i-1)*.5f))*.015f;
                if(i>0){
                    Quad(a-last,a+last,b+w,b-w,leather);
                    Quad(b-w,b+w,a+last,a-last,leather);
                }
                last=w;
            }
            if(!Web.On) for(int j=0;j<11;j++)
                Box(c+new Vector3(-.09f+j*.018f,.022f-j*.0025f,-.064f),new Vector3(.01f,.002f,.002f),C(199,163,103),-8);
        }
        var mesh=new Mesh { name="行裝"+look };
        mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetColors(colours);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }
}
