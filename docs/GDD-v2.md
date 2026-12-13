# Roda em Chamas — GDD v2

Vladmiro busca a Roda Absoluta em um campeonato fantástico contra facções fictícias de ciclistas. Action roguelike top-down em pixel art, PC, single-player.

## Ciclo
Garagem → salas procedurais → combate arcade → escolha de três peças → lojas/oficinas/eventos → chefe → progressão permanente. Runs de 25–45 minutos (meta experimental).

## Cadeiras
Comum, Esportiva, Elétrica, Blindada, Infernal, Gravitacional e Lendária. Atributos: velocidade, aceleração, aderência, integridade, impacto e recarga de dash. Slots: rodas, motor, chassi, buzina, bateria, acessórios, propulsores e núcleo.

## Sinergias
Fúria da Estrada (roda de serra + para-choque, impacto arcade); Curto-Circuito (elétrica + Tesla, raios fictícios); Rastro de Asfalto (infernal + nitro duplo, fogo azul mágico); Buraco Negro Portátil (gravitacional + buzina sônica, campo gravitacional); Zero Absoluto, Tempestade Cósmica, Paradoxo Temporal e Fênix Mecânica.

## Biomas
1. Cidade Abandonada: Entregador Supremo, caixas de energia e ajudantes.
2. Fábrica de Bicicletas: Engrenagem Viva, tandem que se divide em monociclos.
3. Inferno das Pedaladas: Pelotão Fantasma, cinco espectros sincronizados.
4. Fortaleza: Rei do Pedal, três fases com propulsores e sobrecarga fictícia.

## Economia
Parafusos temporários, Engrenagens Douradas permanentes, Óleo de Freio para cura, fragmentos míticos e projetos tecnológicos. Garagem com treinamento, desbloqueios, enciclopédia e histórico.

## Arquitetura
MonoGame para ação em tempo real; GoRogue para mapas e navegação; SadConsole para ferramentas e debug. Dados JSON, componentes modulares, testes xUnit. Separar entrada, física, renderização, IA, recompensas, economia e salvamento. Atrito independente de FPS, dash com recarga, controles remapeáveis, modo de uma mão, mira automática opcional e ajustes de velocidade e efeitos.

## Roadmap
MVP: uma cadeira, drift/dash, um bioma, cinco rivais, quinze peças, cinco sinergias, um chefe, garagem e salvamento. Depois expandir para sete cadeiras, quatro biomas, 150 peças e 50 sinergias. Metas sujeitas a testes.

Estado: especificação; o protótipo existente é por turnos. A migração para tempo real e a integração das bibliotecas ainda precisam ser implementadas e verificadas.

## Estado da implementação (2026-12-13)
- Tempo real implementado (MonoGame): Input/Physics/Rendering/Audio em sistemas separados; drift/dash com fricção independente de FPS; gamepad.
- Conteúdo: 7 cadeiras, 24 peças (8 slots), 8 sinergias funcionais, 4 biomas, chefe final em 3 fases.
- Testes xUnit cobrindo catálogo/sinergias/progressão; CI multiplataforma + release por tag.
- Pendente: assets de áudio, integração SadConsole/GoRogue, remap de controles, localização.
