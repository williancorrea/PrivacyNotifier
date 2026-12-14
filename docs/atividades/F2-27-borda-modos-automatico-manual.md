# ATV-27 — Borda: modo automático, modo manual e escolha de monitor por toast

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 1,5 dia |
| Requisitos | RF15, RF16, RF18 |
| Seções da análise | 5.5 (menu "Mostrar borda"), 5.6.1, 5.6.3 (alvo padrão), 8.1 (`shareBorder`) |
| Depende de | ATV-24, ATV-25, ATV-26 |

## Objetivo
Orquestrar quando a borda aparece e onde: automaticamente quando a captura é detectada (no alvo padrão, com toast para restringir o monitor) e manualmente quando o usuário escolhe monitor, janela ou área.

## Escopo
**Dentro**
- `ShareBorderController` com dois modos:
  - **Automático** (`shareBorder.enabled && autoDetect`): `Screen` ativo → mostrar no alvo padrão (`AllMonitors` | `PrimaryMonitor` | `SpecificMonitor`); fim da captura → ocultar após ~1 s.
  - **Manual**: fica até o usuário desligar (bandeja, atalho, etiqueta) ou a janela-alvo fechar.
  - Manual tem prioridade sobre automático enquanto estiver ligado.
- Toast quando o automático usar "todos os monitores" e houver mais de um: *"Tela sendo compartilhada pelo Zoom. Qual monitor?"* com um botão por monitor (máx. 3–4 botões; "Todos" incluso) → restringe a borda só nesta sessão de compartilhamento.
- Menu da bandeja e do ícone: **Mostrar borda de compartilhamento** → Monitor ▸ (lista), Janela…, Área…, Ocultar borda.
- `specificMonitor` salvo pelo *device name*; se não existir, cair para `AllMonitors`.
- Etiqueta com o nome do app detectado (automático) ou "Compartilhando" (manual).

**Fora**
- Atalho de teclado (ATV-28), perfis de app (ATV-31).

## Tarefas
- [ ] Implementar o controlador e a máquina de estados (Oculta, Automática, Manual).
- [ ] Toast com botões (ativação em segundo plano tratada pelo `ToastNotificationManagerCompat.OnActivated`).
- [ ] Itens de menu na bandeja e no botão direito do ícone.
- [ ] Testes unitários do controlador com alvo e detector falsos.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| Z1 | Meet: compartilhar tela inteira (padrão "todos os monitores") | Borda em todos os monitores; etiqueta "Compartilhando — Chrome" (T21) |
| Z2 | Escolher "Monitor 2" no toast | Borda só no monitor 2 |
| Z3 | Parar o compartilhamento | Borda some em ~1 s |
| Z4 | Bandeja → Mostrar borda → Janela… e clicar numa janela | Borda manual na janela |
| Z5 | Com borda manual, iniciar e parar uma captura detectada | Borda manual permanece |
| Z6 | Clicar na etiqueta | Borda oculta |
| Z7 | `autoDetect=false` e compartilhar a tela | Nenhuma borda automática |
| Z8 | `specificMonitor` desconectado | Cai para "todos os monitores" |
| Z9 | Só um monitor | Sem toast de escolha |

### DEVE
- Mostrar a borda automaticamente nos casos detectáveis, no alvo padrão configurado.
- Permitir restringir o monitor pelo toast.
- Permitir ligar a borda manualmente para monitor, janela ou área.
- Dar prioridade ao modo manual.

### NÃO DEVE
- Ocultar uma borda manual por causa do fim de uma captura automática.
- Mostrar o toast de escolha quando só há um monitor.
- Ligar a borda automática com `shareBorder.enabled` ou `autoDetect` desligados.
- Deixar a borda ligada depois que a janela-alvo fechou.

### Resultado esperado
Ao compartilhar a tela, o usuário vê imediatamente uma moldura indicando o que está sendo exibido, pode corrigir o monitor com um clique e consegue usar o modo manual em qualquer app.

## Definição de pronto
- [ ] Z1–Z9 aprovados.
