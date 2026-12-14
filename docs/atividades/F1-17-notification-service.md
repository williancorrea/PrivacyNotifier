# ATV-17 — `NotificationService`: notificações toast

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Média |
| Estimativa | 0,5–1 dia |
| Requisitos | RF08, RF09 (pausar), RNF03 |
| Seções da análise | 6.1 (Microsoft.Toolkit.Uwp.Notifications), 7.2, 8.1 (`notifyOnStart`, `notifyOnStop`) |
| Depende de | ATV-09, ATV-10 |

## Objetivo
Avisar com uma notificação do Windows quando um app começa (e, opcionalmente, termina) a usar a câmera ou o microfone — útil principalmente quando o ícone flutuante não é visível (jogos em tela cheia exclusiva, 5.3).

## Escopo
**Dentro**
- Toast no início de uso, por app: "Câmera em uso: Microsoft Teams".
- Toast opcional no fim de uso (`notifyOnStop`, desligado por padrão).
- Agrupamento: câmera + microfone do mesmo app ao mesmo tempo → um único toast ("Câmera e microfone em uso: Teams").
- Respeitar "Pausar notificações" (bandeja) e, na Fase 2, a lista de ignorados.
- Não notificar na leitura inicial do `--autostart`? **Decisão**: notificar usos já em andamento só se começaram após o logon — documentar a escolha.
- Limpar os toasts do app do Centro de Notificações quando o uso termina (opcional, `ToastNotificationManagerCompat.History`).
- Remover registro de notificações (`ToastNotificationManagerCompat.Uninstall()`) no desinstalador (ATV-29).

**Fora**
- Som opcional (risco "ícone escondido por jogo" — pode entrar na Fase 2).

## Tarefas
- [ ] Referenciar `Microsoft.Toolkit.Uwp.Notifications` (exige TFM `net10.0-windows10.0.19041.0`, já definido na ATV-03).
- [ ] Montar os toasts com textos de recursos.
- [ ] Lógica de agrupamento por app numa janela curta (~500 ms).
- [ ] Ligar ao `StateChanged` (`started`/`stopped`).
- [ ] Ação "Abrir configurações de privacidade" no toast (opcional).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| N1 | Abrir o app Câmera | Toast "Câmera em uso: Câmera" (T01) |
| N2 | Chamada no Teams com câmera e mic | Um único toast agrupado |
| N3 | Encerrar o uso com `notifyOnStop=false` | Sem toast |
| N4 | Encerrar o uso com `notifyOnStop=true` | Toast "Câmera liberada: Teams" |
| N5 | "Pausar notificações" ligado | Nenhum toast; ícone flutuante normal |
| N6 | Modo "Não perturbe"/foco do Windows ligado | Comportamento padrão do Windows respeitado |
| N7 | Microfone abre e fecha 5× em 10 s | No máximo um toast por app (sem spam) |
| N8 | Monitorar a rede (Resource Monitor) | Nenhuma conexão do app |

### DEVE
- Notificar o início de uso com o nome amigável do app.
- Agrupar câmera e microfone do mesmo app.
- Respeitar a pausa de notificações e as configurações `notifyOnStart`/`notifyOnStop`.
- Evitar repetição de toasts para o mesmo app em sequência rápida.

### NÃO DEVE
- Mostrar toast de "app iniciado" no logon.
- Contornar o modo "Não perturbe" do Windows.
- Gerar uma notificação por evento bruto dos provedores (só por transição do agregador).
- Fazer qualquer chamada de rede.

### Resultado esperado
Toasts claros, sem excesso, que avisam o usuário mesmo quando o ícone flutuante não está à vista.

## Definição de pronto
- [ ] N1–N8 aprovados.
