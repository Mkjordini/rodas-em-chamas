---
name: layout-monogame
description: Cria, redesenha, audita e corrige layouts 2D no Rodas em Chamas em C# e MonoGame. Use para HUD, garagem, menus, cartas, diálogos, resultados, texto cortado, sobreposição, escala, tela cheia, foco ou clique desalinhado.
---

# Layout de Rodas em Chamas

## 1. Identificar a tela e reproduzir o estado

- Confirme a pasta de código e a versão em execução. Compare a captura com a tela atual antes de editar. Se trabalhar a partir de uma imagem, identifique as bordas da área cliente e desconsidere a barra de título e o desktop ao estimar coordenadas do jogo.
- Anote o estado que dispara o problema. Considere cadeira bloqueada, texto mais longo, foco, chefe vulnerável, fim de etapa, derrota, troca de resolução e opções de controle.
- Se o jogo puder ser executado, obtenha uma captura de referência antes da mudança. Se só houver análise estática, calcule os limites com base na fonte e nos retângulos reais.

## 2. Localizar desenho, estado e entrada

O código está em `src/Vladmiro`. Confira os nomes no checkout atual antes de editar.

| Arquivo | Onde olhar |
| --- | --- |
| `ArcadeGame.cs` | HUD superior, cartas de recompensa, avisos, resultados, ordem de desenho e atualização |
| `ArcadeScore.cs` | Pontos, combo, tempo, recorde, Treino e Contra o Relógio |
| `ArcadeScreens.cs` | Garagem, seleção de cadeira, sinergias, diálogo e hitboxes |
| `ArcadeRoutes.cs` | Cartas de rota, risco, benefício e seleção |
| `ArcadeMenu.cs` | Menu, pausa, controles, foco e desenho dos botões |
| `ArcadePresentation.cs` | Fonte pixelada, avanço dos glifos e desenho de texto |

Em bugs dependentes do estado, siga o caminho desde a entrada até a transição e o desenho. Verifique retornos antecipados, flags concorrentes e ordem de sobreposição. Uma tela ausente após a derrota pode ser um problema de fluxo mesmo que os retângulos estejam corretos.

## 3. Planejar a hierarquia da tela

- **HUD.** Dê posições previsíveis à integridade, impulso, objetivo e estado do chefe. Deixe o nome e o aviso de vulnerabilidade em áreas distintas. Reserve uma faixa para os dados de pontuação fora da região dos tutoriais.
- **Garagem.** Separe a grade de cadeiras, a ficha selecionada e as ações. O preço pertence à cadeira ou à ficha. Posicione emblemas e atalhos em regiões livres, inclusive com a terceira linha da grade ocupada.
- **Cartas.** Mostre nome, risco ou efeito, recompensa ou peça substituída e comando de seleção. Trate descrições longas e sinergias como linhas de conteúdo com altura reservada. Confira cada posição da carta, especialmente a última coluna.
- **Resultados.** Dê prioridade ao resultado e às ações de voltar ou tentar novamente. Mantenha causa do último dano, etapa, recordes e seed separados. Confira vitória e derrota, com e sem recorde.
- **Menus e diálogo.** Preserve a identidade pixel art e a distinção entre foco, seleção, estado bloqueado e botão acionável. Prefira instruções curtas próximas da ação que descrevem.

## 4. Medir antes de posicionar

1. Confirme o tamanho lógico no código. Em 960 × 540, a borda direita é 960 e a inferior é 540.
2. Confira a implementação da fonte. Com avanço fixo de 11 px e glifos de 12 × 20 px, o limite direito conservador de uma linha com N caracteres é `x + 11 * (N - 1) + 12` para N maior que zero. O limite inferior é `y + 20`.
3. Calcule a área útil descontando margem interna, ícone e espaço de foco. Inclua deslocamentos de seleção e sombra ao conferir o conjunto. Por exemplo, uma linha em `y = 532` termina em 552 e fica cortada em 540.
4. Use o pior valor produzido pelos dados existentes. Meça com nomes longos, recordes com mais dígitos e opções bloqueadas. Para quebra de texto, prefira limites entre palavras. Reserve altura para cada linha e confira se a fonte suporta os caracteres exibidos.
5. Ao alinhar ou centralizar, use a largura medida do texto final. Se a tela repete vários elementos, derive suas posições dos retângulos dos painéis em vez de repetir coordenadas independentes.

## 5. Manter desenho, foco e clique juntos

- Use o mesmo retângulo como referência da aparência e da área de clique. Teste o centro, a borda e o espaço entre dois botões. Confira se um clique fora da tela, em uma faixa preta, fica fora das áreas interativas.
- Se houver escala, letterbox ou alteração de viewport, transforme as coordenadas de entrada pela mesma origem e escala usadas na renderização. Faça isso uma vez no caminho de entrada usado pela tela.
- Confira foco e confirmação com mouse, teclado e controle conforme a tela oferece. Estados bloqueados devem seguir a mesma regra pelo clique e pelo atalho.
- Preserve nomes de menus, atalhos e comportamento de jogo que não façam parte da mudança solicitada. Evite mover os elementos afetados para cima de avisos que só aparecem em determinados estados.

## 6. Validar e entregar

1. Compile em Release com `dotnet build src/Vladmiro/Vladmiro.csproj -c Release`.
2. Confirme os estados afetados em janela de 960 × 540 e em tela cheia quando a execução estiver disponível. Teste a transição de ida e volta entre os modos. Compare a captura nova com a original quando houver.
3. Na tela alterada, teste os casos relevantes:
   - Garagem com Lendária selecionada e bloqueada, saldo insuficiente e rodapé em foco.
   - HUD com chefe vulnerável, integridade zero, Treino e Contra o Relógio.
   - Rota de elite e recompensa com sinergia na última coluna.
   - Resultados de vitória e derrota com as ações de teclado e controle.
4. Informe os arquivos alterados, as verificações executadas e os pontos ainda pendentes. Indique qual executável foi verificado se houver mais de uma cópia. Se só houve compilação e análise geométrica, registre essa limitação.
