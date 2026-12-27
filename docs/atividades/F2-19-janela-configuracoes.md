# ATV-19 — Janela de Configurações

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Alta (dentro da Fase 2) |
| Estimativa | 2 dias |
| Requisitos | RF09, RF10, RF11, RF12, RF13, RF14 |
| Seções da análise | 8.1, 8.2.4, 8.2.6, 12 (Fase 2) |
| Depende de | ATV-10, ATV-16, ATV-18 |

## Objetivo
Oferecer uma janela única para todas as preferências, com efeito imediato, organizada em seções.

## Escopo
**Dentro**
- Seções:
  1. **Geral** — Iniciar junto com o Windows (com o aviso de 8.2.4), notificar ao iniciar/terminar.
  2. **Ícone flutuante** — mostrar ícone, modo (só em uso / sempre), tamanho, opacidade, click-through, ocultar da captura (controles ligados à ATV-20).
  3. **Apps ignorados** — lista (ligada à ATV-21).
  4. **Sobre** — versão, aviso "nada sai da máquina", limitações conhecidas (4.5: microfone silenciado dentro do app, câmeras virtuais).
- Aviso "Desativado nas configurações de inicialização do Windows" + botão **Abrir configurações** (`ms-settings:startupapps`).
- Alterações aplicadas na hora (sem botão "Salvar"), gravadas pelo `SettingsService`.
- Botão "Restaurar padrões".
- A segunda instância aberta manualmente traz esta janela para a frente (8.2.3).
- Tema claro/escuro seguindo o Windows.

**Fora**
- A lógica de cada recurso (está nas atividades ligadas).

## Tarefas
- [x] `SettingsWindow` + `SettingsViewModel` (MVVM).
- [x] Ligações bidirecionais com `AppSettings`.
- [x] Estado real de inicialização via `IStartupService.GetEffectiveState()` (pela mesma `StartWithWindowsOption` da bandeja, relida a cada ativação da janela).
- [x] Navegação por teclado e nomes acessíveis (`AutomationProperties.Name`).
- [x] Janela única (reabrir traz a existente).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| G1 | Abrir pela bandeja | Janela abre com os valores atuais |
| G2 | Alterar tamanho e opacidade do ícone | Ícone muda na hora |
| G3 | Desligar "Iniciar com o Windows" | Chave `Run` removida; menu da bandeja sincronizado |
| G4 | Desativar no Gerenciador de Tarefas e abrir a janela | Aviso + botão que abre `ms-settings:startupapps` (T17) |
| G5 | Fechar e reabrir o app | Valores mantidos |
| G6 | "Restaurar padrões" | Valores da seção 8.1 |
| G7 | Abrir o executável de novo com o app rodando | Esta janela vem para a frente |
| G8 | Navegar só com o teclado (Tab/Espaço) | Todos os controles alcançáveis |
| G9 | Leitor de tela (Narrador) | Controles com nomes compreensíveis |

### DEVE
- Aplicar as mudanças imediatamente.
- Mostrar o estado real da inicialização, incluindo a desativação pelo Windows.
- Ficar sincronizada com o menu da bandeja.
- Ser acessível por teclado e leitor de tela.

### NÃO DEVE
- Abrir mais de uma janela de Configurações.
- Reverter a desativação feita pelo Windows sem ação explícita do usuário.
- Permitir valores fora das faixas (controles limitados).
- Ter textos fixos no XAML fora do arquivo de recursos.

### Resultado esperado
Uma janela de Configurações completa e acessível, onde cada ajuste tem efeito visível imediato e persiste entre execuções.

## Definição de pronto
- [x] G1–G9 encerrados. Decisão do usuário em 27/12/2026.

## Decisões da implementação (15/12/2026)
- "Restaurar padrões" volta as preferências aos valores da seção 8.1 e mantém a **posição do ícone** e a **lista de apps ignorados** (escolha do usuário). Volta também o "Iniciar com o Windows" a ligado, sem mexer numa desativação feita pelo Windows.
- Seções em abas (`TabControl`); tema Fluent do WPF com `ThemeMode="System"` só nesta janela.
- Os controles do ícone (tamanho, opacidade, modo, click-through, ocultar da captura) já gravam no `settings.json`, mas o **efeito no ícone** é da ATV-20; a lista de apps ignorados só é mostrada (adicionar e remover é da ATV-21).
- A segunda instância chama `AllowSetForegroundWindow(ASFW_ANY)` antes de pedir a janela, para a instância em execução poder trazê-la para a frente com foco.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app. Abra o `regedit` em `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` para o G3.

### Sequência
1. **G1 — Abrir pela bandeja** ☑️: menu da bandeja → **Configurações**. Esperado: a janela abre com os valores atuais.
2. **G7 — Segunda instância** ☑️: com a janela aberta atrás de outras, abra o executável de novo. Esperado: a mesma janela vem para a frente (nenhuma segunda janela).
3. **G2 — Ícone** ☑️ (depende da ATV-20, que aplica tamanho e opacidade ao ícone): com o ícone visível (abra a Câmera), mude tamanho e opacidade. Esperado: o ícone muda na hora.
4. **G3 — Iniciar com o Windows** ☑️: desligue a opção e atualize o `regedit`. Esperado: valor removido e o menu da bandeja sincronizado. Religue.
5. **G4 — Desativado pelo Windows** ☑️: desative o app em Gerenciador de Tarefas → **Aplicativos de inicialização** e abra a janela. Esperado: aviso + botão que abre `ms-settings:startupapps`. Reative ao final.
6. **G5 — Valores mantidos** ☑️: feche e reabra o app. Esperado: as mudanças do passo 3 continuam.
7. **G6 — Restaurar padrões** ☑️: clique em **Restaurar padrões**. Esperado: valores da seção 8.1.
8. **G8 — Teclado** ☑️: navegue por todos os controles só com `Tab`, `Shift+Tab` e `Espaço`. Esperado: todos alcançáveis, com foco visível.
9. **G9 — Narrador** ☑️: ligue o Narrador (`Ctrl+Win+Enter`) e percorra a janela. Esperado: cada controle é lido com um nome compreensível. Desligue ao final.
