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
- [ ] Criar a janela e o *helper* de estilos estendidos.
- [ ] Hook `WndProc` para `WM_MOUSEACTIVATE`.
- [ ] Método `ShowPassive()` / `HidePassive()`.
- [ ] Temporizador de reafirmação do *topmost* (parado quando oculto).
- [ ] Ligar ao agregador provisoriamente (mostrar quando estado ≠ `Idle`).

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
- [ ] J1–J7 aprovados.
