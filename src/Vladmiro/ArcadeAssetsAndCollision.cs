using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Vladmiro;

public sealed partial class ArcadeGame
{
    private const int CollectibleCount = 5;
    private Texture2D? originalAtlas;
    private Rectangle[] atlasPlayer = [], atlasRivals = [], atlasBosses = [], atlasChairs = [];
    private static readonly int[] BossOrder = [0, 3, 4, 2];
    private static readonly int[] ChairOrder = [0, 1, 6, 4, 2, 3, 5];

    private void SpawnCollectibles()
    {
        bool CanPlace(Vector2 position) => parts.All(part => Vector2.DistanceSquared(part, position) >= 40 * 40);

        for (int attempt = 0; attempt < 100 && parts.Count < CollectibleCount; attempt++)
        {
            var candidate = new Vector2(rng.Next(240, 900), rng.Next(100, 500));
            if (CanPlace(candidate)) parts.Add(candidate);
        }

        for (int y = 110; y <= 490 && parts.Count < CollectibleCount; y += 45)
        for (int x = 245; x <= 895 && parts.Count < CollectibleCount; x += 45)
        {
            var candidate = new Vector2(x, y);
            if (CanPlace(candidate)) parts.Add(candidate);
        }
    }

    private void MoveChair(float dt)
    {
        var step = velocity * dt;
        int steps = Math.Max(1, (int)MathF.Ceiling(step.Length() / 4));
        step /= steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 target = position + step;
            Vector2 clamped = Vector2.Clamp(target, new Vector2(15, 79), new Vector2(945, 512));
            if (target != clamped)
            {
                WallImpact();
                SlideAlongWalls(clamped);
                if (position == clamped) continue;
                target = clamped;
            }

            position = target;
        }
    }

    // Remove a componente da velocidade que aponta para dentro da parede e
    // preserva o deslizamento ao longo dela (bordas da arena).
    private void SlideAlongWalls(Vector2 clamped)
    {
        float px = Math.Clamp(position.X, 15, 945);
        float py = Math.Clamp(position.Y, 79, 512);
        if (clamped.X <= 15 && position.X <= 16) velocity.X = Math.Max(0, velocity.X);
        if (clamped.X >= 945 && position.X >= 944) velocity.X = Math.Min(0, velocity.X);
        if (clamped.Y <= 79 && position.Y <= 80) velocity.Y = Math.Max(0, velocity.Y);
        if (clamped.Y >= 512 && position.Y >= 511) velocity.Y = Math.Min(0, velocity.Y);
        _ = px; _ = py;
    }

    private void LoadOriginalAtlas()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "rodas_em_chamas_atlas_de_sprites.png");
        if (!File.Exists(path)) return;
        try
        {
            using var stream = File.OpenRead(path);
            var texture = Texture2D.FromStream(GraphicsDevice, stream);
            if (texture.Width != 1536 || texture.Height != 1024)
            {
                texture.Dispose();
                Console.Error.WriteLine("Atlas ignorado: dimensoes esperadas 1536x1024.");
                return;
            }
            originalAtlas = texture;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            Console.Error.WriteLine($"Atlas ignorado: {ex.Message}");
            return;
        }

        static Rectangle[] Row(int y, int height, params int[] edges) =>
            Enumerable.Range(0, edges.Length - 1)
                .Select(i => new Rectangle(edges[i], y, edges[i + 1] - edges[i], height)).ToArray();

        atlasPlayer = Row(0, 192, 0, 180, 370, 550, 735, 935, 1130, 1340, 1536);
        int[] rivalEdges = [0, 164, 340, 510, 685, 850, 1020, 1190, 1360, 1536];
        atlasRivals = [.. Row(192, 176, rivalEdges), .. Row(368, 170, rivalEdges)];
        atlasBosses = Row(538, 284, 0, 310, 605, 960, 1270, 1536);
        atlasChairs = Row(822, 202, 0, 215, 440, 650, 880, 1090, 1310, 1536);
    }

    private void DrawFromAtlas(Rectangle source, Vector2 position, int size, bool facingRight, Color tint)
    {
        float scale = (float)size / Math.Max(source.Width, source.Height);
        batch.Draw(originalAtlas!, position, source, tint, 0,
            new Vector2(source.Width / 2f, source.Height * .75f), scale,
            facingRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    private void DrawChairPreview(int chair, Vector2 position, int size, Color tint)
    {
        if (originalAtlas is null) DrawCharacter(heroSprites[chair], position, size, false, tint);
        else DrawFromAtlas(atlasChairs[ChairOrder[chair]], position, size, false, tint == Color.Gray ? tint : Color.White);
    }

    private void DrawStageBoss(Vector2 position, int size, bool facingRight, bool moving = false)
    {
        Color bossTint = bossStunned ? Color.LawnGreen : bossActive && attackStep == 1 ? new Color(255, 150, 120) : Color.White;
        if (originalAtlas is null)
            DrawCharacter(uniqueBosses[stage - 1], position, size, facingRight, bossTint, bossRoll, moving);
        else
            DrawFromAtlas(atlasBosses[BossOrder[stage - 1]], position, size, facingRight, Color.White);
    }

    private void DrawArenaHero(Color tint)
    {
        if (originalAtlas is null)
            DrawCharacter(heroSprites[model], position, 55, heroFacingRight, tint, heroRoll, heroRolling);
        else
        {
            int frame = heroRolling ? 1 + (int)(heroRoll * 7) % 7 : 0;
            DrawFromAtlas(atlasPlayer[frame], position, 55, heroFacingRight, tint);
        }
    }

    private void DrawArenaRival(int index, Vector2 rival, float roll, bool moving)
    {
        bool facingRight = position.X > rival.X;
        if (originalAtlas is null)
        {
            int kindIndex = index < rivalKinds.Length ? (int)rivalKinds[index] : (stage - 1) % rivalSprites.Length;
            DrawCharacter(rivalSprites[kindIndex % rivalSprites.Length], rival, 43, facingRight, Color.White, roll, moving);
        }
        else
        {
            const int framesPerGroup = 3;
            int kindGroup = index < rivalKinds.Length ? (int)rivalKinds[index] : 0;
            int group = kindGroup < atlasRivals.Length / framesPerGroup
                ? kindGroup
                : (index + stage - 1) % (atlasRivals.Length / framesPerGroup);
            int frame = moving ? (int)(roll * framesPerGroup) % framesPerGroup : 0;
            DrawFromAtlas(atlasRivals[group * framesPerGroup + frame], rival, 43, facingRight, Color.White);
        }
    }
}
