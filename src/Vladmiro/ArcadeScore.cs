using Microsoft.Xna.Framework;

namespace Vladmiro;

public sealed partial class ArcadeGame
{
    private const float ComboWindow = 3;
    private float stageTime, comboTime, driftTime;
    private int runPoints, multiplier;
    private bool newStageRecord;

    private float runTimeTotal;
    private int maxCombo, gearsEarnedRun;
    private bool endedRunFlag;

    private void AddPoints(int points)
    {
        multiplier = comboTime > 0 ? Math.Min(multiplier + 1, 5) : 1;
        maxCombo = Math.Max(maxCombo, multiplier);
        if (multiplier >= 5 && !combo5Done)
        {
            combo5Done = true;
            if (progress.CompleteChallenge("combo5"))
                Announce("DESAFIO CONCLUIDO", "Combo x5 mantido");
        }
        comboTime = ComboWindow;
        runPoints += points * multiplier;
    }

    private void UpdateScore(float dt, bool drift)
    {
        stageTime += dt;
        runTimeTotal += dt;
        comboTime = Math.Max(0, comboTime - dt);
        bool carving = drift && velocity.LengthSquared() > 10000 &&
            Vector2.Dot(Vector2.Normalize(velocity), facing) < .96f;
        if (!carving)
        {
            driftTime = 0;
            return;
        }
        driftTime += dt;
        if (driftTime < .65f) return;
        driftTime -= .65f;
        AddPoints(25);
    }

    private void SaveRunScore()
    {
        if (runPoints <= progress.BestScore) return;
        progress.BestScore = runPoints;
        progress.Save();
    }

    private void FinishArena()
    {
        if (runMode == RunMode.Training)
        {
            garage = true;
            return;
        }
        if (runMode == RunMode.TimeTrial)
        {
            won = true;
            if (!ttRecorded)
            {
                ttRecorded = true;
                bool record = progress.RecordTimeTrial(timeTrialStage, stageTime);
                if (record) Announce("NOVO RECORDE!", "Contra o Relogio");
            }
            endedRunFlag = true;
            return;
        }
        newStageRecord = progress.RecordStage(stage, stageTime);
        SaveRunScore();
        offers = RewardOffers();
        reward = true;
    }

    private void DrawScore()
    {
        Box(0, 512, 960, 28, new Color(18, 25, 39, 245));
        Text($"PONTOS {runPoints}   RECORDE {progress.BestScore}", 15, 516, Gold);
        if (comboTime > 0 && !reward && routeChoices.Length == 0)
        {
            Text($"COMBO x{multiplier}", 453, 516, Flame);
            Bar(566, 526, 91, comboTime / ComboWindow, Flame);
        }
        // Zonas: pontos/recorde x<=450 | combo 453..657 | direita 665..945.
        // [R]/MELHOR dividem a zona direita com o cronometro, sem tocar o combo.
        if (runMode == RunMode.Training)
        {
            string clock = $"TEMPO {stageTime:0.0}s";
            Text(clock, 734, 516, Color.Turquoise);
            Text("[R] REINICIAR", 665, 516, Color.Turquoise);
        }
        else if (runMode == RunMode.TimeTrial)
        {
            string clock = $"TEMPO {stageTime:0.00}s";
            Text(clock, 734, 516, Color.Turquoise);
            if (progress.TimeTrialBestSeconds.TryGetValue(timeTrialStage, out float tt))
                Text($"MELHOR {tt:0.00}s", 665, 516, Color.SkyBlue);
        }
        else if (progress.BestStageSeconds.TryGetValue(stage, out float best))
            Text($"MELHOR {best:0.00}s", 734, 516, Color.SkyBlue);
    }
}
