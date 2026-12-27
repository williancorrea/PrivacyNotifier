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
- Toast no início de uso, por app: "Câmera em uso: Microsoft Teams". Desligado por padrão (`notifyOnStart` = `false`, decisão do usuário em 15/12/2026): o ícone flutuante e a bandeja já mostram o uso; quem quiser os toasts os liga.
- Toast opcional no fim de uso (`notifyOnStop`, desligado por padrão).
- Agrupamento: câmera + microfone do mesmo app ao mesmo tempo → um único toast ("Câmera e microfone em uso: Teams").
- Respeitar "Pausar notificações" (bandeja) e, na Fase 2, a lista de ignorados.
- Não notificar na leitura inicial do `--autostart`? **Decisão** (15/12/2026): com `--autostart`, os usos achados na leitura inicial começaram junto com o logon e não geram toast (o ícone flutuante os mostra); aberto pelo usuário, o app anuncia os usos já em andamento, porque começaram depois do logon. Inícios posteriores sempre geram toast. **Correção** (26/12/2026, achada no T16 da ATV-18): o primeiro relatório da câmera chega vazio e o real vem logo depois da leitura inicial, então os usos publicados até 2 s depois dela (`DefaultLogonSettleTime`) também contam como em andamento no logon. Efeito colateral aceito: um uso que comece de fato nesses 2 s também não gera toast (o ícone o mostra).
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
- [x] N1–N8 encerrados. Decisão do usuário em 27/12/2026.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Os toasts vêm desligados por padrão: com o app fechado, confira `"notifyOnStart": true` em `%APPDATA%\CamMicIndicator\settings.json` (o app só lê o arquivo ao abrir; até a ATV-19 não há tela de configurações).
- Compile e abra o app. Confira em **Configurações → Sistema → Notificações** que as notificações do app estão permitidas.

### Sequência
1. **N1 — Toast de início** ☑️ adiado para a ATV-18 (testes reais no fim do projeto; a lógica está nos testes automatizados): abra o app Câmera. Esperado: toast "Câmera em uso: Câmera". Feche a Câmera.
2. **N3 — Fim sem toast** ✅ (automatizado em `NotificationServiceTests`, 15/12/2026): com `notifyOnStop=false` (padrão), confira que fechar a Câmera no passo 1 não gerou toast.
3. **N4 — Fim com toast** ☑️ adiado para a ATV-18 (a lógica está nos testes automatizados): ligue `notifyOnStop` (no `settings.json` ou nas Configurações), abra e feche a Câmera. Esperado: toast "Câmera liberada: Câmera". Desligue ao final.
4. **N2 — Toast agrupado** ✅ (15/12/2026, Meet no Chrome: "Câmera e microfone em uso: Google Chrome (aba do navegador)"): entre numa chamada (Teams ou Meet) com câmera e microfone. Esperado: um único toast para os dois.
5. **N7 — Sem spam** ✅ (automatizado: 5 ciclos em 10 s geram um único toast, 15/12/2026): no Gravador de Som, inicie e pare a gravação 5 vezes em 10 s. Esperado: no máximo um toast do app.
6. **N5 — Pausar notificações** ✅ (automatizado: toast descartado com a pausa ligada, 15/12/2026): ligue **Pausar notificações** na bandeja e grave de novo. Esperado: nenhum toast; ícone flutuante normal. Desligue ao final.
7. **N6 — Não perturbe** ☑️ adiado para a ATV-18 (comportamento do Windows; não automatizável): ligue **Não perturbe** em **Configurações → Sistema → Notificações** e abra a Câmera. Esperado: o comportamento do Windows é respeitado (toast vai direto para a central). Desligue ao final.
8. **N8 — Sem rede** ✅ automatizado em `Security/NoNetworkAccessTests` (os assemblies do Core e do App não referenciam nenhuma API de rede) e conferido com o app aberto por 30 min sem conexões (15/12/2026); a conferência com uso real entra no bloco "Sem rede" da ATV-18. Passos originais: abra o **Monitor de Recursos** (`resmon`) → aba **Rede**, filtre `CamMicIndicator.exe` e repita os passos 1 e 4. Esperado: nenhuma conexão do app.
