# Atividades de implementação — CamMic Indicator

Atividades derivadas de [`docs/Analise.md`](../Analise.md). Cada arquivo traz objetivo, escopo, tarefas, notas técnicas e uma **Fase de teste** com:

- **DEVE** — comportamentos obrigatórios para a atividade ser aceita;
- **NÃO DEVE** — comportamentos proibidos (regressões, violações de privacidade, de desempenho ou de UX);
- **Resultado esperado** — o que existe e funciona ao final.

Quando a atividade tem cenários que dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual, o arquivo termina com a seção **Testes manuais**: preparação, sequência a seguir na ordem e o status de cada teste (⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica). Esses testes são feitos pelo usuário e ficam **todos adiados para o fim do projeto** (pedido do usuário, 15/12/2026): não bloqueiam a Etapa 2 nem o commit da atividade; a seção continua no arquivo como roteiro da rodada final. Atividades sem essa seção (ex.: ATV-04, 09 e 10) são validadas só com testes automatizados.

Antes de deixar um cenário como teste manual, verifique se ele pode virar um **teste de integração** automatizado (`[Trait("Category", "Integration")]`) contra arquivos, pacotes, registro ou APIs reais do Windows. O teste termina sem verificar nada quando o recurso não existe na máquina (ex.: Windows Server do CI). Fica manual só o que exige uma pessoa: usar a câmera ou o microfone, um app real em uso, reiniciar o Windows ou conferir algo na tela (ex.: ATV-08).

Prefixo do arquivo = fase (`F0`, `F1`, `F2`, `F3`) + número da atividade (`ATV-xx`).

---

## Fase 0 — Prova de conceito

| ATV | Atividade | Depende de |
|---|---|---|
| 01 | [PoC: detecção de câmera e microfone](F0-01-poc-deteccao-camera-microfone.md) | — |
| 02 | [PoC: detecção de captura de tela](F0-02-poc-deteccao-captura-tela.md) | 01 |

> **Portão:** a ATV-01 deu **no-go** para o registro (ele parou de ser atualizado nas builds recentes do Windows). A PoC `tools/PocLiveDetection` validou as novas fontes: Media Foundation para a câmera e WASAPI para o microfone ([resultado](../poc/resultado-deteccao-tempo-real.md)). A Fase 1 segue com elas.

## Fase 1 — MVP

| ATV | Atividade | Depende de |
|---|---|---|
| 03 | [Estrutura da solução e infraestrutura](F1-03-estrutura-solucao.md) | 01 |
| 04 | [Modelo de domínio e contratos](F1-04-modelo-dominio-contratos.md) | 03 |
| 05 | [CameraSensorProvider (Media Foundation)](F1-05-camera-sensor-provider.md) | 04 |
| 06 | [AudioSessionProvider (WASAPI)](F1-06-audio-session-provider.md) | 04 |
| 07 | [ProcessResolver](F1-07-process-resolver.md) | 04 |
| 08 | [AppInfoResolver](F1-08-app-info-resolver.md) | 04 |
| 09 | [UsageStateAggregator e máquina de estados](F1-09-usage-state-aggregator.md) | 04, 05, 06, 07, 08 |
| 10 | [SettingsService](F1-10-settings-service.md) | 03 |
| 11 | [Janela flutuante — base](F1-11-janela-flutuante-base.md) | 03 |
| 12 | [Ícone — estados visuais](F1-12-icone-estados-visuais.md) | 09, 11 |
| 13 | [Ícone — arrastar e posição](F1-13-icone-arrastar-posicao.md) | 10, 11 |
| 14 | [Ícone — tooltip e interações](F1-14-icone-tooltip-interacoes.md) | 08, 12, 13 |
| 15 | [Bandeja (TrayIcon)](F1-15-tray-icon.md) | 03, 09 |
| 16 | [StartupService e `--autostart`](F1-16-startup-service.md) | 03, 10 |
| 17 | [NotificationService (toasts)](F1-17-notification-service.md) | 09, 10 |
| 18 | [Integração e validação do MVP](F1-18-validacao-mvp.md) | 03–17 |

## Fase 2 — Polimento

| ATV | Atividade | Depende de |
|---|---|---|
| 19 | [Janela de Configurações](F2-19-janela-configuracoes.md) | 10, 16, 18 |
| 20 | [Personalização do ícone](F2-20-personalizacao-icone.md) | 12, 19 |
| 21 | [Apps ignorados](F2-21-apps-ignorados.md) | 09, 19 |
| 22 | ~~[AudioSessionProvider (WASAPI)](F2-22-audio-session-provider.md)~~ — cancelada, absorvida pela ATV-06 | — |
| 23 | [Ícones dos apps no painel](F2-23-icones-apps-painel.md) | 08, 14 |
| 24 | ~~[Detecção de compartilhamento de tela](F2-24-deteccao-compartilhamento-tela.md)~~ — cancelada, tela fora do escopo | — |
| 25 | ~~[ShareBorderOverlay (4 faixas)](F2-25-share-border-overlay.md)~~ — cancelada, borda fora do escopo | — |
| 26 | ~~[ShareTargetTracker e seleção de área/janela](F2-26-share-target-tracker.md)~~ — cancelada, borda fora do escopo | — |
| 27 | ~~[Borda — modos automático e manual](F2-27-borda-modos-automatico-manual.md)~~ — cancelada, borda fora do escopo | — |
| 28 | ~~[HotkeyService](F2-28-hotkey-service.md)~~ — cancelada; o serviço passou para a ATV-34, também cancelada | — |
| 29 | [Instalador (MSIX) e assinatura](F2-29-instalador-assinatura.md) | 16, 18 |
| 30 | [Integração e validação da Fase 2](F2-30-validacao-fase2.md) | 19, 20, 21, 23, 29 |

## Fase 3 — Extras (opcional)

| ATV | Atividade | Depende de |
|---|---|---|
| 31 | [Histórico local opcional](F3-31-historico-local.md) | 09, 19 |
| 32 | ~~[Perfis de app para a borda](F3-32-perfis-app-borda.md)~~ — cancelada, borda fora do escopo | — |
| 33 | ~~[Monitorar localização](F3-33-sensor-localizacao.md)~~ — cancelada, decisão do usuário (18/12/2026) | — |
| 34 | ~~[HotkeyService e atalho para mostrar/ocultar o ícone](F3-34-atalho-mostrar-ocultar-icone.md)~~ — cancelada, decisão do usuário (18/12/2026) | — |
| 35 | [Internacionalização](F3-35-internacionalizacao.md) | 03, 30 |
| 36 | [Forçar o encerramento do app em uso](F3-36-encerrar-app-em-uso.md) | 07, 09, 14, 21 |

---

## Trilhas que podem andar em paralelo (Fase 1)

Depois da ATV-04:

- **Detecção:** 05, 06, 07 e 08 em paralelo (todas dependem só da ATV-04; a 05 e a 06 usam um `IProcessInspector` falso até a 07 ficar pronta).
- **UI:** 11 → 13 (a 12 espera o agregador).
- **Serviços:** 10 → 16; 15 e 17 entram quando o 09 estiver pronto.

---

## Pontos de atenção encontrados na análise

Itens que a análise deixa implícitos ou em conflito. Já estão tratados nas atividades indicadas, mas valem uma decisão consciente:

1. **Máquina de estados** (7.3): o diagrama cobre câmera e microfone. O estado foi modelado como *flags* para comportar outro sensor no futuro (ex.: localização) (ATV-04, ATV-09).
2. **Debounce × latência** (RNF05 × 7.2): um *debounce* de 300 ms no início e ~1 s no fim. O atraso do fim não pode valer para o início, senão o RNF05 (< 1 s) fica apertado (ATV-09).
3. **`Process.MainModule` na resolução do PID** (4.5): lança exceção para processos elevados quando o app roda sem admin. Trocado por `QueryFullProcessImageName`, e a política passou a ser "acesso negado = manter o uso" (ATV-07).
4. **Kill → ícone some** (7.4 diz ~1 s, T07 diz ~5 s): se o Windows não avisar sozinho quando um app encerrado à força libera o dispositivo, quem detecta é a leitura de segurança. O valor realista é ≤ 5 s (ATV-06, ATV-07).
5. **`WDA_EXCLUDEFROMCAPTURE` × RNF06**: a análise aceita o Windows 10 1903, mas esse recurso exige o 2004. Nas versões antigas a opção fica desabilitada; **não** usar `WDA_MONITOR` (ATV-20).
6. **Toasts**: exigem TFM `net10.0-windows10.0.19041.0` (ATV-03, ATV-17). No pacote MSIX (ATV-29), a identidade vem do pacote e o Windows limpa o registro na desinstalação; os ícones dos toasts ficam na pasta local do pacote (`ms-appdata:///local/`).
7. **JSON com comentários** (8.1): o exemplo usa `//`, que não é JSON válido. O leitor ignora comentários e o app grava sem eles (ATV-10).
8. ~~**Padrões diferentes para a captura** (ícone × borda)~~: resolvido com a remoção da borda em 14/12/2026.
9. **Apps ignorados** (RF12): a recomendação é suprimir **só o toast** e manter o ícone aceso. Esconder o uso contraria o propósito do app (ATV-21).
10. **Toast no logon**: decidir se usos já em andamento na leitura inicial do `--autostart` geram toast (ATV-17).
11. **Nome do produto**: "CamMic Indicator", definitivo desde 26/12/2026 (o repositório se chama *PrivacyNotifier*). Ele está centralizado em `AppConstants` porque aparece na chave `Run`, no mutex, na pasta `%APPDATA%` e no instalador (ATV-03).
12. **Atalho global**: usar `RegisterHotKey`, nunca *hook* de teclado de baixo nível, que antivírus tratam como *keylogger* (regra mantida, embora a ATV-34, única que usaria atalho, tenha sido cancelada).
13. **Encerrar o app em uso**: só com confirmação, sem administrador (processos elevados dão acesso negado) e conferindo a hora de início do PID; nunca o próprio app nem processos críticos do sistema (ATV-36).
