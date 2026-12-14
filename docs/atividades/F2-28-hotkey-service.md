# ATV-28 — `HotkeyService`: atalho global para a borda manual

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 0,5–1 dia |
| Requisitos | RF18 |
| Seções da análise | 4.7 (Fonte 3), 5.6.3 (atalho), 11.1 (T28) |
| Depende de | ATV-27 |

## Objetivo
Permitir ligar e desligar a borda manual com um atalho global (padrão `Ctrl+Alt+B`), configurável.

## Escopo
**Dentro**
- `RegisterHotKey` numa janela de mensagens (`HwndSource` oculto) com `MOD_NOREPEAT`.
- Comportamento do atalho:
  - Borda oculta → liga a borda manual no **monitor onde está o cursor** (escolha rápida e previsível).
  - Borda manual visível → desliga.
  - Borda automática visível → oculta para esta sessão de compartilhamento.
- Campo de captura de atalho nas Configurações (pressionar a combinação desejada).
- Falha ao registrar (atalho já em uso por outro app) → aviso nas Configurações e na bandeja, sem quebrar o app.
- Opção "Sem atalho".

**Fora**
- Atalho para mostrar/ocultar o ícone (ATV-33).

## Tarefas
- [ ] Serviço genérico `IHotkeyService.Register(id, gesture, callback)`, reaproveitável na ATV-33.
- [ ] Parser e formatação de `"Ctrl+Alt+B"`.
- [ ] Re-registrar ao alterar a configuração; `UnregisterHotKey` ao sair.
- [ ] Bloquear combinações reservadas (ex.: só uma tecla sem modificador, `Win+L`).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| H1 | `Ctrl+Alt+B` com o cursor no monitor 2 | Borda manual no monitor 2 (T28) |
| H2 | `Ctrl+Alt+B` de novo | Borda desligada (T28) |
| H3 | Atalho pressionado com outro app em foco | Funciona; o foco não muda |
| H4 | Trocar para `Ctrl+Shift+F12` | Novo atalho funciona; o antigo não |
| H5 | Escolher um atalho já usado por outro app | Aviso claro; app continua funcionando |
| H6 | Manter a tecla pressionada | Um único disparo (`MOD_NOREPEAT`) |
| H7 | "Sem atalho" | Nenhum atalho registrado |

### DEVE
- Funcionar com qualquer app em foco.
- Informar quando o atalho não puder ser registrado.
- Liberar o atalho ao sair do app.

### NÃO DEVE
- Usar *hook* de teclado de baixo nível (`WH_KEYBOARD_LL`) — parece *keylogger* para antivírus (riscos, seção 10).
- Registrar combinações sem modificador.
- Roubar o foco ao disparar.

### Resultado esperado
O usuário liga e desliga a borda com um atalho, sem tirar as mãos do teclado e sem interferir em outros apps.

## Definição de pronto
- [ ] H1–H7 aprovados.
