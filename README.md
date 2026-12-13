# 🔥 Vladmiro: Rodas em Chamas

Roguelike 2D de **ação em tempo real** em C#/.NET 8 + MonoGame, sobre um aventureiro cadeirante em busca da **Roda Absoluta**. Rivais ciclistas fictícios disputam o campeonato fantástico das rodas em 4 biomas, com chefe final em 3 fases.

> **Acessibilidade é o tema, não um obstáculo:** Vladmiro é o protagonista — um herói cadeirante cuja cadeira é sua arma, sua oficina e seu estilo de jogo.

## Gameplay

| Loop | Descrição |
|---|---|
| **Garagem** | Escolha entre 7 cadeiras (Comum → Lendária), desbloqueie com Engrenagens Douradas |
| **Arena** | Colete peças douradas, desvie dos rivais, sobreviva ao chefe |
| **Recompensa** | A cada estágio, escolha 1 de 3 peças novas — monte sua build |
| **Sinergias** | Combos cadeira + peças destravam habilidades (Curto-Circuito, Rastro de Asfalto, Buraco Negro…) |
| **Progressão** | Engrenagens Douradas permanentes; save automático em JSON |

**Controles:** `WASD`/setas mover • `Shift` drift • `Espaço` dash • `Q` habilidade de sinergia • `Esc` pausar — gamepad suportado (stick + botões).

## Cadeiras
Comum (equilibrada) • Esportiva (veloz/frágil) • Elétrica (sinergias Tesla) • Blindada (tanque) • Infernal (fogo) • Gravitacional (controle de campo) • Lendária (perfeita, cara).

## Biomas
1. Cidade Abandonada — *Entregador Supremo*
2. Fábrica de Bicicletas — *Engrenagem Viva*
3. Inferno das Pedaladas — *Pelotão Fantasma*
4. Fortaleza — *Rei do Pedal* (chefe, 3 fases: órbita, investida, spray)

## Arquitetura

```
src/Vladmiro/
├── ArcadeGame.cs          # bootstrap MonoGame + sistemas
├── Core/                  # GameContext, tipos, Progression, fonte bitmap
├── Content/GameContent.cs # catálogo: cadeiras, 24 peças, sinergias, biomas
├── Entities/Entity.cs     # Player/Rival/Boss/Part + partículas
└── Systems/               # Input · Physics · Rendering · Audio · BossPatterns
tests/Vladmiro.Tests/      # xUnit (catálogo, sinergias, progressão)
docs/GDD-v2.md             # documento de design completo
```

ECS-lite orientado a sistemas: `InputSystem` (teclado+gamepad) → `PhysicsSystem` (física/colisão/sinergias) → render/áudio. Fonte 5×7 embutida (zero assets externos obrigatórios); atlas opcional `Assets/rodas_em_chamas_atlas_de_sprites.png` (1536×1024) com fallback procedural.

## Executar

Pré-requisito: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet run --project src/Vladmiro -c Release
```

Ou publique um pacote autossuficiente (não precisa de .NET instalado):

```bash
dotnet publish src/Vladmiro -c Release -r win-x64 --self-contained true -o artifacts/win-x64
./artifacts/win-x64/RodasEmChamas
```

## Testes

```bash
dotnet test tests/Vladmiro.Tests -c Release
```

## CI / Releases

- **Push/PR** → build em Windows, Ubuntu e macOS + testes + artefato `win-x64` (`.github/workflows/build.yml`)
- **Tag `v*`** → GitHub Release automática com `.zip` autossuficiente (`.github/workflows/release.yml`)

```bash
git tag v1.0.0 && git push origin v1.0.0   # dispara a release
```

## Estado & roadmap

- ✅ MVP jogável: 1 run completa (4 estágios + chefe), 7 cadeiras, 24 peças, 8 sinergias, garagem, pausa, save.
- 🚧 Áudio (pipeline pronta, assets pendentes), SadConsole/GoRogue (debug/procgen), mais peças/biomas — ver `docs/GDD-v2.md` e `CHANGELOG.md`.

## Licença

MIT — ver [`LICENSE`](LICENSE). Design completo em [`docs/GDD-v2.md`](docs/GDD-v2.md).
