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
        for(int i=0;i<5;i++) parts.Add(new Vector2(rng.Next(240,900),rng.Next(40,500)));
    }
    private bool Press(KeyboardState k, Keys key) => k.IsKeyDown(key) && previous.IsKeyUp(key);
    protected override void Update(GameTime time)
    {
        var k = Keyboard.GetState();
        float dt = Math.Min((float)time.ElapsedGameTime.TotalSeconds,0.05f);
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
            var next=Vector2.Clamp(position+velocity*dt,new Vector2(15,15),new Vector2(945,525));
            if(!obstacles.Any(o=>o.Contains((int)next.X,(int)next.Y))) position=next; else velocity=Vector2.Zero;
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
    private void Rect(Vector2 p,int size,Color color)=>batch.Draw(pixel,new Rectangle((int)p.X-size/2,(int)p.Y-size/2,size,size),color);
    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(20,22,30));
        batch.Begin();
        if(!garage)
        {
            foreach(var o in obstacles) batch.Draw(pixel,o,Color.DarkSlateGray);
            if(bossActive) Rect(boss,48,Color.MediumPurple);
            foreach(var p in parts) Rect(p,12,Color.Gold);
            foreach(var p in rivals) Rect(p,20,Color.OrangeRed);
            Rect(position,24,dashTime>0?Color.White:Color.Cyan);
            batch.Draw(pixel,new Rectangle(12,12,(int)(200*Math.Clamp(shield/integrity[model],0,1)),8),Color.LimeGreen);
        }
        else Rect(new Vector2(480,270),80,Color.Cyan);
        batch.End();
        base.Draw(time);
    }
}
