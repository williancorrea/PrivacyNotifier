# ATV-13 — Ícone flutuante: arrastar, salvar posição, multimonitor e DPI

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1–1,5 dia |
| Requisitos | RF06, RNF07 |
| Seções da análise | 5.1, 5.5 (arrastar, encaixe magnético), 8.1 (`position`), 11.1 (T10) |
| Depende de | ATV-10, ATV-11 |

## Objetivo
Permitir arrastar o ícone para qualquer lugar, com encaixe nas bordas, salvando monitor e posição de forma que ele volte ao mesmo lugar e no tamanho certo depois de reiniciar, mesmo com monitores de DPI diferentes.

## Escopo
**Dentro**
- Arrastar com o botão esquerdo, distinguindo de clique (limiar de alguns pixels).
- Arraste sem ativar a janela (tratar o movimento manualmente, sem `DragMove` se ele ativar a janela).
- Encaixe magnético a ~16 px das bordas da **área de trabalho** do monitor.
- Posição salva como `{ monitor: device name, x, y }` em pixels físicos relativos ao monitor (ou proporção), gravada ao soltar.
- Restauração: se o monitor salvo não existir mais (desconectado) ou a posição cair fora da tela, usar o canto superior direito do monitor principal.
- Reagir a `WM_DPICHANGED` e a mudanças de resolução/monitores (`WM_DISPLAYCHANGE`).
- Posição padrão na primeira execução: canto superior direito do monitor principal, com margem.

**Fora**
- Clique e menu (ATV-14).

## Tarefas
- [ ] Captura do mouse e movimento manual da janela (`SetWindowPos` com `SWP_NOACTIVATE`).
- [ ] `MonitorFromPoint` / `GetMonitorInfo` para descobrir o monitor e a área de trabalho.
- [ ] Encaixe magnético.
- [ ] Persistência via `SettingsService` só no `MouseUp`.
- [ ] Validação da posição na restauração.
- [ ] Tratamento de `WM_DPICHANGED` (aplicar o retângulo sugerido).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| D1 | Arrastar o ícone e soltar | Fica onde foi solto; foco não muda |
| D2 | Soltar a 10 px da borda direita | Encaixa na borda |
| D3 | Reiniciar o app | Volta à mesma posição |
| D4 | Arrastar para o monitor 2 (DPI diferente) e reiniciar | Mesma posição, tamanho correto (T10) |
| D5 | Desconectar o monitor 2 e reiniciar | Ícone aparece no monitor principal, visível |
| D6 | Mudar a resolução com o ícone no canto | Ícone continua dentro da tela |
| D7 | Arrastar atravessando monitores com DPIs diferentes | Tamanho se ajusta sem "pular" de forma brusca |
| D8 | Clique simples sem mover | Tratado como clique, não como arraste |

### DEVE
- Salvar a posição ao soltar e restaurá-la ao reiniciar.
- Garantir que o ícone esteja sempre ao menos parcialmente visível.
- Manter o tamanho visual correto em monitores de DPI diferentes.
- Diferenciar clique de arraste.

### NÃO DEVE
- Roubar o foco ao arrastar.
- Gravar o arquivo de configurações durante o arraste.
- Deixar o ícone fora da área visível após mudança de monitores ou resolução.
- Encaixar por cima da barra de tarefas (usar `rcWork`).

### Resultado esperado
O usuário posiciona o ícone onde quiser, em qualquer monitor, e ele permanece lá entre execuções, nítido e no tamanho certo.

## Definição de pronto
- [ ] D1–D8 aprovados (D4/D5 exigem dois monitores ou monitor virtual).
