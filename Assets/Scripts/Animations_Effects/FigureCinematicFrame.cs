using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TCG
{
    // Decorative screen-space atmosphere: an open focus aperture, travelling edge light and pressure waves.
    // No raycaster, portrait, opaque banner or changes to shared post-processing volumes.
    public sealed class FigureCinematicFrame : MaskableGraphic
    {
        private float time, strength, tension, kick, shade, tint, intro;
        private Vector2 focus;
        private Color accent;
        private TextMeshProUGUI caption;
        internal static FigureCinematicFrame Create(string title, bool showTitle)
        {
            var go = new GameObject("Special — field atmosphere",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasRenderer),typeof(FigureCinematicFrame));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 21000;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=0.5f;
            var ink=go.GetComponent<FigureCinematicFrame>();ink.raycastTarget=false;ink.maskable=false;
            if(showTitle && !string.IsNullOrWhiteSpace(title) && !title.StartsWith("SM0"))
            {
                var label = new GameObject("Move title",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
                label.transform.SetParent(go.transform,false);
                ink.caption=label.GetComponent<TextMeshProUGUI>();ink.caption.text=title.ToUpperInvariant();
                ink.caption.font=TMP_Settings.defaultFontAsset;ink.caption.fontSize=26;ink.caption.characterSpacing=12;
                ink.caption.alignment=TextAlignmentOptions.Center;ink.caption.raycastTarget=false;
                ink.caption.color=new Color(1,0.9f,0.64f,0);ink.caption.rectTransform.sizeDelta=new Vector2(900,70);
            }
            return ink;
        }
        internal void Sample(float t,Vector2 focalPoint,Color color,float alpha,float pressure,float impulse,float darkness,float edgeTint,float introDuration)
        {
            time=t;focus=focalPoint;accent=color;strength=alpha;tension=pressure;kick=impulse;shade=darkness;tint=edgeTint;intro=introDuration;
            if(caption)
            {
                float u=Mathf.Clamp01(t/Mathf.Max(0.05f,intro));
                float a=Mathf.Sin(u*Mathf.PI)*strength*0.85f;
                caption.alpha=a;
                caption.rectTransform.anchoredPosition=new Vector2((focus.x-0.5f)*rectTransform.rect.width*0.28f,rectTransform.rect.height*0.22f+(1-u)*30);
            }
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(strength<=0.001f) return;
            Rect rect=rectTransform.rect;
            Vector2 center=new Vector2(rect.xMin+rect.width*focus.x,rect.yMin+rect.height*focus.y);
            // Transparent aperture follows the actual miniature. Only the outer field darkens.
            const int around=96, rings=5;
            int first=vh.currentVertCount;
            for(int r=0;r<=rings;r++)
            {
                float v=r/(float)rings;
                float radius=Mathf.Lerp(0.19f,1.8f,v);
                for(int n=0;n<=around;n++)
                {
                    float angle=n*Mathf.PI*2/around;
                    Vector2 p=center+new Vector2(Mathf.Cos(angle)*rect.width,Mathf.Sin(angle)*rect.height)*radius;
                    float a=shade*strength*Mathf.SmoothStep(0,1,v*2);
                    vh.AddVert(p,new Color(0.012f,0.019f,0.018f,a),Vector2.zero);
                    if(r>0 && n>0) {int i=first+r*(around+1)+n;vh.AddTriangle(i,i-1,i-around-1);vh.AddTriangle(i-1,i-around-2,i-around-1);}
                }
            }
            // Soft gradients along the edge move in opposite directions, never obscuring the action.
            for(int edge=0;edge<2;edge++)
            {
                float x=edge==0?rect.xMin:rect.xMax;
                for(int n=0;n<36;n++)
                {
                    float u=n/36f,v=(n+1)/36f;
                    float waveA=0.5f+0.5f*Mathf.Sin(u*7+time*(edge==0?1.8f:-1.6f));
                    float waveB=0.5f+0.5f*Mathf.Sin(v*7+time*(edge==0?1.8f:-1.6f));
                    float sign=edge==0?1:-1;
                    float widthA=sign*rect.width*(0.055f+0.035f*waveA+kick*0.025f);
                    float widthB=sign*rect.width*(0.055f+0.035f*waveB+kick*0.025f);
                    Color ca=Color.Lerp(accent,new Color(1,0.68f,0.25f),waveA*0.6f), cb=Color.Lerp(accent,new Color(1,0.68f,0.25f),waveB*0.6f);
                    ca.a=strength*tint*(0.4f+0.6f*waveA+kick*0.3f);cb.a=strength*tint*(0.4f+0.6f*waveB+kick*0.3f);
                    Edge(vh,new Vector2(x,Mathf.Lerp(rect.yMin,rect.yMax,u)),new Vector2(x,Mathf.Lerp(rect.yMin,rect.yMax,v)),widthA,widthB,ca,cb);
                }
            }
            // An incomplete orbit identifies the field figure; it merges into the move's own energy.
            float introAlpha=Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Mathf.Max(0.05f,intro)))*strength;
            for(int n=0;n<64;n++)
            {
                float u=n/64f,v=(n+1)/64f;
                float a=time*2.7f+u*5.2f,b=time*2.7f+v*5.2f;
                float radius=rect.height*(0.115f+0.025f*Mathf.Sin(time*4));
                Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a)*0.65f)*radius;
                Vector2 q=center+new Vector2(Mathf.Cos(b),Mathf.Sin(b)*0.65f)*radius;
                Line(vh,p,q,1.5f,accent,introAlpha*Mathf.Sin(u*Mathf.PI)*0.65f);
            }
            if(kick>0.015f)
            {
                Color flash=new Color(1,0.85f,0.52f,kick*0.055f*strength);
                int i=vh.currentVertCount;
                vh.AddVert(new Vector2(rect.xMin,rect.yMin),flash,Vector2.zero);vh.AddVert(new Vector2(rect.xMax,rect.yMin),flash,Vector2.zero);
                vh.AddVert(new Vector2(rect.xMax,rect.yMax),flash,Vector2.zero);vh.AddVert(new Vector2(rect.xMin,rect.yMax),flash,Vector2.zero);
                vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
            }
        }
        private static void Edge(VertexHelper vh,Vector2 a,Vector2 b,float widthA,float widthB,Color ca,Color cb)
        {
            int i=vh.currentVertCount;Color clearA=ca,clearB=cb;clearA.a=clearB.a=0;
            vh.AddVert(a,ca,Vector2.zero);vh.AddVert(b,cb,Vector2.zero);
            vh.AddVert(b+Vector2.right*widthB,clearB,Vector2.zero);vh.AddVert(a+Vector2.right*widthA,clearA,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        private static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c,float alpha)
        {
            if(alpha<0.005f) return;
            Vector2 d=(b-a).normalized;Vector2 n=new Vector2(-d.y,d.x)*width;c.a=alpha;
            int i=vh.currentVertCount;vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);
            vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
    }
}
