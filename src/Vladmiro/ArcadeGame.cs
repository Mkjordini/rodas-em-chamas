using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

public sealed class ArcadeGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private Texture2D pixel = null!;
    private readonly Random rng = new();
    private readonly List<Vector2> rivals = new();
    private readonly List<Vector2> parts = new();
    private Vector2 position, velocity, facing = Vector2.UnitX;
    private KeyboardState previous;
    private int stage = 1, score, model;
    private float dashCooldown, dashTime, shield = 100, grace;
    private bool garage = true, reward, won;
    private float bonus;
    private readonly Progression progress = Progression.Load();
    private readonly Dictionary<string,Part> equipped = new();
    private Part[] offers = Array.Empty<Part>();
    private readonly List<Rectangle> obstacles = new();
    private float bossClock;
    private Vector2 boss;
    private int bossPhase;
    private bool bossActive;
    private readonly string[] names = {"Comum","Esportiva","Eletrica","Blindada","Infernal","Gravitacional","Lendaria"};
    private readonly float[] speeds = {320,450,350,240,380,330,500};
    private readonly float[] acceleration = {900,1200,950,650,1000,850,1300};
    private readonly float[] integrity = {100,80,100,180,90,110,150};
    public ArcadeGame()
    {
        graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 960, PreferredBackBufferHeight = 540 };
        IsMouseVisible = true;
    }
    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        pixel = new Texture2D(GraphicsDevice,1,1);
        pixel.SetData(new[]{Color.White});
        LoadActors();
        LoadOriginalAtlas();
    }
    private Texture2D[] actors = null!;
    private float animationClock;
    private void LoadActors()
    {
        // Procedural pixel-art fallback; no external content dependency.
        actors = new Texture2D[18];
        for (int n=0;n<actors.Length;n++)
        {
            var data = new Color[32*32];
            Color accent = n < 14 ? new[]{Color.Red,Color.Cyan,Color.Blue,Color.Gray,Color.Orange,Color.Purple,Color.Gold}[n/2] : new[]{Color.Green,Color.Orange,Color.MediumPurple,Color.Goldenrod}[n-14];
            void Put(int x,int y,Color c) { if(x>=0 && x<32 && y>=0 && y<32) data[y*32+x]=c; }
            void Fill(int x,int y,int w,int h,Color c) { for(int j=y;j<y+h;j++) for(int i=x;i<x+w;i++) Put(i,j,c); }
            void Wheel(int x,int y,int radius)
            {
                for(int j=-radius;j<=radius;j++) for(int i=-radius;i<=radius;i++)
                {
                    int d=i*i+j*j;
                    if(d<=radius*radius) Put(x+i,y+j,d>=(radius-2)*(radius-2)?Color.Black:Color.DarkSlateGray);
                    if(d<=(radius-3)*(radius-3) && (i==0 || j==0 || i==j || i==-j)) Put(x+i,y+j,accent);
                }
            }
            bool chair=n<14;
            Wheel(9,24,7); Wheel(25,25,chair?4:6);
            Fill(8,19,17,3,accent); Fill(20,16,3,9,Color.DarkSlateGray);
            Fill(12,10,9,9,accent); Fill(15,4,8,7,new Color(225,170,110));
            Fill(13,2,11,4,chair?Color.Black:accent); Fill(21,7,2,2,Color.Black);
            Fill(18,13+(chair?n%2:0),8,3,new Color(225,170,110)); Fill(24,15,4,2,Color.Black);
            Fill(13,18,10,4,Color.DarkSlateGray); Fill(21,20,4,4,Color.DarkSlateGray);
            if(chair) { Fill(7,10,3,11,accent); Fill(23,26,6,2,accent); }
            else { Fill(12,23+(n%2),6,2,Color.Gray); }
            if(n>=14) { Fill(10,9,4,10,accent); Fill(14,1,10,2,Color.Gold); }
            actors[n]=new Texture2D(GraphicsDevice,32,32);
            actors[n].SetData(data);
        }
    }
    private Texture2D? atlas;
    private Rectangle[] playerFrames = Array.Empty<Rectangle>();
    private Rectangle[] rivalFrames = Array.Empty<Rectangle>();
    private Rectangle[] bossFrames = Array.Empty<Rectangle>();
    private Rectangle[] chairFrames = Array.Empty<Rectangle>();
    private void LoadOriginalAtlas()
    {
        string path=Path.Combine(AppContext.BaseDirectory,"Assets","rodas_em_chamas_atlas_de_sprites.png");
        if(!File.Exists(path)) return;
        try
        {
            using var stream=File.OpenRead(path);
            atlas=Texture2D.FromStream(GraphicsDevice,stream);
            if(atlas.Width!=1536 || atlas.Height!=1024) { atlas.Dispose(); atlas=null; return; }
            Rectangle[] Row(int y,int h,int[] edges) => Enumerable.Range(0,edges.Length-1).Select(i=>new Rectangle(edges[i],y,edges[i+1]-edges[i],h)).ToArray();
            playerFrames=Row(0,192,new[]{0,180,370,550,735,935,1130,1340,1536});
            rivalFrames=Row(192,176,new[]{0,164,340,510,685,850,1020,1190,1360,1536})
                .Concat(Row(368,170,new[]{0,164,340,510,685,850,1020,1190,1360,1536})).ToArray();
            bossFrames=Row(538,284,new[]{0,310,605,960,1270,1536});
            chairFrames=Row(822,202,new[]{0,215,440,650,880,1090,1310,1536});
        }
        catch(Exception ex) when(ex is IOException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
        { atlas?.Dispose(); atlas=null; Console.Error.WriteLine(ex.Message); }
    }
    private void AtlasActor(Rectangle source,Vector2 p,int size,bool flip=false,Color? tint=null)
    {
        float scale=(float)size/Math.Max(source.Width,source.Height);
        batch.Draw(atlas!,p,source,tint??Color.White,0,new Vector2(source.Width/2f,source.Height/2f),scale,flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    private void Actor(int index,Vector2 p,int size,bool flip=false,Color? tint=null)
    {
        if(atlas!=null)
        {
            if(garage) { int[] order={0,1,6,4,2,3,5}; AtlasActor(chairFrames[order[model]],p,size); }
            else if(index<14) { int frame=velocity.LengthSquared()>100?1+(int)(animationClock*10)%7:0; AtlasActor(playerFrames[frame],p,size,flip); }
            else if(size>=70) { int[] order={0,3,4,2}; AtlasActor(bossFrames[order[stage-1]],p,size,flip); }
            else { int group=(index-14+stage-1)%6; AtlasActor(rivalFrames[group*3+(int)(animationClock*9)%3],p,size,flip); }
            return;
        }
        batch.Draw(actors[index],new Rectangle((int)p.X-size/2,(int)p.Y-size/2,size,size),null,tint??Color.White,0,Vector2.Zero,flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    private void Arena()
    {
        position = new Vector2(480,270);
        velocity = Vector2.Zero;
        dashTime = dashCooldown = 0;
        grace = 1;
        bossClock=0; bossPhase=1; bossActive=true; boss=new Vector2(850,270);
        obstacles.Clear();
        for(int i=0;i<5;i++) obstacles.Add(new Rectangle(rng.Next(260,700),rng.Next(40,180)+(i%2)*320,32,32));
        rivals.Clear(); parts.Clear();
        for(int i=0;i<4+stage*2;i++) rivals.Add(new Vector2(rng.Next(40,200),rng.Next(40,500)));
        for(int i=0;i<5;i++)
        {
            for(int attempt=0;attempt<100;attempt++)
            {
                var candidate=new Vector2(rng.Next(240,900),rng.Next(40,500));
                if(Blocked(candidate,24) || parts.Any(p=>Vector2.Distance(p,candidate)<40)) continue;
                parts.Add(candidate); break;
            }
        }
    }
    private bool Blocked(Vector2 p,int radius)
    {
        var bounds=new Rectangle((int)p.X-radius,(int)p.Y-radius,radius*2,radius*2);
        return obstacles.Any(o=>o.Intersects(bounds));
    }
    private bool Press(KeyboardState k, Keys key) => k.IsKeyDown(key) && previous.IsKeyUp(key);
    protected override void Update(GameTime time)
    {
        var k = Keyboard.GetState();
        float dt = Math.Min((float)time.ElapsedGameTime.TotalSeconds,0.05f);
        animationClock+=dt;
        if(k.IsKeyDown(Keys.Escape)) Exit();
        if(garage)
        {
            if(Press(k,Keys.Right)) model=(model+1)%names.Length;
            if(Press(k,Keys.Left)) model=(model+names.Length-1)%names.Length;
            if(Press(k,Keys.U)) progress.Unlock(model);
            if(Press(k,Keys.Enter) && progress.Unlocked.Contains(model))
            {
                garage=false; won=false; equipped.Clear(); progress.Runs++; progress.Save(); stage=1; score=0; bonus=0; shield=integrity[model]; Arena();
            }
        }
        else if(reward)
        {
            int choice=Press(k,Keys.D1)?1:Press(k,Keys.D2)?2:Press(k,Keys.D3)?3:0;
            if(choice!=0)
            {
                var part=offers[choice-1]; equipped[part.Slot]=part;
                bonus=equipped.Values.Sum(p=>p.Speed);
                shield=Math.Min(integrity[model],shield+part.Repair);
                progress.GoldenGears+=3; progress.Save();
                reward=false;
                if(stage==4){won=true;garage=true;progress.Victories++;progress.Save();} else {stage++;Arena();}
            }
        }
        else
        {
            Vector2 input = new((k.IsKeyDown(Keys.D)?1:0)-(k.IsKeyDown(Keys.A)?1:0),(k.IsKeyDown(Keys.S)?1:0)-(k.IsKeyDown(Keys.W)?1:0));
            if(input!=Vector2.Zero){input.Normalize();facing=input;}
            bool drift=k.IsKeyDown(Keys.LeftShift);
            dashCooldown=Math.Max(0,dashCooldown-dt);
            dashTime=Math.Max(0,dashTime-dt);
            grace=Math.Max(0,grace-dt);
            if(Press(k,Keys.Space)&&dashCooldown<=0){dashTime=.18f;dashCooldown=1.5f;}
            if(dashTime>0) velocity=facing*650;
            else
            {
                velocity+=input*acceleration[model]*dt;
                velocity*=MathF.Exp(-(drift?1.4f:4f)*dt);
                float max=speeds[model]+bonus;
                if(velocity.Length()>max) velocity=Vector2.Normalize(velocity)*max;
            }
            int steps=Math.Max(1,(int)Math.Ceiling(velocity.Length()*dt/4));
            for(int step=0;step<steps;step++)
            {
                var next=Vector2.Clamp(position+velocity*dt/steps,new Vector2(15,15),new Vector2(945,525));
                if(Blocked(next,12)){velocity=Vector2.Zero;break;}
                position=next;
            }
            var synergy=Catalog.Synergy(model,equipped.Values);
            if(drift && synergy=="Curto-Circuito") grace=Math.Max(grace,.1f);
            if(drift && synergy=="Rastro de Asfalto") velocity*=1.005f;
            if(Press(k,Keys.Q) && synergy=="Buraco Negro Portatil") grace=2;
            bossClock+=dt;
            bossPhase=1+Math.Min(stage==4?2:1,(int)(bossClock/8));
            boss=new Vector2(480+300*MathF.Cos(bossClock*(.4f+.2f*bossPhase)),270+170*MathF.Sin(bossClock*.7f));
            if(bossActive && Vector2.Distance(position,boss)<35 && grace<=0 && dashTime<=0){shield-=10;grace=1;}
            if(parts.Count==0 && bossClock>=12) bossActive=false;
            for(int i=parts.Count-1;i>=0;i--)
                if(Vector2.Distance(position,parts[i])<22){parts.RemoveAt(i);score++;}
            for(int i=0;i<rivals.Count;i++)
            {
                Vector2 delta=position-rivals[i];
                if(delta.Length()>24) rivals[i]+=Vector2.Normalize(delta)*(45+stage*15)*dt;
                else if(grace<=0 && dashTime<=0){shield-=10;grace=1;}
            }
            if(shield<=0){garage=true;won=false;}
            else if(parts.Count==0 && !bossActive){offers=Catalog.Parts.OrderBy(_=>rng.Next()).Take(3).ToArray();reward=true;}
        }
        Window.Title=garage ? (won?"Vitoria! ":"")+"Garagem | "+names[model]+(progress.Unlocked.Contains(model)?"":" (bloqueada: U para liberar)")+$" | Engrenagens {progress.GoldenGears} | Enter: iniciar" : reward ? "Escolha: "+string.Join(" | ",offers.Select((p,i)=>$"{i+1} {p.Name}")) : $"Roda em Chamas | {Catalog.Biomes[stage-1]} | {Catalog.Bosses[stage-1]} F{bossPhase} | Integridade {shield:0} | Parafusos {score} | WASD / Shift / Espaco";
        previous=k;
        base.Update(time);
    }
    protected override void UnloadContent()
    {
        atlas?.Dispose();
        foreach(var actor in actors) actor.Dispose();
        pixel.Dispose();
        batch.Dispose();
        base.UnloadContent();
    }
    private void Rect(Vector2 p,int size,Color color)=>batch.Draw(pixel,new Rectangle((int)p.X-size/2,(int)p.Y-size/2,size,size),color);
    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(20,22,30));
        batch.Begin(samplerState:SamplerState.PointClamp);
        if(!garage)
        {
            foreach(var o in obstacles) batch.Draw(pixel,o,Color.DarkSlateGray);
            if(bossActive) Actor(13+stage,boss,72,position.X<boss.X);
            foreach(var p in parts) Rect(p,12,Color.Gold);
            for(int i=0;i<rivals.Count;i++) Actor(14+i%3,rivals[i],36,position.X<rivals[i].X);
            Actor(model*2+(velocity.LengthSquared()>100 ? (int)(animationClock*10)%2 : 0),position,44,facing.X<0);
            batch.Draw(pixel,new Rectangle(12,12,(int)(200*Math.Clamp(shield/integrity[model],0,1)),8),Color.LimeGreen);
        }
        else Actor(model*2,new Vector2(480,270),112);
        batch.End();
        base.Draw(time);
    }
}
