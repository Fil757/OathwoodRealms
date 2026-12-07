using UnityEngine;
using UnityEngine.UI;

/// <summary>Procedural layered energy: the same bounded mesh is rebuilt in place.</summary>
public sealed class ArcaneSiegeGraphic : MaskableGraphic
{
    public ArcaneSiegeConfig Config;
    public Vector2 P1, P2, BannerCenter;
    public float ReadyP1, ReadyP2, HoverP1 = 1, HoverP2 = 1;
    public float Clock, Elapsed, Intensity, BannerAlpha, BannerProgress;
    public int Side, BannerSide;
    public bool Active;
    VertexHelper mesh;
    const float Tau = Mathf.PI * 2;

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        if (!Config) return;
        mesh = helper;
        if (Active) DrawAttack();
        else
        {
            DrawReady(P1, 0, ReadyP1, HoverP1);
            DrawReady(P2, 1, ReadyP2, HoverP2);
        }
        if (BannerAlpha > .001f) DrawBanner();
    }

    static Color Alpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    static Vector2 Polar(float angle, float radius) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    static float Noise(float seed) => Mathf.Repeat(Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f, 1);

    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(a, ca, Vector2.zero); mesh.AddVert(b, cb, Vector2.zero);
        mesh.AddVert(c, cc, Vector2.zero); mesh.AddVert(d, cd, Vector2.zero);
        mesh.AddTriangle(n, n + 1, n + 2); mesh.AddTriangle(n, n + 2, n + 3);
    }
    void Line(Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 v = b - a;
        if (v.sqrMagnitude < .001f) return;
        Vector2 n = new Vector2(-v.y, v.x).normalized * width * .5f;
        Quad(a - n, a + n, b + n, b - n, tint, tint, tint, tint);
    }
    void Glow(Vector2 point, float radius, Color tint, float opacity)
    {
        if (radius < .1f || opacity <= 0) return;
        const int steps = 32;
        int center = mesh.currentVertCount;
        mesh.AddVert(point, Alpha(tint, opacity), Vector2.zero);
        for (int i = 0; i <= steps; i++) mesh.AddVert(point + Polar(i * Tau / steps, radius), Alpha(tint, 0), Vector2.zero);
        for (int i = 0; i < steps; i++) mesh.AddTriangle(center, center + i + 1, center + i + 2);
    }
    void Ring(Vector2 center, float radius, float width, float rotation, Color tint, float fraction = 1, float flatten = 1)
    {
        const int segments = 72;
        for (int i = 0; i < segments; i++)
        {
            float a = rotation + i * Tau / segments * fraction, b = rotation + (i + 1) * Tau / segments * fraction;
            Vector2 v = Polar(a, 1), w = Polar(b, 1); v.y *= flatten; w.y *= flatten;
            Quad(center + v * (radius - width), center + v * radius,
                center + w * radius, center + w * (radius - width), tint, tint, tint, tint);
        }
    }
    void Runes(Vector2 center, float radius, float rotation, Color tint, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = rotation + i * Tau / count;
            Vector2 radial = Polar(a, 1), tangent = Polar(a + Mathf.PI / 2, 1), p = center + radial * radius;
            float size = radius * .065f;
            Line(p - radial * size, p + radial * size, 1.6f, tint);
            Line(p, p + radial * size * .5f + tangent * size * .8f, 1.5f, tint);
            Line(p + radial * size, p + tangent * size * .7f, 1.5f, tint);
            if (i % 3 == 0) Line(p - radial * size, p - tangent * size, 1.5f, tint);
        }
    }

    void DrawReady(Vector2 p, int side, float alpha, float hover)
    {
        if (alpha < .001f) return;
        var c = Config.ColorFor(side);
        float pulse = .65f + .2f * Mathf.Sin(Clock * Tau * Config.pulseFrequency);
        float r = Config.readyRadius * hover;
        float rotation = Clock * Config.rotationSpeed * Mathf.Deg2Rad;
        Glow(p, r * 1.8f, c, .18f * pulse * alpha);
        Ring(p, r, 1.7f, rotation, Alpha(c, .55f * alpha), .76f);
        Ring(p, r * 1.18f, 1.1f, -rotation * .6f, Alpha(Config.coreColor, .38f * alpha), .65f);
        Runes(p, r * 1.08f, -rotation * .6f, Alpha(c, .65f * alpha), 12);
        Glow(p, r * .38f, Config.coreColor, pulse * .2f * alpha);
        for (int i = 0; i < 12; i++)
        {
            float t = Mathf.Repeat(Clock * .24f + Noise(i + 8), 1);
            Vector2 at = p + new Vector2((Noise(i + 22) - .5f) * r * 2, t * r * 1.9f - r * .2f);
            Glow(at, 3.5f * hover, c, Mathf.Sin(t * Mathf.PI) * alpha * .7f);
        }
    }

    void Plasma(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint, float mode, float time, float strength)
    {
        int first = mesh.currentVertCount;
        AddPlasmaVertex(a, new Vector2(mode == 2 ? 0 : -1, -1), tint, mode, time, strength);
        AddPlasmaVertex(b, new Vector2(mode == 2 ? 0 : -1, 1), tint, mode, time, strength);
        AddPlasmaVertex(c, new Vector2(1, 1), tint, mode, time, strength);
        AddPlasmaVertex(d, new Vector2(1, -1), tint, mode, time, strength);
        mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
    }
    void AddPlasmaVertex(Vector2 position, Vector2 uv, Color tint, float mode, float time, float strength)
    {
        var vertex = UIVertex.simpleVert;
        vertex.position = position; vertex.color = tint; vertex.uv0 = uv;
        vertex.uv1 = new Vector4(mode, time, Config.emission * strength, 1);
        vertex.uv2 = new Vector4(Config.turbulence, Config.beamCoreFraction, 0, 0);
        vertex.uv3 = Config.coreColor;
        mesh.AddVert(vertex);
    }
    void Orb(Vector2 p, float radius, Color c, float alpha, float mode, float time, float strength = 1)
    {
        if (alpha <= .001f || radius <= 0) return;
        Plasma(p + new Vector2(-radius, -radius), p + new Vector2(-radius, radius),
            p + new Vector2(radius, radius), p + new Vector2(radius, -radius), Alpha(c, alpha), mode, time, strength);
    }
    void FullScreen(Color c)
    {
        Rect r = rectTransform.rect;
        Quad(r.min, new Vector2(r.xMin, r.yMax), r.max, new Vector2(r.xMax, r.yMin), c, c, c, c);
    }
    void Edges(Color tint, float strength)
    {
        Rect r = rectTransform.rect;
        float w = r.width * .13f, h = r.height * .18f;
        Color clear = Alpha(tint, 0), bright = Alpha(tint, strength);
        Quad(r.min, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin+w,r.yMax), new Vector2(r.xMin+w,r.yMin), bright,bright,clear,clear);
        Quad(new Vector2(r.xMax-w,r.yMin),new Vector2(r.xMax-w,r.yMax),r.max,new Vector2(r.xMax,r.yMin),clear,clear,bright,bright);
        Quad(r.min,new Vector2(r.xMin,r.yMin+h),new Vector2(r.xMax,r.yMin+h),new Vector2(r.xMax,r.yMin),bright,clear,clear,bright);
        Quad(new Vector2(r.xMin,r.yMax-h),new Vector2(r.xMin,r.yMax),r.max,new Vector2(r.xMax,r.yMax-h),clear,bright,bright,clear);
    }

    void DrawBanner()
    {
        var c = Config.ColorFor(BannerSide);
        float a = BannerAlpha, u = BannerProgress;
        float snap = Mathf.Exp(-u * 20);
        FullScreen(new Color(.01f,.015f,.03f,a*.18f));
        Glow(BannerCenter, Config.bannerEnergyRadius, c, a*.28f);
        for (int i = 0; i < 3; i++)
        {
            float radius = Config.bannerEnergyRadius * (.25f + u * (1.3f + i*.25f));
            Ring(BannerCenter, radius, 2.5f, i + u * (i%2==0?2:-2), Alpha(c, a*(1-u)*.7f), .82f, .34f);
        }
        float half = Mathf.Min(rectTransform.rect.width*.43f, Config.bannerEnergyRadius*1.4f);
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 start = BannerCenter + Vector2.right * half * s;
            Lightning(start, BannerCenter + new Vector2(half * .4f * s, 90 * s), c, a*.65f, s+2);
            Line(BannerCenter+new Vector2(-half,95*s), BannerCenter+new Vector2(half,95*s), 2, Alpha(Config.coreColor,a*.55f));
        }
        for (int i=0;i<32;i++)
        {
            float life=Mathf.Repeat(u*1.6f+Noise(i),1);
            Vector2 p=BannerCenter+new Vector2((Noise(i+12)-.5f)*half*2,(life-.3f)*330);
            Line(p,p+Vector2.up*(10+20*life),1.5f,Alpha(c,Mathf.Sin(life*Mathf.PI)*a));
        }
        Glow(BannerCenter+Vector2.right*Mathf.Lerp(-half,half,Mathf.Clamp01(u*1.8f)),90,Config.coreColor,a*.8f);
        FullScreen(Alpha(Config.coreColor,snap*Config.bannerFlash));
    }

    void DrawAttack()
    {
        var cfg = Config;
        Vector2 home = (Side == 0 ? P1 : P2) + cfg.sourceOffset;
        Vector2 target = (Side == 0 ? P2 : P1) + cfg.targetOffset;
        Vector2 forward = (target - home).normalized;
        Vector2 core = home + forward * cfg.muzzleDistance;
        Color c = cfg.ColorFor(Side);
        float t = Elapsed, power = Intensity;
        float charge = ArcaneSiegeConfig.Curve(cfg.chargeCurve, t / Mathf.Max(.01f,cfg.convergence));
        float compress = Mathf.Clamp01((t-cfg.convergence)/Mathf.Max(.01f,cfg.maximumCharge));
        float finale = t-cfg.ExplosionTime, after = t-(cfg.ImpactTime+cfg.impact);
        float fade = after < 0 ? 1 : ArcaneSiegeConfig.Curve(cfg.decayCurve,after/Mathf.Max(.01f,cfg.aftermath));
        float warmup = Mathf.SmoothStep(0,1,t/.35f);
        FullScreen(new Color(.008f,.009f,.025f,cfg.screenDim*warmup*fade));
        float impulse = t<cfg.FireTime ? 0 : Mathf.Exp(-(t-cfg.FireTime)/Mathf.Max(.01f,cfg.flashDuration));
        float burst = finale < 0 ? 0 : Mathf.Exp(-finale/Mathf.Max(.01f,cfg.flashDuration));
        Edges(c, cfg.edgeFlash * Mathf.Max(impulse,burst));

        float spin = t*cfg.rotationSpeed*Mathf.Deg2Rad*(1+charge*cfg.chargeRotationMultiplier);
        float runeFade = t<cfg.FireTime ? warmup : Mathf.Clamp01(1-(t-cfg.FireTime)/1.1f)*.8f;
        float radius = cfg.runeRadius*(.65f+.35f*power)*(.7f+.3f*charge)*(1-compress*cfg.compression*.4f);
        if(runeFade > 0)
        {
            for(int i=0;i<Mathf.Clamp(cfg.runeCount,2,6);i++)
            {
                float r=radius*(.75f+i*.21f);
                float rotation=spin*(i%2==0?1:-1)+i;
                Vector2 center=core+forward*((i-1.5f)*26);
                Ring(center,r,cfg.runeThickness,rotation,Alpha(c,runeFade*.8f),.92f,Mathf.Lerp(cfg.runePerspective,1,i/(float)cfg.runeCount));
                Ring(center,r*.97f,1,rotation,Alpha(cfg.coreColor,runeFade*.45f),.75f);
                Runes(center,r*1.04f,rotation,Alpha(cfg.coreColor,runeFade*.9f),16+i*4);
            }
        }

        if(t < cfg.FireTime)
        {
            float pulse = 1+cfg.pulseStrength*Mathf.Sin(t*cfg.pulseSpeed*Tau*(1+charge*2));
            Vector2 unstable = core+new Vector2(Mathf.Sin(t*87),Mathf.Cos(t*103))*cfg.chargeVibration*charge*power;
            for(int i=0;i<Mathf.Clamp(cfg.energyStreams,4,24);i++)
            {
                float a=i*2.399963f+t*.17f;
                float spread=cfg.gatheringRadius*(.7f+.3f*Noise(i));
                Vector2 start=core+Polar(a,spread);
                Stream(start,unstable,c,charge,warmup,i,t);
            }
            int count=Mathf.Clamp(Mathf.RoundToInt(cfg.particleCount*cfg.particleIntensity*power),0,180);
            for(int i=0;i<count;i++)
            {
                float life=Mathf.Repeat(t*(.7f+charge*1.2f)+Noise(i),1);
                float angle=i*2.399963f+life*cfg.streamTwist;
                float distance=Mathf.Lerp(cfg.gatheringRadius,cfg.coreRadius*.4f,life*life);
                Vector2 p=core+Polar(angle,distance);
                float a=Mathf.Sin(life*Mathf.PI)*warmup;
                Line(p,p+Polar(angle,(12+45*charge)*cfg.particleSize),(2+charge*2)*cfg.particleSize,Alpha(c,a));
                Glow(p,(5+charge*5)*cfg.particleSize,cfg.coreColor,a);
            }
            float sphere=cfg.coreRadius*power*(.35f+.65f*charge)*(1-compress*cfg.compression)*pulse;
            Glow(unstable,sphere*3,c,.5f*warmup);
            Orb(unstable,sphere*1.8f,c,warmup,1,t,1+compress*.4f);
            for(int i=0;i<Mathf.Clamp(cfg.lightningCount+Mathf.RoundToInt(charge*4),1,12);i++)
            {
                float a=i*2.399963f+Mathf.Floor(t*(8+charge*12))*.7f;
                Lightning(unstable+Polar(a,sphere*.7f),unstable+Polar(a+.5f,cfg.lightningReach*(.3f+.7f*charge)),c,charge*charge,i);
            }
            float wave=Mathf.Repeat(t*cfg.pulseSpeed*.45f,1);
            Ring(unstable,radius*(.5f+wave*1.4f),4*(1-wave)+1,spin,Alpha(c,(1-wave)*charge*.65f));
        }
        if(t >= cfg.FireTime)
        {
            float release=t-cfg.FireTime;
            float arrival=Mathf.Clamp01(release/Mathf.Max(.01f,Mathf.Min(cfg.beamArrival,cfg.discharge)));
            Vector2 head=Vector2.Lerp(core,target,ArcaneSiegeConfig.Curve(cfg.travelCurve,arrival));
            float beamFade=finale < 0 ? 1 : Mathf.Clamp01(1-finale/Mathf.Max(.01f,cfg.finalExplosionDuration));
            float pressure=1+.07f*Mathf.Sin(t*37)+.04f*Mathf.Sin(t*63);
            Beam(core,head,cfg.beamWidth*power*pressure,c,beamFade,t);
            Orb(core,cfg.coreRadius*power*1.7f,c,beamFade,1,t,1.3f);
            float wave=Mathf.Clamp01(release/Mathf.Max(.01f,cfg.muzzleWaveDuration));
            for(int i=0;i<2;i++)
                Ring(core,cfg.muzzleWaveRadius*(wave*.8f+.1f+i*.1f),8*(1-wave)+1,spin,Alpha(i==0?cfg.coreColor:c,(1-wave)*.9f),1,.8f);
            Glow(core,cfg.muzzleWaveRadius*.5f,cfg.coreColor,impulse*.8f);
        }
        if(t >= cfg.ImpactTime)
        {
            float hit=t-cfg.ImpactTime;
            float sustained=finale<0?1:Mathf.Clamp01(1-finale/Mathf.Max(.01f,cfg.finalExplosionDuration));
            float beat=1+.12f*Mathf.Sin(hit*31)+.06f*Mathf.Sin(hit*67);
            if(sustained>0)
            {
                Orb(target,cfg.impactRadius*power*.55f*beat,c,sustained,3,t,1.15f);
                float wave=Mathf.Repeat(hit*3.5f,1);
                Ring(target,cfg.impactRadius*power*(.15f+wave*.6f),6*(1-wave)+1,0,Alpha(cfg.coreColor,(1-wave)*.8f*sustained));
                Debris(target,c,hit,Mathf.Clamp01(hit/.15f)*sustained,power,false);
            }
            float initialFlash=Mathf.Exp(-hit/Mathf.Max(.01f,cfg.flashDuration));
            FullScreen(Alpha(cfg.coreColor,initialFlash*cfg.impactFlash));
        }
        if(finale >= 0)
        {
            float bloom=Mathf.Clamp01(finale/Mathf.Max(.01f,cfg.finalExplosionDuration));
            float explosionAlpha=(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(finale/(cfg.finalExplosionDuration+cfg.aftermath))))*fade;
            Orb(target,cfg.impactRadius*power*(.45f+Mathf.Sqrt(bloom)*.9f),c,explosionAlpha,3,t,1.35f);
            for(int i=0;i<Mathf.Clamp(cfg.shockwaves,1,6);i++)
            {
                float u=(finale-i*cfg.shockwaveStagger)/Mathf.Max(.01f,cfg.shockwaveDuration);
                if(u<0 || u>1) continue;
                float r=cfg.impactRadius*power*(.15f+Mathf.Sqrt(u)*1.5f);
                Ring(target,r,9*(1-u)+1,-spin,Alpha(i%2==0?cfg.coreColor:c,(1-u)*.95f));
                Runes(target,r*.92f,spin,Alpha(c,(1-u)*.6f),24);
            }
            Debris(target,c,finale,fade,power,true);
            Glow(target,cfg.impactRadius*power*1.4f,cfg.coreColor,burst*.75f);
            FullScreen(Alpha(cfg.coreColor,burst*cfg.impactFlash));
        }
    }

    void Stream(Vector2 start, Vector2 end, Color c, float charge, float fade, int seed, float time)
    {
        Vector2 axis=end-start, n=new Vector2(-axis.y,axis.x).normalized;
        Vector2 last=start;
        const int steps=40;
        for(int i=1;i<=steps;i++)
        {
            float u=i/(float)steps;
            float twist=Mathf.Sin(u*Mathf.PI)*Mathf.Sin(u*5+seed)*Config.gatheringRadius*.12f*Config.streamTwist;
            Vector2 p=Vector2.Lerp(start,end,u)+n*twist;
            float packet=Mathf.Pow(Mathf.Max(0,Mathf.Cos(u*13+time*(9+charge*14)+seed)),8);
            float a=(.06f+packet*.65f)*u*fade*(.35f+.65f*charge);
            Line(last,p,Config.streamWidth*(.3f+.7f*u),Alpha(c,a));
            Line(last,p,Config.streamWidth*.2f,Alpha(Config.coreColor,a*.7f));
            last=p;
        }
    }
    void Debris(Vector2 at, Color c, float age, float fade, float power, bool burst)
    {
        int count=Mathf.Clamp(Mathf.RoundToInt(Config.particleCount*Config.particleIntensity*power),0,180);
        for(int i=0;i<count;i++)
        {
            float life=burst?age:Mathf.Repeat(age+Noise(i)*.75f,.75f);
            float speed=Config.debrisSpeed*(.35f+Noise(i+25))*(burst?1.35f:1);
            float angle=i*2.399963f;
            Vector2 dir=Polar(angle,1), p=at+dir*life*speed+Vector2.down*life*life*55;
            float alpha=fade*Mathf.Clamp01(1-life/(burst?1.5f:.8f));
            Line(p,p-dir*Config.debrisLength*(.3f+Noise(i)),(2+power*2)*Config.particleSize,Alpha(c,alpha));
            Glow(p,(6+power*3)*Config.particleSize,Config.coreColor,alpha);
        }
    }
    void Lightning(Vector2 from, Vector2 to, Color c, float alpha, int seed)
    {
        Vector2 axis=to-from,normal=new Vector2(-axis.y,axis.x).normalized,last=from;
        for(int i=1;i<=20;i++)
        {
            float u=i/20f;
            float noise=Noise(seed*27+i+Mathf.Floor(Clock*20))-.5f;
            Vector2 p=Vector2.Lerp(from,to,u)+normal*noise*55*Config.turbulence*Mathf.Sin(u*Mathf.PI);
            Line(last,p,Config.lightningWidth*4,Alpha(c,alpha*.2f));
            Line(last,p,Config.lightningWidth,Alpha(Config.coreColor,alpha));
            if(i%5==0) Line(p,p+normal*noise*70,Config.lightningWidth*.65f,Alpha(c,alpha*.65f));
            last=p;
        }
    }
    void Beam(Vector2 from, Vector2 to, float width, Color c, float alpha, float time)
    {
        if(alpha<=0 || (to-from).sqrMagnitude<1) return;
        Vector2 axis=to-from,normal=new Vector2(-axis.y,axis.x).normalized;
        Plasma(from-normal*width,from+normal*width,to+normal*width,to-normal*width,Alpha(c,alpha),2,time,1);
        const int steps=96;
        for(int strand=0;strand<Mathf.Clamp(Config.spiralStrands,1,8);strand++)
        {
            Vector2 last=from;
            for(int i=1;i<=steps;i++)
            {
                float u=i/(float)steps;
                float angle=u*32-time*Config.spiralSpeed+strand*Tau/Config.spiralStrands;
                Vector2 p=Vector2.Lerp(from,to,u)+normal*Mathf.Sin(angle)*width*.85f*Mathf.Sin(u*Mathf.PI);
                float a=alpha*(.4f+.35f*Mathf.Cos(angle));
                Line(last,p,Config.lightningWidth*4,Alpha(c,a*.3f));
                Line(last,p,Config.lightningWidth*1.5f,Alpha(Config.coreColor,a));
                last=p;
            }
        }
        for(int i=0;i<Mathf.Clamp(Config.lightningCount,1,6);i++)
        {
            float u=Mathf.Repeat(time*.6f+i*.19f,.8f);
            Lightning(Vector2.Lerp(from,to,u),Vector2.Lerp(from,to,Mathf.Min(1,u+.22f))+normal*width*(i%2==0?1:-1),c,alpha*.8f,i);
        }
    }
}
