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
- [x] Captura do mouse e movimento manual da janela (`SetWindowPos` com `SWP_NOACTIVATE`).
- [x] `EnumDisplayMonitors` / `GetMonitorInfo` / `GetDpiForMonitor` para descobrir o monitor e a área de trabalho (o monitor sob o centro do ícone, ou o mais próximo, é escolhido em `IconPlacement.FindMonitor`).
- [x] Encaixe magnético.
- [x] Persistência via `SettingsService` só no `MouseUp`.
- [x] Validação da posição na restauração.
- [x] Tratamento de `WM_DPICHANGED` (aplicar o retângulo sugerido): feito pelo próprio WPF (Per-Monitor V2); depois o evento `DpiChanged` reposiciona pelo centro salvo. `WM_DISPLAYCHANGE` e `WM_SETTINGCHANGE` (`SPI_SETWORKAREA`) também reposicionam.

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
- [x] D1–D8 aprovados (15/12/2026) (D4/D5 exigem dois monitores ou monitor virtual).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Feche o app (Gerenciador de Tarefas), compile e abra o app; use a câmera ou o microfone para o ícone aparecer (ele começa no canto superior direito do monitor principal).
- A posição fica em `%APPDATA%\CamMicIndicator\settings.json` (`position`: monitor e **centro** do ícone em pixels físicos, relativos ao canto do monitor). Ela é gravada ~0,5 s depois de soltar.
- Para conferir o foco (D1), deixe o cursor de texto piscando num editor antes de arrastar. D4, D5 e D7 precisam de um segundo monitor (de preferência com escala diferente, ex.: 100% e 150%).

### Sequência
1. **D1 — Arrastar** ✅: arraste o ícone e solte. Esperado: fica onde foi solto e o foco não muda.
2. **D8 — Clique sem mover** ✅: clique no ícone sem arrastar. Esperado: tratado como clique (abre o painel, depois da ATV-14), não como arraste.
3. **D2 — Encaixe** ✅: solte o ícone a ~10 px da borda direita. Esperado: encaixa na borda.
4. **D3 — Reiniciar** ✅: encerre e abra o app. Esperado: o ícone volta à mesma posição.
5. **D7 — Atravessar monitores** ✅: arraste o ícone devagar do monitor 1 para o 2. Esperado: o tamanho se ajusta sem pular de forma brusca.
6. **D4 — Monitor 2 e reiniciar** ✅: deixe o ícone no monitor 2, encerre e abra o app. Esperado: mesma posição e tamanho correto.
7. **D5 — Monitor desconectado** ✅: encerre o app, desconecte o monitor 2 e abra o app. Esperado: ícone visível no monitor principal.
8. **D6 — Resolução** ✅: com o ícone num canto, mude a resolução em **Configurações → Sistema → Tela**. Esperado: o ícone continua dentro da tela.
