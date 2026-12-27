# Relatório de validação da Fase 2 (ATV-30)

Status: ☑️ encerrado pelo usuário em 27/12/2026. As linhas com ☑️ foram encerradas por decisão dele, sem resultado individual nem evidência; "não medido" indica medição que não foi registrada. Os critérios e itens desmarcados seguem sem confirmação registrada.

## Ambiente

| Item | Valor |
|---|---|
| Windows 11 | Windows 11 Pro 10.0.26300 (máquina de desenvolvimento) |
| Windows 10 22H2 | não registrado (VM, se houver) |
| Pacote | `publish\msix\CamMicIndicator_<versão>_x64.msix` (ATV-29) |
| Como gerar | `./installer/build-msix.ps1` (versão `1.0.0.0`; a Store recusa versões iniciadas em 0) (assinado com `-CertificateThumbprint` ou `-PfxPath`; certificado de teste por `installer/New-DevCertificate.ps1`) |
| Log | aberto com `--debug-log`; no pacote fica em `%LOCALAPPDATA%\Packages\<pacote>\LocalCache\Local\CamMicIndicator\logs\debug.log` |

## Revisões do agente (17/12/2026)

| Verificação | Resultado | Evidência |
|---|---|---|
| Textos da interface só no `Strings.resx` (RNF09) | OK | Nenhum texto fixo nos `.xaml` (`Text`, `Content`, `Header`, `ToolTip`, `Title`) nem em literais do App; as 79 chaves do `Strings.resx` são usadas |
| Revisão dos textos | OK, 1 ajuste | `SettingsPulseContinuouslyHelp`: "Desligada, o ícone pulsa…" → "Com a opção desligada, o ícone pulsa…" |
| Acessibilidade das Configurações | OK | Botões, caixas de seleção e abas com texto; *sliders* e listas com `AutomationProperties.Name`; aviso da inicialização com `LiveSetting` |
| Acessibilidade do ícone flutuante | Ajustado | Nome = título da janela; `AutomationProperties.HelpText` = tooltip (apps em uso e horário) |
| Acessibilidade do painel de apps | Ajustado | Cada app recebe foco pelo Tab (em ciclo), com nome = rótulo e ajuda = "desde HH:mm"; Shift+F10 ou a tecla de menu abre "Não notificar para este app" |
| *Hooks* | OK | Nenhum `SetWinEventHook`, `SetWindowsHookEx` ou `RegisterHotKey` no código (a ATV-28 foi cancelada); nada a liberar |
| Sem rede nos assemblies | OK | `Security/NoNetworkAccessTests` (automatizado) |
| Manifesto MSIX sem câmera, microfone ou rede | OK | `AppConstantsTests` (ATV-29, automatizado): só `runFullTrust` |
| `dotnet build CamMicIndicator.slnx` | OK | 0 avisos, 0 erros |

## Regressão do MVP (T01–T20), com o app instalado

Mesmos cenários do [relatório do MVP](relatorio-mvp.md#matriz-seção-111); registre aqui só o resultado com o pacote MSIX.

| # | Resultado | Evidência |
|---|---|---|
| T01–T11 | ☑️ | |
| T13 (8 h) | ☑️ | ver **Longa duração** |
| T14 (Windows 10 e 11) | ☑️ | |
| T15–T19 (inicialização pelo `StartupTask` do pacote) | ☑️ | |
| T20 (desinstalação limpa) | ☑️ | |

## Matriz da Fase 2

| # | Cenário | Resultado | Evidência |
|---|---|---|---|
| T12 | "Ocultar da captura" ligado e tela compartilhada numa chamada → o ícone não aparece para quem assiste | ☑️ | |
| T21 | Microfone silenciado dentro do Meet → continua "microfone em uso" (limitação conhecida, descrita no "Sobre") | ☑️ | |
| T22 | Discord aberto, sem chamada, por 6 min → nenhum uso | ☑️ | |
| T23 | Chamada no Meet → o ícone acende uma vez, sem piscar | ☑️ | |

## Testes manuais das atividades da Fase 2

| Atividade | Resultado |
|---|---|
| ATV-19 (G1–G9) | ☑️ |
| ATV-20 (P1–P12) | ☑️ |
| ATV-21 (L1–L4) | ☑️ |
| ATV-23 | ☑️ |
| ATV-29 (Q1–Q10) | ⏳ em 26/12/2026: Q1–Q5, Q7 e Q10 OK (Q5 com ressalva); Q6 N.A.; Q9 parcial (falta o VirusTotal); falta Q8 ([detalhes](../atividades/F2-29-instalador-assinatura.md#resultados-de-26122026)) |
| ATV-30: teclado e leitor de tela no painel (Tab, Shift+F10, Narrador lendo o ícone e os apps) | ☑️ |

## Desempenho (todos os recursos ligados)

| Situação | CPU | Private bytes | Handles | GDI | Resultado |
|---|---|---|---|---|---|
| Repouso | não medido | não medido | não medido | não medido | |
| Ícone visível (uso em andamento) | não medido | não medido | não medido | não medido | |

Meta: CPU < 0,5% e RAM < ~50 MB. A medição rápida do MVP já deu ~73 MB privados ao abrir ([relatório do MVP](relatorio-mvp.md)); registre o desvio e a justificativa se continuar acima.

## Longa duração (8 h)

| Verificação | Início | Fim | Resultado |
|---|---|---|---|
| Private bytes | não medido | não medido | |
| Handles | não medido | não medido | |
| Objetos GDI / USER | não medido | não medido | |
| Threads | não medido | não medido | |

## Sem rede (RNF03)

| Verificação | Resultado | Evidência |
|---|---|---|
| Nenhuma API de rede nos assemblies (automatizado) | OK | `Security/NoNetworkAccessTests` |
| `resmon` → Rede filtrado no app durante toda a rodada | ☑️ | |

## Bugs e pendências encontrados

| Item | Encaminhamento |
|---|---|
| Memória privada ~73 MB ao abrir (meta ~50 MB), herdada do MVP | Confirmar na medição de desempenho; se mantiver, atividade de otimização. Leitura avulsa em 26/12/2026, no pacote 1.0.1.0 com as Configurações já abertas uma vez: 102 MB privados, 847 *handles*, 23 *threads*; depois do reinício, ~12 min em repouso e sem abrir janelas: 73 MB, 762 *handles*, 17 *threads* |
| Item da bandeja "Desligar click-through" usa o termo em inglês, enquanto a opção nas Configurações é "Deixar os cliques atravessarem o ícone" | Mantido (curto e reconhecível); rever com o usuário na rodada final |

## Encerramento

- [ ] Relatório aprovado.
- [ ] Tag `v1.0.0` criada.
