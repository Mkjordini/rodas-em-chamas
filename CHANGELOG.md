# Changelog

Todas as mudanças notáveis deste projeto serão documentadas neste arquivo.
Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/),
versionamento segue [SemVer](https://semver.org/lang/pt-BR/).

## [1.0.0] - 2026-12-13\n\n### Adicionado
- Arquitetura ECS-lite em sistemas (`InputSystem`, `PhysicsSystem`, `RenderingSystem`, `AudioSystem`) com `GameContext` central — substitui o monolito `ArcadeGame.cs`/​`World.cs` por turnos.
- Ação em tempo real: movimento com fricção independente de FPS, drift (Shift), dash (Espaço) com recarga, colisão com obstáculos em passos subdivididos.
- 7 cadeiras (Comum → Lendária) com stats próprios e custo de desbloqueio em Engrenagens Douradas; garagem com seleção (setas/gamepad).
- 24 peças em 8 slots (Rodas, Motor, Chassi, Buzina, Bateria, Acessório, Propulsor, Núcleo) com raridade.
- 8 sinergias funcionais (Curto-Circuito, Rastro de Asfalto, Buraco Negro Portátil, Fúria da Estrada, Zero Absoluto, Tempestade Cósmica, Paradoxo Temporal, Fênix Mecânica) — aplicadas de fato, não só catalogadas.
- 4 biomas/estágios com rival generation procedural e chefe final em 3 fases (Orbit / Charge / Spray patterns, projéteis, shockwaves).
- Efeitos: partículas, screen shake, tela de recompensa (escolha 1 de 3), pausa, game over, vitória e créditos.
- Suporte a gamepad (stick esquerdo, D-pad, botões A/X/Back).
- Fonte bitmap 5×7 embutida (sem asset externo) + atlas de sprites opcional (1536×1024) com fallback procedural.
- Progressão persistente em JSON (save atômico via `.tmp` + move).
- Testes xUnit (12 casos): catálogo, sinergias, recompensas e progressão.
- CI multiplataforma (Windows/Ubuntu/macOS) + workflow de release por tag (`v*`) gerando pacote `win-x64` autossuficiente.

### Corrigido
- `GenerateRewardOffers` sorteava peça de slot **excluído** em vez do slot escolhido (detectado por teste).
- `PlayerEntity.Update` duplicava integração de posição (movimento 2×) com `PhysicsSystem`.
- `OnDamage` do jogador diminuía vida duas vezes; agora sincroniza com `context.Shield` uma única vez.
- `Bounds` mutável/ dessincronizado → propriedade computada a partir de `BoundWidth/BoundHeight`.
- `PhysicsSystem` referenciado mas inexistente; `SpriteFont` customizada conflitando com a do MonoGame; `Progression` duplicada (raiz × `Core/`).
- Menu principal não navegava para a garagem; sinergia nunca era recalculada ao equipar peça; boss permanecia ativo entre estágios.

### Removido
- Dependências não utilizadas `SadConsole.Host.MonoGame` e `GoRogue` do `.csproj` (planejadas no GDD, ainda não integradas) — restore mais rápido e publish menor.
- Protótipo por turnos (`World.cs`) e `Progression.cs` legado da raiz.

### Notas
- Áudio: pipeline (`AudioSystem`) pronta, mas ainda sem assets `.wav/.ogg` — chamadas são no-op seguras até os arquivos entrarem no Content pipeline.
- SadConsole/GoRogue seguem no roadmap do GDD v2 para ferramentas de debug e procgen de mapas.
