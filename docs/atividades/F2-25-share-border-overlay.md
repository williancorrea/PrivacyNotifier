# ATV-25 — `ShareBorderOverlay`: borda de 4 faixas e estilos

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 2 dias |
| Requisitos | RF16, RF17 |
| Seções da análise | 5.6, 5.6.2, 5.6.3, 10 (borda atrapalhar) |
| Depende de | ATV-10, ATV-11 (interop) |

## Objetivo
Desenhar uma moldura colorida em volta de um retângulo qualquer (monitor, janela ou área) usando 4 janelas finas, sem bloquear cliques e, por padrão, invisível para quem assiste.

## Escopo
**Dentro**
- API: `ShareBorderOverlay.Show(Rect physicalRect, BorderStyle style, string? label)`, `Update(Rect)`, `Hide()`.
- 4 janelas WPF (superior, inferior, esquerda, direita) com `WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED | WS_EX_TRANSPARENT`.
- Borda **por dentro** do retângulo.
- Coordenadas em pixels físicos; espessura escalada pelo DPI do monitor de cada faixa.
- Estilos: contínua, tracejada, pulsante (opacidade animada pela GPU; pode ser desligado).
- Cor, espessura (2–16 px), opacidade (30–100%).
- Etiqueta "● Compartilhando — Zoom" no centro superior: **única** parte clicável; clique oculta a borda.
- `WDA_EXCLUDEFROMCAPTURE` ligado por padrão (`visibleToViewers = false`), alternável.
- Suporte a vários alvos ao mesmo tempo (ex.: "todos os monitores" = uma borda por monitor).

**Fora**
- Decidir o alvo e acompanhar janelas (ATV-26), ligar/desligar automaticamente (ATV-27).

## Tarefas
- [ ] Janela de faixa reutilizável + gerenciador das 4 faixas.
- [ ] Janela da etiqueta (sem `WS_EX_TRANSPARENT`, mas com `WS_EX_NOACTIVATE`).
- [ ] Redesenho só quando posição/estilo mudam.
- [ ] Ligação com `ShareBorderSettings` (atualização imediata — T27).
- [ ] Respeitar "Mostrar animações" do Windows no estilo pulsante.

## Notas técnicas
- Por que 4 faixas e não uma janela do tamanho da tela: evita que o Windows considere que há um app em tela cheia (silencia notificações e afeta jogos) e reduz custo de composição (5.6.2).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| O1 | Borda em volta do monitor 1 | Moldura vermelha 4 px por dentro do monitor, cobrindo a barra de tarefas |
| O2 | Clicar e digitar em algo embaixo da borda | Cliques e teclado passam normalmente (T25) |
| O3 | Gravar a tela com `visibleToViewers=false` e depois `true` | Borda não aparece e depois aparece na gravação (T26) |
| O4 | Mudar cor, espessura e estilo nas Configurações | Atualiza na hora (T27) |
| O5 | Monitor 150% | Espessura proporcional e sem frestas nos cantos |
| O6 | Clicar na etiqueta | Borda some |
| O7 | Alt+Tab e barra de tarefas | Nenhuma faixa aparece |
| O8 | Toast do Windows com a borda ligada | Toasts continuam aparecendo (o Windows não entra em "modo tela cheia") |
| O9 | Borda contínua ligada por 30 min | CPU ~0% |

### DEVE
- Deixar todos os cliques e o teclado passarem (exceto na etiqueta).
- Ficar invisível para quem assiste, por padrão.
- Fechar os cantos sem frestas ou sobreposição visível em qualquer DPI.
- Atualizar imediatamente quando as configurações mudarem.

### NÃO DEVE
- Usar uma única janela transparente do tamanho da tela.
- Roubar o foco ou aparecer no Alt+Tab/barra de tarefas.
- Consumir CPU com a borda estática.
- Impedir os toasts do Windows de aparecerem.

### Resultado esperado
Componente de borda reutilizável, leve e não intrusivo, pronto para ser posicionado pelo `ShareTargetTracker` em monitores, janelas e áreas.

## Definição de pronto
- [ ] O1–O9 aprovados.
