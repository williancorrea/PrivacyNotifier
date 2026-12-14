# Progresso do projeto

Arquivo para retomar o trabalho numa sessão nova, sem o histórico do chat. **Atualize-o ao concluir cada etapa de uma atividade e antes de cada commit.**

Última atualização: 14/12/2026.

## Como retomar

1. Leia o [`AGENTS.md`](../AGENTS.md) (regras do projeto e fluxo em duas etapas) e este arquivo.
2. Veja a seção **Em andamento**: ela diz a atividade atual, a etapa e o próximo passo.
3. Abra o arquivo da atividade em [`docs/atividades/`](atividades/README.md) e siga o escopo, a Fase de teste e a seção **Testes manuais** (se houver).
4. Confira o estado do repositório com `git status` e `git log --oneline -5`, e compile com `dotnet build CamMicIndicator.slnx`.

Fluxo de cada atividade (detalhes no `AGENTS.md`):
**Etapa 1** implementação (só `dotnet build`) → **testes manuais** pelo usuário, se a atividade tiver a seção → pergunta "Posso gerar os testes?" → **Etapa 2** testes automatizados (Sonnet) e cobertura → pergunta "Posso realizar o commit?" → commit (sem push, sem co-author).

## Em andamento

Nenhuma atividade em andamento. A última concluída foi a **ATV-04 — Modelo de domínio e contratos** (119 testes no total, 100% de branches e métodos).

- Próximo passo: escolher a próxima atividade com o usuário. Podem começar a 05, 06, 07 ou 08 (detecção), a 10 (configurações) ou a 11 (janela flutuante).
- Criado na ATV-04:
  - `src/CamMicIndicator.Core/Domain/`: `DeviceKind`, `UsageState` (flags) + `UsageStates`, `DeviceUsage`, `AppIds` (normalização do `AppId`), `DeviceUsageSet` (comparação para "só dispara se mudou"), `IDeviceUsageProvider` + `UsageChangedEventArgs` (contrato documentado no XML doc).
  - `src/CamMicIndicator.Core/Platform/`: `IRegistryReader` + `CurrentUserRegistryReader` (somente leitura, HKCU), `IProcessInspector` + `ProcessSnapshot`/`ProcessStatus` (implementação real na ATV-07).
  - `tests/CamMicIndicator.Core.Tests/`: testes de `Domain/` e `Platform/` (o `CurrentUserRegistryReader` é testado no registro real, em `HKCU\Software\CamMicIndicatorTests\<guid>`), e os dublês `FakeDeviceUsageProvider` e `InMemoryRegistryReader`.

## Situação das atividades

| ATV | Situação | Commit |
|---|---|---|
| 01 | ✅ Concluída — **no-go** para o registro (congelado); substituído por Media Foundation + WASAPI | `765e73e`, `8575634`, `73ba6b5` |
| 02 | ✅ Concluída — **no-go**; compartilhamento de tela e borda removidos do escopo | `ff74acf` |
| 03 | ✅ Concluída — estrutura, instância única, argumentos, log, CI; 53 testes (100% branches) | `5631918` |
| 04 | ✅ Concluída — domínio, contrato `IDeviceUsageProvider`, `IRegistryReader`, `IProcessInspector`; 119 testes no total | "ATV-04: adiciona o modelo de domínio e os contratos" |
| 05–18 | ⏳ Pendentes (Fase 1 — MVP) | — |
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

## Pendências conhecidas

- `tools/PocDetection.Tests`: o `ConsentStoreLocationTests` ainda espera 2 capacidades (a PoC passou a ter 4). A PoC é descartável e fica fora do CI; corrigir só se ela voltar a ser usada.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `HKCU\Software\CamMicIndicatorTests\PocDetection` é deixada pelos testes da `tools/PocDetection.Tests`; os testes do produto limpam as próprias subchaves.
- Até a ATV-15 (bandeja), o app só fecha pelo Gerenciador de Tarefas.
- Nome do produto "CamMic Indicator" é provisório (centralizado em `AppConstants`).
