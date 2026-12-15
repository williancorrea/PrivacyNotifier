# Progresso do projeto

Arquivo para retomar o trabalho numa sessão nova, sem o histórico do chat. **Atualize-o ao concluir cada etapa de uma atividade e antes de cada commit.**

Última atualização: 14/12/2026 (ATV-06, Etapa 1).

## Como retomar

1. Leia o [`AGENTS.md`](../AGENTS.md) (regras do projeto e fluxo em duas etapas) e este arquivo.
2. Veja a seção **Em andamento**: ela diz a atividade atual, a etapa e o próximo passo.
3. Abra o arquivo da atividade em [`docs/atividades/`](atividades/README.md) e siga o escopo, a Fase de teste e a seção **Testes manuais** (se houver).
4. Confira o estado do repositório com `git status` e `git log --oneline -5`, e compile com `dotnet build CamMicIndicator.slnx`.

Fluxo de cada atividade (detalhes no `AGENTS.md`):
**Etapa 1** implementação (só `dotnet build`) → **testes manuais** pelo usuário, se a atividade tiver a seção → pergunta "Posso gerar os testes?" → **Etapa 2** testes automatizados (Sonnet) e cobertura → pergunta "Posso realizar o commit?" → commit (sem push, sem co-author).

## Em andamento

**ATV-06 — `AudioSessionProvider` (WASAPI)** — Etapas 1 e 2 concluídas (build com 0 avisos; testes e cobertura validados); falta o commit.

- Testes manuais (14/12/2026): na 1ª rodada, o app deixou de ver o Chrome na segunda reunião do Meet; o defeito foi corrigido na fonte WASAPI (ver decisões). Com o app corrigido: W1, W2, W3, W7 e W8 ✅ (W1, W3 e W8 automatizados pelo agente com o controle do computador; W2 e W7 feitos pelo usuário); W6 ✅ (1ª rodada; filtro não mudou); W4 ➖ (não feito); W5 ⏳ adiado pelo usuário (pode ser feito com o receptor USB do G435).
- Etapa 2 concluída (14/12/2026): 259 testes (84 novos) aprovados em 5 execuções seguidas; o teste de integração do W9 passou. Cobertura total de 99,4% das linhas e 100% dos branches; 100% em `AudioSessionProvider`, `MtaWorkerThread`, `ProcessUsageBuilder` e `CameraSensorProvider`. As 4 linhas descobertas são da `SingleInstanceGuard` (ATV-03, já descobertas antes). Para a cobertura, o `Invoke` da `MtaWorkerThread` passou a guardar um `ExceptionDispatchInfo` (mesmo comportamento).
- Próximo passo: perguntar "Posso realizar o commit?" e fazer o commit da ATV-06 (sem push, sem co-author). Depois, escolher a próxima atividade. O W5 fica como pendência.
- O log fica em `%LOCALAPPDATA%`, que o shell do agente vê numa cópia isolada e desatualizada: para ler o log real, usar o terminal do usuário (só leitura).
- Criado/alterado na ATV-06 (Etapa 1):
  - `src/CamMicIndicator.Core/Detection/Microphone/`: `AudioSessionProvider`, `IAudioSessionSource` + `AudioSessionInfo`/`AudioSessionStatus`, `WasapiAudioSessionSource` (COM, `[ExcludeFromCodeCoverage]`).
  - `src/CamMicIndicator.Core/Threading/`: `IWorkerThread` e `MtaWorkerThread` (thread MTA dedicada com fila).
  - `src/CamMicIndicator.Core/Detection/ProcessUsageBuilder.cs`: PID → `DeviceUsage` e linha de log, extraído do `CameraSensorProvider` (que passou a usá-lo; textos de log mantidos).
  - `NativeMethods.txt`: interfaces do Core Audio (enumerador de dispositivos, sessões e notificações).
  - `App.xaml.cs` inicia também o provedor do microfone (leitura de segurança a cada 3 s); os usos só vão para o log até a ATV-09/12.
- Testes criados: `AudioSessionProviderTests`, `MtaWorkerThreadTests`, `ProcessUsageBuilderTests`, `WasapiAudioSessionSourceIntegrationTests` (W9, `Category=Integration`), os dublês `FakeAudioSessionSource` e `ManualWorkerThread`, o `ManualTimeProvider` com `CreateTimer` (dispara em `Advance`) e 1 teste novo na `CameraSensorProviderTests` (evento sem assinantes). Fica registrado: chamar `Stop()` de dentro de um handler de `UsageChanged` é proibido pelo contrato; com o worker real isso travaria a primeira leitura do `Start()`.

## Situação das atividades

| ATV | Situação | Commit |
|---|---|---|
| 01 | ✅ Concluída — **no-go** para o registro (congelado); substituído por Media Foundation + WASAPI | `765e73e`, `8575634`, `73ba6b5` |
| 02 | ✅ Concluída — **no-go**; compartilhamento de tela e borda removidos do escopo | `ff74acf` |
| 03 | ✅ Concluída — estrutura, instância única, argumentos, log, CI; 53 testes (100% branches) | `5631918` |
| 04 | ✅ Concluída — domínio, contrato `IDeviceUsageProvider`, `IRegistryReader`, `IProcessInspector`; 119 testes no total | "ATV-04: adiciona o modelo de domínio e os contratos" |
| 05 | ✅ Concluída — câmera por Media Foundation; testes manuais C1–C6 aprovados; 175 testes no total | `457fc2f` |
| 06 | 🔧 Em andamento — Etapas 1 e 2 concluídas; falta o commit. W4 não feito, W5 adiado | — |
| 07–18 | ⏳ Pendentes (Fase 1 — MVP) | — |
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
| 14/12/2026 | `Stop()` de um provedor dispara `UsageChanged` com a lista vazia (na thread de quem chamou) quando havia usos | `CameraSensorProvider`, `AudioSessionProvider` |
| 14/12/2026 | Microfone: a thread MTA é do provedor (`MtaWorkerThread`); notificações do WASAPI só agendam uma releitura; leitura de segurança a cada 3 s; `Start()` faz a primeira leitura de forma síncrona; falha ao ler mantém os usos atuais | `AudioSessionProvider` |
| 14/12/2026 | Observação do WASAPI ressincronizada a cada leitura (microfones e sessões novos entram, removidos e expirados saem), em vez de reagir a cada notificação | `WasapiAudioSessionSource` |
| 14/12/2026 | Cada leitura do WASAPI usa um `IAudioSessionManager2` novo; o fixo fica só para o `OnSessionCreated`. O enumerador do gerenciador fixo ficava desatualizado e o app perdeu o Chrome na segunda reunião do Meet | `WasapiAudioSessionSource` |

## Pendências conhecidas

- `tools/PocDetection.Tests`: o `ConsentStoreLocationTests` ainda espera 2 capacidades (a PoC passou a ter 4). A PoC é descartável e fica fora do CI; corrigir só se ela voltar a ser usada.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `HKCU\Software\CamMicIndicatorTests\PocDetection` é deixada pelos testes da `tools/PocDetection.Tests`; os testes do produto limpam as próprias subchaves.
- Até a ATV-15 (bandeja), o app só fecha pelo Gerenciador de Tarefas.
- `ProcessInspector` sem testes e sem *package family name*/cache até a ATV-07.
- O teste de integração do C7 termina sem verificar nada quando o Media Foundation não está disponível (ex.: Windows Server do CI); na máquina de desenvolvimento ele roda os 100 ciclos.
- Com o app aberto, o `dotnet build` em Debug falha ao copiar o `CamMicIndicator.Core.dll` para o `bin` do App (arquivo em uso); feche o app antes de compilar.
- `Stop()`/`Dispose()` do provedor propagam a exceção de um *handler* do `UsageChanged` (o *callback* do Media Foundation registra e segue); o `Dispose()` libera a fonte mesmo assim.
- ATV-06, W5 (conectar e desconectar o microfone USB durante o uso) adiado pelo usuário; dá para fazer com o receptor USB do G435.
- Nome do produto "CamMic Indicator" é provisório (centralizado em `AppConstants`).
