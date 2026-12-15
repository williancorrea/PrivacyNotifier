# Progresso do projeto

Arquivo para retomar o trabalho numa sessão nova, sem o histórico do chat. **Atualize-o ao concluir cada etapa de uma atividade e antes de cada commit.**

Última atualização: 14/12/2026 (ATV-07, Etapa 2).

## Como retomar

1. Leia o [`AGENTS.md`](../AGENTS.md) (regras do projeto e fluxo em duas etapas) e este arquivo.
2. Veja a seção **Em andamento**: ela diz a atividade atual, a etapa e o próximo passo.
3. Abra o arquivo da atividade em [`docs/atividades/`](atividades/README.md) e siga o escopo, a Fase de teste e a seção **Testes manuais** (se houver).
4. Confira o estado do repositório com `git status` e `git log --oneline -5`, e compile com `dotnet build CamMicIndicator.slnx`.

Fluxo de cada atividade (detalhes no `AGENTS.md`):
**Etapa 1** implementação (só `dotnet build`) → **testes manuais** pelo usuário, se a atividade tiver a seção → pergunta "Posso gerar os testes?" → **Etapa 2** testes automatizados (Sonnet) e cobertura → pergunta "Posso realizar o commit?" → commit (sem push, sem co-author).

## Em andamento

**ATV-07 — `ProcessResolver`** — Etapas 1 e 2 concluídas (build com 0 avisos; testes e cobertura validados); falta o commit.

- Testes manuais (14/12/2026): V6 ✅ e V7 ✅ (o Windows avisou sozinho: usos sumiram em < 1 s; a conferência de 3 s ficou só como segurança). V8 ✅ com o Brave como administrador (a 1ª tentativa usou o Gravador de Som, que não roda elevado). No V8 o uso do microfone piscou (1 → 0 → 1 em 60 ms): o *debounce* do agregador (ATV-09) deve absorver.
- Etapa 2 concluída (14/12/2026): 313 testes (54 novos) aprovados em 5 execuções seguidas. Cobertura total de 99,5% das linhas e 100% dos branches (232/232); 100% em `ProcessInspector`, `ProcessUsageBuilder`, `ProcessUsages`, `CameraSensorProvider`, `DeviceUsage` e `DeviceUsageSet`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03).
- Ajustes de produção na Etapa 2: o cache do `ProcessInspector` passou a guardar o horário de criação como `DateTime` não nulo (sem branches inalcançáveis); o `CameraSensorProvider` só cria o temporizador se continuar iniciado depois da fonte, porque um *handler* do primeiro relatório pode chamar `Stop()` dentro do `Start()` (o `Lock` é reentrante) e o temporizador ficaria sem dono.
- Testes criados/alterados: `ProcessInspectorTests` (V1–V5, cache, *handles*, `IsRunning`), o dublê `FakeProcessQueryApi`/`FakeQueriedProcess`, `FakeProcessInspector` (horário de criação, PFN, `Remove`, `IsRunning` que lança, registro das chamadas) e testes novos em `ProcessUsageBuilderTests`, `ProcessUsagesTests`, `DeviceUsageTests`, `DeviceUsageSetTests` e `CameraSensorProviderTests`.
- Com o app aberto (PID do teste manual), o `dotnet build` da solução falha só na cópia do DLL para o `bin` do App; o App foi compilado numa pasta temporária (0 avisos).
- Próximo passo: perguntar "Posso realizar o commit?" e fazer o commit da ATV-07 (sem push, sem co-author).
- O log fica em `%LOCALAPPDATA%`, que o shell do agente vê numa cópia isolada e desatualizada: para ler o log real, usar o terminal do usuário (só leitura).
- Criado/alterado na ATV-07 (Etapa 1):
  - `src/CamMicIndicator.Core/Platform/`: `ProcessInspector` reescrito com a lógica (cache por PID + horário de criação, política de acesso negado) sobre a nova `IProcessQueryApi` (`IQueriedProcess`, `ProcessOpenFailure`); `Win32ProcessQueryApi` é o *wrapper* nativo (`[ExcludeFromCodeCoverage]`), agora com `GetPackageFamilyName`.
  - `Domain/DeviceUsage.cs`: parâmetro opcional `PackageFamilyName` (fora da identidade); `ProcessUsages` o preenche.
  - `Detection/ProcessUsageBuilder.cs`: guarda o horário de criação de cada processo da última lista e ganhou `RemoveEnded` (usa `IsRunning`; falha ao conferir mantém o uso).
  - `Detection/Camera/CameraSensorProvider.cs`: novo parâmetro `livenessInterval` (`DefaultLivenessInterval` = 3 s) e temporizador que remove usos de processos encerrados. `App.xaml.cs` e as chamadas dos testes da câmera foram ajustados ao novo construtor (só a assinatura).
  - `NativeMethods.txt`: `GetPackageFamilyName`.

### ATV-06 (concluída no commit `8a0dcff`)

- Testes manuais (14/12/2026): na 1ª rodada, o app deixou de ver o Chrome na segunda reunião do Meet; o defeito foi corrigido na fonte WASAPI (ver decisões). Com o app corrigido: W1, W2, W3, W7 e W8 ✅ (W1, W3 e W8 automatizados pelo agente com o controle do computador; W2 e W7 feitos pelo usuário); W6 ✅ (1ª rodada; filtro não mudou); W4 ➖ (não feito); W5 ⏳ adiado pelo usuário (pode ser feito com o receptor USB do G435).
- Etapa 2 (14/12/2026): 259 testes (84 novos) aprovados em 5 execuções seguidas; cobertura total de 99,4% das linhas e 100% dos branches. As 4 linhas descobertas são da `SingleInstanceGuard` (ATV-03).
- Fica registrado: chamar `Stop()` de dentro de um handler de `UsageChanged` é proibido pelo contrato; com o worker real isso travaria a primeira leitura do `Start()`.

## Situação das atividades

| ATV | Situação | Commit |
|---|---|---|
| 01 | ✅ Concluída — **no-go** para o registro (congelado); substituído por Media Foundation + WASAPI | `765e73e`, `8575634`, `73ba6b5` |
| 02 | ✅ Concluída — **no-go**; compartilhamento de tela e borda removidos do escopo | `ff74acf` |
| 03 | ✅ Concluída — estrutura, instância única, argumentos, log, CI; 53 testes (100% branches) | `5631918` |
| 04 | ✅ Concluída — domínio, contrato `IDeviceUsageProvider`, `IRegistryReader`, `IProcessInspector`; 119 testes no total | "ATV-04: adiciona o modelo de domínio e os contratos" |
| 05 | ✅ Concluída — câmera por Media Foundation; testes manuais C1–C6 aprovados; 175 testes no total | `457fc2f` |
| 06 | ✅ Concluída (W4 não feito, W5 adiado) | `8a0dcff` |
| 07 | 🔧 Em andamento — Etapas 1 e 2 concluídas; falta o commit | — |
| 08–18 | ⏳ Pendentes (Fase 1 — MVP) | — |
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
| 14/12/2026 | *Package family name* levado no campo opcional `DeviceUsage.PackageFamilyName` (fora da identidade do uso), para a ATV-08 | `DeviceUsage`, `ProcessUsages` |
| 14/12/2026 | Câmera: conferência dos processos dos usos ativos a cada 3 s por PID + horário de criação; microfone: a leitura de segurança já reinspeciona os processos | `CameraSensorProvider`, `ProcessUsageBuilder.RemoveEnded` |
| 14/12/2026 | Cache do `ProcessInspector` por PID com o horário de criação (só caminho e pacote; a confirmação de "vivo" é sempre feita); horário ilegível não prova reutilização do PID | `ProcessInspector` |

## Pendências conhecidas

- `tools/PocDetection.Tests`: o `ConsentStoreLocationTests` ainda espera 2 capacidades (a PoC passou a ter 4). A PoC é descartável e fica fora do CI; corrigir só se ela voltar a ser usada.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `HKCU\Software\CamMicIndicatorTests\PocDetection` é deixada pelos testes da `tools/PocDetection.Tests`; os testes do produto limpam as próprias subchaves.
- Até a ATV-15 (bandeja), o app só fecha pelo Gerenciador de Tarefas.
- O nome "Processo protegido (PID n)" fica para a ATV-08 (`Strings.resx`); até lá o Core usa `PID n`.
- O teste de integração do C7 termina sem verificar nada quando o Media Foundation não está disponível (ex.: Windows Server do CI); na máquina de desenvolvimento ele roda os 100 ciclos.
- Com o app aberto, o `dotnet build` em Debug falha ao copiar o `CamMicIndicator.Core.dll` para o `bin` do App (arquivo em uso); feche o app antes de compilar.
- `Stop()`/`Dispose()` do provedor propagam a exceção de um *handler* do `UsageChanged` (o *callback* do Media Foundation registra e segue); o `Dispose()` libera a fonte mesmo assim.
- ATV-06, W5 (conectar e desconectar o microfone USB durante o uso) adiado pelo usuário; dá para fazer com o receptor USB do G435.
- Nome do produto "CamMic Indicator" é provisório (centralizado em `AppConstants`).
