using UnityEngine;

public partial class HUD
{
    int ending=-1;
    float endingAt;
    public static void BeginEnding(int index)
    {
        if(page2!=null) return;
        I.ending=index; I.endingAt=Time.unscaledTime;
    }
    bool EndScene()
    {
        if(ending<0) return false;
        float elapsed=Time.unscaledTime-endingAt;
        if(elapsed>=6.5f || title!="結局："+Game.FateName[ending]) { ending=-1; return false; }
        if(Event.current.type==EventType.Repaint)
        {
            float progress=Mathf.SmoothStep(0,1,elapsed/6.5f);
            float fade=Mathf.Clamp01(Mathf.Min(elapsed*2,(6.5f-elapsed)*2));
            Box(0,0,W,H,new Color(.04f,.03f,.025f,fade));
            float width=W*(1.28f-progress*.23f);
            float height=Mathf.Max(H,width*World.HalfZ/World.HalfX);
            float left=(W-width)*(.2f+progress*.5f), top=(H-height)/2;
            GUI.color=new Color(.86f,.77f,.56f,fade*.65f);
            if (World.MapTex) GUI.DrawTexture(new Rect(left,top,width,height), World.MapTex);
            GUI.color=Color.white;
            int count=0;
            foreach(var site in World.Sites)
            {
                if(!site.Capturable || !(site.owner==Fac.Player || site.fief)) continue;
                float size=10*Mathf.SmoothStep(0,1,elapsed*2-(count++%20)*.16f);
                float x=left+width*(.5f+(site.c.x-World.MidX)/(2*World.HalfX));
                float y=top+height*(.5f-site.c.y/(2*World.HalfZ));
                Box(x-size/2,y-size/2,size,size,new Color(.99f,.7f,.2f,fade));
            }
            float y0=H*.54f-60*progress;
            Box(0,y0-65,W,235,new Color(.055f,.04f,.03f,.88f*fade));
            float line=410*Mathf.SmoothStep(0,1,elapsed/1.8f);
            var gold=Gold; gold.a=fade;
            Box(W/2-line,y0+52,line*2,2,gold);
            Label(W/2-125,y0-32,650,75,Game.FateName[ending],big,gold);
            var paper=Paper; paper.a=fade*Mathf.Clamp01(elapsed-1);
            Label(W/2-470,y0+76,940,84,Game.FateTale[ending],center,paper);
        }
        if(GUI.Button(new Rect(W-194,H-80,154,48),"略過",btn)) ending=-1;
        return true;
    }
}
