# ATV-26 — `ShareTargetTracker` e `AreaPickerWindow`: monitor, janela e área

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 2 dias |
| Requisitos | RF16, RF18 |
| Seções da análise | 5.6.1, 5.6.2 (janela-alvo, área, DPI), 5.6.4 |
| Depende de | ATV-25 |

## Objetivo
Calcular e acompanhar o retângulo do alvo da borda — monitor, janela (que se move e redimensiona) ou área desenhada pelo usuário — e oferecer a interface de seleção de janela e de área.

## Escopo
**Dentro**
- **Monitor**: `rcMonitor` (monitor inteiro); reagir a `WM_DISPLAYCHANGE`/mudança de DPI.
- **Janela**:
  - Seleção: o usuário clica na janela desejada (sobreposição temporária com destaque da janela sob o cursor, `WindowFromPoint` + `GetAncestor(GA_ROOT)`).
  - Limites com `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`.
  - Acompanhamento com `SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, WINEVENT_OUTOFCONTEXT)` filtrado pelo processo/janela; também `EVENT_SYSTEM_MINIMIZESTART/END` e `EVENT_OBJECT_DESTROY`.
  - Minimizada → ocultar a borda; restaurada → mostrar; fechada → remover a borda.
- **Área**: `AreaPickerWindow` temporária, tela cheia em todos os monitores, fundo escurecido, arrastar o retângulo, `Esc` cancela.
- API: `ShareTarget` (`Monitor(id) | Window(hwnd) | Area(rect)`), evento `BoundsChanged`, `TargetLost`.

**Fora**
- Ligar automaticamente e escolher o alvo padrão (ATV-27).

## Tarefas
- [ ] Implementar os três tipos de alvo.
- [ ] Seletor de janela (ignorar as janelas do próprio app, a barra de tarefas e a área de trabalho).
- [ ] `AreaPickerWindow` com conversão correta de coordenadas em monitores de DPI diferentes.
- [ ] Liberar o *hook* (`UnhookWinEvent`) ao trocar de alvo ou ocultar.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| K1 | Borda num monitor; mudar a resolução | Borda se ajusta |
| K2 | Borda numa janela; mover e redimensionar | Borda acompanha sem atraso visível (T23) |
| K3 | Maximizar/restaurar a janela-alvo | Borda acompanha |
| K4 | Minimizar a janela-alvo | Borda some; volta ao restaurar |
| K5 | Fechar a janela-alvo | Borda some; *hook* liberado |
| K6 | Desenhar uma área em DPI 100% e 150% | Borda exatamente no retângulo (T24) |
| K7 | `Esc` durante a seleção de área ou janela | Cancela sem efeitos |
| K8 | Mover a janela-alvo entre monitores com DPIs diferentes | Borda correta nos dois |
| K9 | Janela-alvo coberta por outra | Borda continua visível por cima (comportamento intencional, 5.6.4) |

### DEVE
- Usar os limites visíveis da janela (sem as bordas invisíveis de redimensionamento).
- Acompanhar a janela-alvo em tempo real.
- Funcionar em vários monitores com DPIs diferentes.
- Permitir cancelar qualquer seleção com `Esc`.

### NÃO DEVE
- Usar polling para acompanhar a janela.
- Injetar código em outros processos (`WINEVENT_OUTOFCONTEXT` obrigatório).
- Deixar *hooks* ativos depois que a borda some.
- Permitir selecionar as janelas do próprio indicador.

### Resultado esperado
O usuário consegue escolher exatamente o que está compartilhando — monitor, janela ou área — e a borda permanece correta enquanto o alvo se move, muda de tamanho ou de monitor.

## Definição de pronto
- [ ] K1–K9 aprovados.
