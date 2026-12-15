# ATV-11 — `FloatingIndicatorWindow`: janela base

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF04, RNF04, RNF07 |
| Seções da análise | 5.1, 5.2, 5.3 |
| Depende de | ATV-03 |

## Objetivo
Criar a janela WPF do ícone flutuante com o comportamento de "sobreposição": sem borda, transparente, sempre por cima, fora da barra de tarefas e do Alt+Tab, e sem roubar o foco.

## Escopo
**Dentro**
- `WindowStyle=None`, `AllowsTransparency=True`, `Background=Transparent`, `ShowInTaskbar=False`, `Topmost=True`, `ShowActivated=False`.
- Em `SourceInitialized`: aplicar `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST` via `SetWindowLongPtr`.
- Tratar `WM_MOUSEACTIVATE` → `MA_NOACTIVATE`, para que clicar no ícone também não roube o foco.
- Mostrar/ocultar com `ShowWindow(SW_SHOWNOACTIVATE)` / `Hide()`.
- Reafirmar o *topmost* periodicamente (ex.: a cada 5 s, só enquanto visível) com `SetWindowPos(HWND_TOPMOST, SWP_NOACTIVATE|SWP_NOMOVE|SWP_NOSIZE)`.
- Classe `Win32Interop` centralizando P/Invoke.

**Fora**
- Visual dos estados (ATV-12), arrastar/posição (ATV-13), interações (ATV-14), click-through e exclusão de captura (ATV-20).

## Tarefas
- [x] Criar a janela e o *helper* de estilos estendidos.
- [x] Hook `WndProc` para `WM_MOUSEACTIVATE`.
- [x] Método `ShowPassive()` / `HidePassive()`.
- [x] Temporizador de reafirmação do *topmost* (parado quando oculto).
- [x] Ligar ao agregador provisoriamente (mostrar quando estado ≠ `Idle`).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| J1 | Ícone aparece enquanto se digita no Bloco de Notas | O texto continua indo para o Bloco de Notas |
| J2 | Alt+Tab | O ícone não aparece na lista |
| J3 | Barra de tarefas | Sem botão do app |
| J4 | Abrir outra janela maximizada | O ícone continua por cima |
| J5 | Clicar no ícone com o Bloco de Notas focado | O Bloco de Notas mantém o foco |
| J6 | Jogo/vídeo em *borderless fullscreen* | Ícone visível (T11) |
| J7 | Outro app *topmost* (ex.: Gerenciador de Tarefas "sempre visível") | O ícone volta para cima em ≤ 5 s |

### DEVE
- Ficar por cima de janelas normais e maximizadas.
- Não aparecer na barra de tarefas nem no Alt+Tab.
- Aparecer e ser clicado sem tirar o foco da janela atual.
- Parar qualquer temporizador quando estiver oculta.

### NÃO DEVE
- Roubar o foco em nenhuma circunstância (aparecer, atualizar, clicar).
- Piscar ou ganhar destaque na barra de tarefas.
- Consumir CPU quando oculta.
- Tentar ficar por cima de telas seguras (UAC, bloqueio) — é esperado que não fique (5.3).

### Resultado esperado
Uma janela de sobreposição "invisível" para o sistema de foco e para o Alt+Tab, que aparece por cima de tudo quando há uso de câmera ou microfone.

## Definição de pronto
- [x] J1–J7 aprovados (15/12/2026).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Feche o app que estiver aberto, compile (`dotnet build CamMicIndicator.slnx`) e abra o app.
- Por enquanto (até a ATV-12) o ícone é um círculo escuro com um ponto vermelho no canto superior direito do **monitor principal** (com dois monitores, fica perto da divisa quando o principal é o da esquerda), e só aparece enquanto a câmera ou o microfone estão em uso: deixe, por exemplo, o Gravador de Som gravando (ou a Câmera do Windows aberta) durante os testes.
- Abra o **Bloco de Notas** para conferir o foco.

### Sequência
1. **J1 — Digitar com o ícone na tela** ✅: digite no Bloco de Notas enquanto o ícone aparece. Esperado: o texto continua indo para o Bloco de Notas.
2. **J5 — Clicar no ícone** ✅: com o Bloco de Notas focado, clique no ícone. Esperado: o Bloco de Notas mantém o foco (o cursor continua piscando nele).
3. **J2 — Alt+Tab** ✅: pressione `Alt+Tab`. Esperado: o ícone não aparece na lista.
4. **J3 — Barra de tarefas** ✅: olhe a barra de tarefas. Esperado: nenhum botão do app.
5. **J4 — Janela maximizada** ✅: maximize outra janela. Esperado: o ícone continua por cima.
6. **J6 — Tela cheia sem bordas** ✅: abra um vídeo do YouTube em tela cheia (tecla `F`) ou um jogo em *borderless fullscreen*. Esperado: o ícone continua visível.
7. **J7 — Outro app sempre visível** ✅: no Gerenciador de Tarefas, ligue **Opções → Sempre visível** e clique nele. Esperado: o ícone volta para cima em até 5 s.
