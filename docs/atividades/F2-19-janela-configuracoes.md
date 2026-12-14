# ATV-19 — Janela de Configurações

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Alta (dentro da Fase 2) |
| Estimativa | 2 dias |
| Requisitos | RF09, RF10, RF11, RF12, RF13, RF14, RF17 |
| Seções da análise | 8.1, 8.2.4, 8.2.6, 5.6.3, 12 (Fase 2) |
| Depende de | ATV-10, ATV-16, ATV-18 |

## Objetivo
Oferecer uma janela única para todas as preferências, com efeito imediato, organizada em seções.

## Escopo
**Dentro**
- Seções:
  1. **Geral** — Iniciar junto com o Windows (com o aviso de 8.2.4), notificar ao iniciar/terminar.
  2. **Ícone flutuante** — mostrar ícone, modo (só em uso / sempre), tamanho, opacidade, click-through, ocultar da captura (controles ligados à ATV-20).
  3. **Apps ignorados** — lista (ligada à ATV-21).
  4. **Borda de compartilhamento** — opções de 5.6.3 (ligadas às ATV-25 a ATV-28).
  5. **Sobre** — versão, aviso "nada sai da máquina", limitações conhecidas (5.6.4, câmeras virtuais).
- Aviso "Desativado nas configurações de inicialização do Windows" + botão **Abrir configurações** (`ms-settings:startupapps`).
- Alterações aplicadas na hora (sem botão "Salvar"), gravadas pelo `SettingsService`.
- Botão "Restaurar padrões".
- A segunda instância aberta manualmente traz esta janela para a frente (8.2.3).
- Tema claro/escuro seguindo o Windows.

**Fora**
- A lógica de cada recurso (está nas atividades ligadas).

## Tarefas
- [ ] `SettingsWindow` + `SettingsViewModel` (MVVM).
- [ ] Ligações bidirecionais com `AppSettings`.
- [ ] Estado real de inicialização via `IStartupService.GetEffectiveState()`.
- [ ] Navegação por teclado e nomes acessíveis (`AutomationProperties.Name`).
- [ ] Janela única (reabrir traz a existente).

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
- [ ] G1–G9 aprovados.
