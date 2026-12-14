using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

public sealed partial class ArcadeGame
{
    private enum MenuPage { Closed, Main, Pause, Controls }

    private static readonly Color Asphalt = new(24, 26, 31);
    private static readonly Color Metal = new(74, 80, 96);
    private static readonly Color Flame = new(255, 94, 26);
    private static readonly Color Gold = new(255, 184, 0);
    private static readonly Color MutedText = new(152, 159, 175);
    private static readonly Rectangle ControlsBack = new(240, 434, 480, 37);
    private static readonly Rectangle[] RebindRows =
    [
        new(230, 166, 230, 31), new(230, 201, 230, 31), new(460, 166, 230, 31),
        new(460, 201, 230, 31), new(230, 236, 230, 31), new(460, 236, 230, 31)
    ];
    private static readonly Rectangle[] ToggleRows =
    [
        new(230, 304, 230, 31), new(460, 304, 230, 31), new(230, 339, 230, 31)
    ];

    private MenuPage menuPage = MenuPage.Main;
    private MenuPage returnFromControls;
    private int menuSelection;
    private MouseState previousMouse;
    private float menuClock;

    private int MenuCount => menuPage == MenuPage.Pause ? 5 : 6;
    private static Rectangle MenuRow(int row) => new(240, 216 + row * 42, 480, 34);

    private bool UpdateMenu(KeyboardState keyboard, GamePadState pad)
    {
        bool PadPressed(Buttons button) => pad.IsButtonDown(button) && previousPad.IsButtonUp(button);
        bool back = Press(keyboard, Keys.Escape) || PadPressed(Buttons.B);
        bool pause = Press(keyboard, Keys.Escape) || PadPressed(Buttons.Start);
        var mouse = Mouse.GetState();
        bool click = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released;
        bool moved = mouse.Position != previousMouse.Position;
        previousMouse = mouse;

        if (menuPage == MenuPage.Closed)
        {
            if (!pause && !(garage && back)) return false;
            menuPage = garage ? MenuPage.Main : MenuPage.Pause;
            menuSelection = 0;
            return true;
        }

        bool confirm = Press(keyboard, Keys.Enter) || PadPressed(Buttons.A);
        if (menuPage == MenuPage.Controls)
        {
            if (rebinding != RebindTarget.None)
            {
                var pressed = Enum.GetValues<Keys>().FirstOrDefault(kkey => keyboard.IsKeyDown(kkey) && !previous.IsKeyDown(kkey));
                if (pressed != Keys.None && pressed != Keys.Escape && pressed != Keys.Enter)
                    ApplyRebind(rebinding, pressed);
                if (pressed != Keys.None) rebinding = RebindTarget.None;
                return true;
            }
            if (back || confirm || (click && ControlsBack.Contains(mouse.Position)))
            {
                menuPage = returnFromControls;
                return true;
            }
            if (click || confirm)
            {
                for (int i = 0; i < RebindRows.Length; i++)
                    if (RebindRows[i].Contains(mouse.Position) || (confirm && menuSelection == i))
                        rebinding = (RebindTarget)(i + 1);
                for (int i = 0; i < ToggleRows.Length; i++)
                    if (ToggleRows[i].Contains(mouse.Position))
                        ToggleSetting(i);
            }
            return true;
        }

        if (menuPage == MenuPage.Pause && (pause || back))
        {
            menuPage = MenuPage.Closed;
            return true;
        }

        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        bool tab = Press(keyboard, Keys.Tab);
        if (Press(keyboard, Keys.Up) || Press(keyboard, Keys.W) || PadPressed(Buttons.DPadUp) || (tab && shift))
            menuSelection = (menuSelection + MenuCount - 1) % MenuCount;
        if (Press(keyboard, Keys.Down) || Press(keyboard, Keys.S) || PadPressed(Buttons.DPadDown) || (tab && !shift))
            menuSelection = (menuSelection + 1) % MenuCount;

        int hover = -1;
        for (int i = 0; i < MenuCount; i++)
            if (MenuRow(i).Contains(mouse.Position)) hover = i;

        if ((moved || click) && hover >= 0) menuSelection = hover;
        if (!confirm && !(click && hover >= 0)) return true;

        int action = menuPage == MenuPage.Pause && menuSelection > 0 ? menuSelection + 1 : menuSelection;
        switch (action)
        {
            case 0:
                if (menuPage == MenuPage.Main)
                {
                    if (!progress.Unlocked.Contains(model)) model = 0;
                    StartRun();
                }
                menuPage = MenuPage.Closed;
                break;
            case 1:
                menuPage = MenuPage.Closed;
                break;
            case 2:
                returnFromControls = menuPage;
                menuPage = MenuPage.Controls;
                break;
            case 3:
                ToggleSound();
                break;
            case 4:
                graphics.ToggleFullScreen();
                break;
            case 5:
                Exit();
                break;
        }
        return true;
    }

    private void ToggleSound()
    {
        settings.SfxEnabled = !settings.SfxEnabled;
        audio.Muted = !settings.SfxEnabled;
        settings.Save();
    }

    private void ApplyRebind(RebindTarget target, Keys key)
    {
        switch (target)
        {
            case RebindTarget.MoveUp: settings.MoveUp = key; break;
            case RebindTarget.MoveDown: settings.MoveDown = key; break;
            case RebindTarget.MoveLeft: settings.MoveLeft = key; break;
            case RebindTarget.MoveRight: settings.MoveRight = key; break;
            case RebindTarget.Drift: settings.Drift = key; break;
            case RebindTarget.Dash: settings.Dash = key; break;
        }
        settings.Save();
    }

    private void ToggleSetting(int index)
    {
        switch (index)
        {
            case 0:
                settings.MusicEnabled = !settings.MusicEnabled;
                audio.MusicEnabled = settings.MusicEnabled;
                break;
            case 1:
                ToggleSound();
                break;
            case 2:
                settings.ScreenShake = !settings.ScreenShake;
                if (!settings.ScreenShake) shake = 0;
                break;
        }
        settings.Save();
    }

    private void DrawMenu()
    {
        Box(0, 0, 960, 540, Asphalt);
        var grid = new Color(33, 35, 41);
        for (int x = 0; x < 960; x += 40) Box(x, 0, 1, 540, grid);
        for (int y = 0; y < 540; y += 40) Box(0, y, 960, 1, grid);
        var track = new Color(14, 15, 18) * .7f;
        for (int x = -260; x < 1000; x += 202)
        {
            var origin = new Vector2(x, 540);
            batch.Draw(pixel, origin, null, track, -.44f, Vector2.Zero, new Vector2(680, 12), 0, 0);
            batch.Draw(pixel, origin + new Vector2(15, 22), null, track, -.44f, Vector2.Zero, new Vector2(680, 12), 0, 0);
        }

        Box(191, 16, 578, 512, new Color(12, 13, 17));
        Box(197, 21, 566, 498, Metal);
        Box(201, 25, 558, 490, new Color(34, 37, 45));
        Box(219, 61, 522, 1, Metal);
        DrawMenuGear(new Vector2(240, 44));
        Text(progress.GoldenGears.ToString(), 261, 34, Gold);
        Text(menuPage == MenuPage.Pause ? "PAUSADO" : "INDIE", menuPage == MenuPage.Pause ? 657 : 679, 34, MutedText);

        if (menuPage == MenuPage.Controls)
        {
            DrawControls();
            return;
        }

        batch.Draw(gameLogo, new Rectangle(324, 69, 312, 104), Color.White);
        Text("A BUSCA PELA CADEIRA LENDARIA", 480 - "A BUSCA PELA CADEIRA LENDARIA".Length * 11 / 2, 177, Flame);

        string sound = audio.Muted ? "SOM: DESLIGADO" : "SOM: LIGADO";
        string screen = graphics.IsFullScreen ? "MODO JANELA [F11]" : "TELA CHEIA [F11]";
        string[] labels = menuPage == MenuPage.Pause
            ? ["CONTINUAR", "CONTROLES", sound, screen, "SAIR DO JOGO"]
            : ["JOGAR", "GARAGEM", "CONTROLES", sound, screen, "SAIR DO JOGO"];
        for (int i = 0; i < labels.Length; i++)
            DrawMenuButton(MenuRow(i), labels[i], i == menuSelection, i == 0, i == labels.Length - 1);

        Box(219, 477, 522, 1, Asphalt);
        Text("[W/S] NAVEGAR", 228, 487, MutedText);
        Text("[ENTER] CONFIRMAR", 402, 487, MutedText);
        Text("[M] MUDO", 627, 487, MutedText);
    }

    private void DrawControls()
    {
        Text("CONTROLES", 430, 91, Flame);
        Text("Clique numa tecla e pressione a nova. ESC cancela.", 239, 118, MutedText);
        Text("MOVER CIMA", 239, 145, Gold);
        Text("MOVER ESQ", 469, 145, Gold);
        Text("MOVER BAIXO", 239, 180, Gold);
        Text("MOVER DIR", 469, 180, Gold);
        Text("DERRAPAR", 239, 215, Gold);
        Text("IMPULSO", 469, 215, Gold);
        string[] labels =
        [
            PlayerSettings.KeyLabel(settings.MoveUp), PlayerSettings.KeyLabel(settings.MoveLeft),
            PlayerSettings.KeyLabel(settings.MoveDown), PlayerSettings.KeyLabel(settings.MoveRight),
            PlayerSettings.KeyLabel(settings.Drift), PlayerSettings.KeyLabel(settings.Dash)
        ];
        for (int i = 0; i < RebindRows.Length; i++)
        {
            var row = RebindRows[i];
            bool active = rebinding == (RebindTarget)(i + 1);
            Box(row.X, row.Y, row.Width, row.Height, active ? new Color(70, 60, 30) : new Color(44, 48, 58));
            Text(active ? "PRESSIONE UMA TECLA..." : labels[i], row.X + 9, row.Y + 7, active ? Gold : Color.White);
        }
        Text("Setas e analogico do controle continuam funcionando.", 239, 278, MutedText);
        Text("AUDIO E EFEITOS", 239, 292, Gold);
        string[] toggles =
        [
            settings.MusicEnabled ? "MUSICA: LIGADO" : "MUSICA: DESLIGADO",
            settings.SfxEnabled ? "EFEITOS: LIGADO" : "EFEITOS: DESLIGADO",
            settings.ScreenShake ? "TREMOR: LIGADO" : "TREMOR: DESLIGADO"
        ];
        for (int i = 0; i < ToggleRows.Length; i++)
        {
            var row = ToggleRows[i];
            Box(row.X, row.Y, row.Width, row.Height, new Color(44, 48, 58));
            Text(toggles[i], row.X + 9, row.Y + 7, Color.White);
        }
        Text("Recompensa 1/2/3 - X/A/B | Pausar Esc - Start", 239, 382, MutedText);
        Text("Derrapar LB | Impulso RB (controle)", 239, 403, MutedText);
        DrawMenuButton(ControlsBack, "VOLTAR   ENTER / ESC / B", true, false, false);
    }

    private void DrawMenuButton(Rectangle row, string text, bool selected, bool primary, bool danger)
    {
        int x = row.X + (selected ? 6 : 0);
        Color focus = danger ? new Color(255, 107, 122) : Gold;
        Color border = selected ? focus : primary ? Flame : Metal;
        Color fill = selected ? new Color(56, 61, 74) : primary ? new Color(58, 36, 29) : new Color(44, 48, 58);
        Box(x, row.Y + 4, row.Width, row.Height, new Color(17, 19, 23));
        Box(x, row.Y, row.Width, row.Height, border);
        Box(x + 2, row.Y + 2, row.Width - 4, row.Height - 4, fill);
        if (selected) Text(">", x + 14, row.Y + 7, focus);
        Text(text, x + 37, row.Y + 7, selected ? focus : Color.White);
    }

    private void DrawMenuGear(Vector2 center)
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = i * MathHelper.TwoPi / 8 + menuClock;
            var tooth = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 6;
            Box((int)tooth.X - 2, (int)tooth.Y - 2, 4, 4, Gold);
        }
        Box((int)center.X - 5, (int)center.Y - 5, 10, 10, Gold);
        Box((int)center.X - 2, (int)center.Y - 2, 4, 4, Asphalt);
    }

    private void DrawMenuTitle(string title, int y, int scale, bool fiery)
    {
        int x = (960 - title.Length * 11 * scale) / 2;
        float glow = .32f + .12f * MathF.Sin(menuClock * 3.5f);
        foreach (char letter in title)
        {
            int index = letter - 32;
            var glyph = new Rectangle(index % 16 * 12, index / 16 * 20, 12, 20);
            var destination = new Rectangle(x, y, 12 * scale, 20 * scale);
            var shadow = destination;
            shadow.Offset(3, 4);
            batch.Draw(font, shadow, glyph, Color.Black);
            if (fiery)
            {
                var halo = destination;
                halo.Offset(0, 2);
                batch.Draw(font, halo, glyph, Flame * glow);
                for (int line = 0; line < 20; line++)
                {
                    var sourceLine = new Rectangle(glyph.X, glyph.Y + line, 12, 1);
                    var targetLine = new Rectangle(x, y + line * scale, 12 * scale, scale);
                    batch.Draw(font, targetLine, sourceLine, Color.Lerp(new Color(255, 240, 65), Flame, line / 19f));
                }
            }
            else batch.Draw(font, destination, glyph, Color.White);
            x += 11 * scale;
        }
    }
}
