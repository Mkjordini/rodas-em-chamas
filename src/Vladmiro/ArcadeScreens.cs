using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

public sealed partial class ArcadeGame
{
    private bool bossIntroduction;
    private int synergyPage;
    private static readonly Rectangle GarageBack = new(747, 43, 141, 32);
    private static readonly Rectangle SynergyToggle = new(70, 459, 208, 32);
    private static readonly Rectangle TrainingButton = new(286, 459, 168, 32);
    private static readonly Rectangle TimeTrialButton = new(462, 459, 256, 32);
    private static readonly Rectangle GarageAction = new(607, 419, 259, 34);
    private static readonly Rectangle DialogueAction = new(292, 344, 489, 39);
    private static readonly string[][] BossDialogue =
    [
        ["Nenhuma entrega atrasa na minha pista,", "Vladmiro! Prepare-se para comer poeira!"],
        ["CLANK! Minhas serras vao triturar", "suas rodas ate virarem sucata!"],
        ["Voce nao pode derrapar contra o que", "nao consegue tocar..."],
        ["A Cadeira Lendaria pertence ao trono!", "Mostre do que voce e capaz!"]
    ];

    private static Rectangle ChairCard(int i) => new(70 + i % 3 * 164, 113 + i / 3 * 112, 153, 105);
    private static Rectangle RewardCard(int i) => new(38 + i * 300, 180, 284, 200);

    private float DashDuration => 1.5f * MathF.Pow(.9f, UpgradeRank(LevelUpgrade.DashRecharge)) * (model == 1 ? .75f : 1) * (HasPart("Nitro Duplo") ? .8f : 1);

    private void UpdateGarage(KeyboardState keyboard, GamePadState pad, bool clicked)
    {
        if (synergyPage == 1)
        {
            if (Press(keyboard, Keys.Escape) || Press(keyboard, Keys.Tab) || clicked) synergyPage = 0;
            return;
        }
        bool PadPressed(Buttons button) => pad.IsButtonDown(button) && previousPad.IsButtonUp(button);
        if (Press(keyboard, Keys.Tab) || (clicked && SynergyToggle.Contains(Mouse.GetState().Position)))
        {
            synergyPage = 1;
            return;
        }
        if (Press(keyboard, Keys.T) || (clicked && TrainingButton.Contains(Mouse.GetState().Position)))
        {
            if (progress.Unlocked.Contains(model)) StartTraining();
            return;
        }
        if (Press(keyboard, Keys.C) || (clicked && TimeTrialButton.Contains(Mouse.GetState().Position)))
        {
            if (progress.Unlocked.Contains(model)) StartTimeTrial();
            return;
        }
        if (Press(keyboard, Keys.Right) || PadPressed(Buttons.DPadRight)) model = (model + 1) % names.Length;
        if (Press(keyboard, Keys.Left) || PadPressed(Buttons.DPadLeft)) model = (model + names.Length - 1) % names.Length;
        if (Press(keyboard, Keys.Up) || PadPressed(Buttons.DPadUp)) model = (model + names.Length - 3) % names.Length;
        if (Press(keyboard, Keys.Down) || PadPressed(Buttons.DPadDown)) model = (model + 3) % names.Length;
        if (Press(keyboard, Keys.U) || PadPressed(Buttons.Y)) progress.Unlock(model);
        var mouse = Mouse.GetState().Position;
        if (clicked)
        {
            if (GarageBack.Contains(mouse))
            {
                menuPage = MenuPage.Main;
                menuSelection = 0;
                return;
            }
            for (int i = 0; i < names.Length; i++)
                if (ChairCard(i).Contains(mouse)) model = i;
        }

        if (!Press(keyboard, Keys.Enter) && !PadPressed(Buttons.A) && !(clicked && GarageAction.Contains(mouse))) return;
        if (progress.Unlocked.Contains(model)) StartRun();
        else progress.Unlock(model);
    }

    private void DrawGarage()
    {
        Box(55, 29, 850, 471, Metal);
        Box(58, 32, 844, 465, new Color(34, 37, 45));
        Text(won ? "GARAGEM / VITORIA!" : "GARAGEM", 73, 48, Gold);
        Text($"Engrenagens {progress.GoldenGears}", 323, 48, Gold);
        var mouse = Mouse.GetState().Position;
        DrawMenuButton(GarageBack, "VOLTAR", GarageBack.Contains(mouse), false, false);
        for (int i = 0; i < names.Length; i++)
        {
            var panel = ChairCard(i);
            bool unlocked = progress.Unlocked.Contains(i);
            Color tint = ChairTints[i];
            Box(panel.X, panel.Y, panel.Width, panel.Height, i == model ? Gold : Metal);
            Box(panel.X + 2, panel.Y + 2, panel.Width - 4, panel.Height - 4, new Color(44, 48, 58));
            DrawChairPreview(i, new Vector2(panel.Center.X, panel.Y + 50), 62, unlocked ? Color.White : Color.Gray);
            string label = names[i];
            Text(label, panel.Center.X - label.Length * 11 / 2, panel.Y + 66);
            string status = unlocked ? (i == model ? "Selecionada" : "Disponivel") : $"{i * 3} engrenagens";
            Text(status, panel.Center.X - status.Length * 11 / 2, panel.Y + 84, unlocked ? tint : Gold);
        }

        Box(578, 113, 307, 354, new Color(23, 26, 32));
        Text(names[model].ToUpperInvariant(), 602, 125, Gold);
        bool selectedUnlocked = progress.Unlocked.Contains(model);
        DrawChairPreview(model, new Vector2(730, 218), 116, selectedUnlocked ? Color.White : Color.Gray);
        Text($"Velocidade {speeds[model]:0}", 602, 245);
        Bar(602, 266, 247, speeds[model] / speeds.Max(), Flame);
        Text($"Aceleracao {acceleration[model]:0}", 602, 281);
        Bar(602, 302, 247, acceleration[model] / acceleration.Max(), Color.SkyBlue);
        Text($"Integridade {integrity[model]:0}", 602, 317);
        Bar(602, 338, 247, integrity[model] / integrity.Max(), Color.MediumSeaGreen);

        string[][] descriptions =
        [
            ["Equilibrada nas curvas."],
            ["Curvas e impulso rapidos", "no drift."],
            ["Impulso com alcance maior."],
            ["Colisoes em velocidade", "destroem rivais."],
            ["Derrapagem deixa", "rastro de fogo no chao."],
            ["Ignora o efeito do oleo."],
            ["Velocidade maxima", "em tudo."]
        ];
        for (int i = 0; i < descriptions[model].Length; i++)
            Text(descriptions[model][i], 602, 353 + i * 20, MutedText);
        if (!selectedUnlocked)
        {
            string cost = progress.GoldenGears >= model * 3
                ? $"Custo: {model * 3} engrenagens"
                : $"Insuficiente: {model * 3 - progress.GoldenGears} faltam";
            Text(cost, 602, 396, Gold);
        }
        DrawMenuButton(GarageAction, selectedUnlocked ? "INICIAR" : "DESBLOQUEAR", GarageAction.Contains(mouse), true, false);
        DrawMenuButton(SynergyToggle, "SINERGIAS [TAB]", SynergyToggle.Contains(mouse), false, false);
        DrawMenuButton(TrainingButton, "TREINO [T]", TrainingButton.Contains(mouse), false, false);
        DrawMenuButton(TimeTrialButton, "CONTRA RELOGIO [C]", TimeTrialButton.Contains(mouse), false, false);
        foreach (var (id, label, monogram) in new[]
            { ("combo5", "Combo x5", "x5"), ("semtomardano", "Intocavel", "NT"), ("elite", "Elite", "EL") })
        {
            bool done = progress.CompletedChallenges.Contains(id);
            var emblem = new Rectangle(70 + Array.IndexOf(
                new[] { "combo5", "semtomardano", "elite" }, id) * 58, 394, 50, 30);
            Box(emblem.X, emblem.Y, emblem.Width, emblem.Height, done ? Gold : Metal);
            Box(emblem.X + 2, emblem.Y + 2, emblem.Width - 4, emblem.Height - 4, done ? new Color(120, 80, 0) : new Color(44, 48, 58));
            Text(monogram, emblem.X + emblem.Width / 2 - 11, emblem.Y + 6, done ? Color.White : MutedText);
        }
        Text($"Desafios: {progress.CompletedChallenges.Count}/3", 262, 400, MutedText);
        Text("SETAS / CLIQUE  SELECIONAR", 70, 84, MutedText);
        if (synergyPage == 1) DrawSynergyLog();
    }

    private void DrawSynergyLog()
    {
        Box(90, 70, 780, 400, Metal);
        Box(93, 73, 774, 394, new Color(34, 37, 45));
        Text("REGISTRO DE SINERGIAS", 350, 92, Gold);
        int found = Catalog.SynergyCatalog.Count(s => progress.DiscoveredSynergies.Contains(s.Name));
        Text($"{found}/6 descobertas", 380, 122, MutedText);
        int y = 152;
        foreach (var s in Catalog.SynergyCatalog)
        {
            bool known = progress.DiscoveredSynergies.Contains(s.Name);
            string title = known ? s.Name.ToUpperInvariant() : "??????";
            string how = known
                ? $"Cadeira {names[s.Model]} + {s.Part}: {Catalog.SynergyDescription(s.Name)}"
                : $"Dica: cadeira {names[s.Model]} + uma peca";
            Color color = known ? Color.Turquoise : MutedText;
            Text(title, 130, y, color);
            Text(how, 130, y + 22, known ? Color.White : MutedText);
            y += 52;
        }
        Text("Clique / TAB / ESC para voltar", 350, 448, Gold);
    }

    private void DrawBossIntroduction()
    {
        Box(0, 64, 960, 476, new Color(10, 12, 17, 225));
        Box(140, 153, 680, 254, Metal);
        Box(143, 156, 674, 248, new Color(34, 37, 45));
        Box(164, 184, 107, 130, Asphalt);
        DrawStageBoss(new Vector2(217, 268), 105, false);
        Text($"{stage}/4  {Catalog.Tracks[stage - 1]}", 296, 178, Flame);
        Text(Catalog.Bosses[stage - 1].ToUpperInvariant(), 296, 205, Gold);
        Text(BossDialogue[stage - 1][0], 296, 246);
        Text(BossDialogue[stage - 1][1], 296, 273);
        DrawMenuButton(DialogueAction, "ACEITAR DESAFIO [ENTER / A]",
            DialogueAction.Contains(Mouse.GetState().Position), true, false);
    }
}
