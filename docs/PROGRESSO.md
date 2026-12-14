# Progresso do projeto

Arquivo para retomar o trabalho numa sessão nova, sem o histórico do chat. **Atualize-o ao concluir cada etapa de uma atividade e antes de cada commit.**

Última atualização: 14/12/2026 (ATV-05, Etapa 2).

## Como retomar

1. Leia o [`AGENTS.md`](../AGENTS.md) (regras do projeto e fluxo em duas etapas) e este arquivo.
2. Veja a seção **Em andamento**: ela diz a atividade atual, a etapa e o próximo passo.
3. Abra o arquivo da atividade em [`docs/atividades/`](atividades/README.md) e siga o escopo, a Fase de teste e a seção **Testes manuais** (se houver).
4. Confira o estado do repositório com `git status` e `git log --oneline -5`, e compile com `dotnet build CamMicIndicator.slnx`.

Fluxo de cada atividade (detalhes no `AGENTS.md`):
**Etapa 1** implementação (só `dotnet build`) → **testes manuais** pelo usuário, se a atividade tiver a seção → pergunta "Posso gerar os testes?" → **Etapa 2** testes automatizados (Sonnet) e cobertura → pergunta "Posso realizar o commit?" → commit (sem push, sem co-author).

## Em andamento

**ATV-05 — `CameraSensorProvider` (Media Foundation)** — Etapas 1 e 2 concluídas; aguardando a confirmação do commit.

- Testes manuais C1–C6 aprovados pelo usuário em 14/12/2026 (detalhes na seção *Testes manuais* da atividade); C7 coberto pelo teste de integração.
- Testes automatizados: 175 no total (56 novos), 3 execuções seguidas sem falha. Cobertura: 100% em `CameraSensorProvider`, `ProcessUsages`, `ReferenceCountedStartup` e `AppIds`; geral 99,1% de linhas e 99% de branches (só o `SingleInstanceGuard` abaixo, pendência antiga).
- Próximo passo: commit da ATV-05; depois escolher a próxima atividade com o usuário (06, 07, 08, 10 ou 11).
- Criado na ATV-05:
  - `src/CamMicIndicator.Core/Detection/Camera/`: `CameraSensorProvider`, `ICameraActivitySource` + `CameraReport`/`CameraProcess`, `MediaFoundationCameraSource` (COM, `[ExcludeFromCodeCoverage]`).
  - `src/CamMicIndicator.Core/Interop/`: `ReferenceCountedStartup` e `MediaFoundationRuntime`.
  - `src/CamMicIndicator.Core/Detection/ProcessUsages.cs` e `AppIds.ForProtectedProcess` (`pid:<n>`), para reaproveitar na ATV-06.
  - `src/CamMicIndicator.Core/Platform/ProcessInspector.cs`: versão mínima do inspetor real (antecipada da ATV-07, com o aval do usuário).
  - `Core` passou a usar o CsWin32 (`NativeMethods.txt`/`.json`) e `AllowUnsafeBlocks`.
  - `App.xaml.cs` inicia o provedor da câmera; os usos só vão para o log até a ATV-09/12.
  - `tests/CamMicIndicator.Core.Tests/`: `Detection/Camera/CameraSensorProviderTests`, `MediaFoundationCameraSourceIntegrationTests` (C7, `Category=Integration`), `Detection/ProcessUsagesTests`, `Interop/ReferenceCountedStartupTests`, e os dublês `FakeCameraActivitySource`, `FakeProcessInspector` e `ManualTimeProvider`.

## Situação das atividades

| ATV | Situação | Commit |
|---|---|---|
| 01 | ✅ Concluída — **no-go** para o registro (congelado); substituído por Media Foundation + WASAPI | `765e73e`, `8575634`, `73ba6b5` |
| 02 | ✅ Concluída — **no-go**; compartilhamento de tela e borda removidos do escopo | `ff74acf` |
| 03 | ✅ Concluída — estrutura, instância única, argumentos, log, CI; 53 testes (100% branches) | `5631918` |
| 04 | ✅ Concluída — domínio, contrato `IDeviceUsageProvider`, `IRegistryReader`, `IProcessInspector`; 119 testes no total | "ATV-04: adiciona o modelo de domínio e os contratos" |
| 05 | ✅ Concluída — câmera por Media Foundation; testes manuais C1–C6 aprovados; 175 testes no total | (pendente) |
| 06–18 | ⏳ Pendentes (Fase 1 — MVP) | — |
| 19–21, 23, 29, 30 | ⏳ Pendentes (Fase 2) | — |
| 22, 24–28, 32 | ❌ Canceladas | — |
| 31, 33–35 | ⏳ Pendentes (Fase 3, opcional) | — |

Depois da ATV-04, podem andar em paralelo: 05, 06, 07 e 08 (detecção); 10 → 16 (serviços); 11 → 13 (UI). Ver o [índice](atividades/README.md#trilhas-que-podem-andar-em-paralelo-fase-1).

## Decisões tomadas (não rediscutir sem motivo novo)

| Data | Decisão | Onde está |
|---|---|---|
| 14/12/2026 | Fontes de detecção: câmera por Media Foundation (`IMFSensorActivityMonitor`, só `streaming=TRUE`), microfone por sessões WASAPI ativas (sem "Sons do sistema"). Registro `ConsentStore` descartado | Análise 4.1–4.3; [resultado](poc/resultado-deteccao-tempo-real.md) |
| 14/12/2026 | Compartilhamento de tela e borda fora do escopo (RF15–RF18 removidos); RF13 (ocultar o ícone de capturas) continua | Análise 4.7 |
| 14/12/2026 | TFM `net10.0-windows10.0.19041.0` com `SupportedOSPlatformVersion` 10.0.18362.0 (exigência do CA1416 nas APIs de MF) | `*.csproj` |
| 14/12/2026 | Instância única: mutex `Local\CamMicIndicator.SingleInstance` + *named pipe* `CurrentUserOnly` com o comando `show-settings` | `SingleInstanceGuard` |
| 14/12/2026 | Log de depuração ligado pelo argumento `--debug-log` (desligado por padrão), em `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log` | `AppArguments`, `FileDebugLog` |
| 14/12/2026 | Relógio e temporizadores pelo `TimeProvider` do .NET, sem `IClock` próprio | ATV-04 |
| 14/12/2026 | Testes manuais (hardware, apps reais, conferência visual) ficam na seção **Testes manuais** de cada atividade e precisam estar concluídos antes de gerar os testes automatizados | `AGENTS.md`, [índice](atividades/README.md) |
| 14/12/2026 | Testes automatizados gerados pelo modelo Sonnet | `AGENTS.md` |
| 14/12/2026 | `ProcessInspector` real em versão mínima já na ATV-05 (caminho, horário de criação, rodando), para os testes manuais mostrarem o executável; a ATV-07 completa | `Platform/ProcessInspector.cs` |
| 14/12/2026 | Processo vivo mas inacessível mantém o uso com `AppId` `pid:<n>` | `ProcessUsages`, `AppIds.ForProtectedProcess` |
| 14/12/2026 | `Stop()` de um provedor dispara `UsageChanged` com a lista vazia (na thread de quem chamou) quando havia usos | `CameraSensorProvider` |

## Pendências conhecidas

- `tools/PocDetection.Tests`: o `ConsentStoreLocationTests` ainda espera 2 capacidades (a PoC passou a ter 4). A PoC é descartável e fica fora do CI; corrigir só se ela voltar a ser usada.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `HKCU\Software\CamMicIndicatorTests\PocDetection` é deixada pelos testes da `tools/PocDetection.Tests`; os testes do produto limpam as próprias subchaves.
- Até a ATV-15 (bandeja), o app só fecha pelo Gerenciador de Tarefas.
- `ProcessInspector` sem testes e sem *package family name*/cache até a ATV-07.
- O teste de integração do C7 termina sem verificar nada quando o Media Foundation não está disponível (ex.: Windows Server do CI); na máquina de desenvolvimento ele roda os 100 ciclos.
- Com o app aberto, o `dotnet build` em Debug falha ao copiar o `CamMicIndicator.Core.dll` para o `bin` do App (arquivo em uso); feche o app antes de compilar.
- `Stop()`/`Dispose()` do provedor propagam a exceção de um *handler* do `UsageChanged` (o *callback* do Media Foundation registra e segue); o `Dispose()` libera a fonte mesmo assim.
- Nome do produto "CamMic Indicator" é provisório (centralizado em `AppConstants`).
