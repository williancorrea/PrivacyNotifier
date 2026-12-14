# ATV-21 — Lista de apps ignorados

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Baixa |
| Estimativa | 0,5–1 dia |
| Requisitos | RF12 |
| Seções da análise | 3.1 (RF12), 7.2 (agregador aplica a lista), 8.1 (`ignoredApps`) |
| Depende de | ATV-09, ATV-19 |

## Objetivo
Permitir que o usuário deixe de receber **toasts** de apps em que confia (ex.: Teams), sem perder a indicação visual de que o dispositivo está em uso.

## Escopo
**Dentro**
- `ignoredApps`: lista de `AppId` normalizados (+ nome de exibição para a UI).
- Adicionar à lista:
  - pelo painel do ícone (botão direito num app → "Não notificar para este app");
  - pela janela de Configurações (escolher entre os apps já vistos na sessão ou procurar um `.exe`).
- Remover da lista nas Configurações.
- **Decisão de comportamento** (registrar no código e no "Sobre"):
  - App ignorado **não gera toast**;
  - App ignorado **continua** acendendo o ícone flutuante, mas com visual atenuado? → **Recomendação:** continua aparecendo normalmente no ícone e no painel (marcado como "ignorado"). Esconder o uso por completo contraria o propósito de um indicador de privacidade.

**Fora**
- Ignorar por dispositivo (ex.: ignorar só o microfone do Teams) — pode entrar depois.

## Tarefas
- [ ] Aplicar a lista no agregador (marcar `IsIgnored` em `DeviceUsage`).
- [ ] `NotificationService` pula apps ignorados.
- [ ] UI de lista nas Configurações e no menu do painel.
- [ ] Testes unitários do filtro.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| L1 | Ignorar o Teams e iniciar chamada | Sem toast; ícone aparece; painel mostra "Teams (ignorado)" |
| L2 | Discord (não ignorado) usa o microfone ao mesmo tempo | Toast do Discord normalmente |
| L3 | Remover o Teams da lista | Toasts voltam |
| L4 | Reiniciar o app | Lista mantida |
| L5 | Caminho do app com maiúsculas diferentes | Continua reconhecido como ignorado |

### DEVE
- Suprimir toasts dos apps ignorados.
- Manter a indicação visual do uso, mesmo de apps ignorados.
- Persistir a lista.

### NÃO DEVE
- Esconder do usuário que um dispositivo está em uso.
- Ignorar outros apps por engano (comparação exata do `AppId` normalizado).
- Ignorar um navegador inteiro sem avisar que isso vale para **todas** as abas/sites.

### Resultado esperado
O usuário silencia os apps em que confia e continua sendo avisado sobre todos os outros, sem perder a visibilidade do uso.

## Definição de pronto
- [ ] L1–L5 aprovados.
