# ATV-05 — `CameraSensorProvider`: câmera pelo Media Foundation

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1,5 dia |
| Requisitos | RF01, RF03, RNF01, RNF02, RNF05 |
| Seções da análise | 4.1, 4.5, 4.6, 7.2 |
| Depende de | ATV-04 |

## Objetivo
Detectar em tempo real quais processos estão usando a câmera, com o `IMFSensorActivityMonitor` do Media Foundation, e publicar a lista de usos ativos pelo contrato `IDeviceUsageProvider`. A abordagem foi validada na PoC `tools/PocLiveDetection` ([resultado](../poc/resultado-deteccao-tempo-real.md)).

## Escopo
**Dentro**
- Ciclo de vida do Media Foundation: `MFStartup` ao iniciar e `MFShutdown` ao parar (com contagem, se outro componente também usar o Media Foundation).
- `MFCreateSensorActivityMonitor` com um *callback* `IMFSensorActivitiesReportCallback`; `Start()` e `Stop()` do monitor.
- Leitura de cada relatório: câmeras (`IMFSensorActivityReport`, nome amigável) e processos (`IMFSensorProcessActivity`: PID, `GetStreamingState`).
- **Regra:** uso ativo = processo com `streaming = TRUE`. Processos com `streaming = FALSE` são ignorados.
- Conversão PID → `DeviceUsage(Camera, AppId, ...)` via `IProcessInspector` (implementado na ATV-07).
- Mesmo app em várias câmeras ou em vários PIDs: um `DeviceUsage` por `(AppId, PID)`; a deduplicação por app fica no agregador (ATV-09).
- `UsageChanged` disparado só quando o conjunto de usos muda (vários relatórios iguais seguidos não geram evento).
- Se o monitor não puder ser criado (Windows sem suporte, Media Foundation ausente, como nas edições "N" sem o Media Feature Pack): registrar no log e expor `IsAvailable = false`, sem derrubar o app.

**Fora**
- Microfone (ATV-06).
- Resolução de PID em caminho e confirmação de processo vivo (ATV-07).
- *Debounce* e estado agregado (ATV-09).
- Nome amigável do app (ATV-08).

## Tarefas
- [x] Gerar o interop com o CsWin32 (`NativeMethods.txt`), como na PoC.
- [x] Separar o *wrapper* COM fino (`[ExcludeFromCodeCoverage(Justification = "...")]`) de uma classe testável que recebe relatórios já convertidos para tipos simples (`CameraReport(DeviceName, IReadOnlyList<CameraProcess(Pid, Streaming)>)`), via uma interface como `ICameraActivitySource`.
- [x] Garantir que nenhuma exceção atravesse o *callback* de volta para o código nativo (capturar, registrar no log e seguir).
- [x] Liberar todos os objetos COM recebidos em cada relatório.
- [x] Ignorar o próprio PID.
- [x] `Start()` / `Stop()` idempotentes; `Stop()` encerra o monitor antes do `MFShutdown`.
- [x] Testes unitários com uma fonte falsa de relatórios.

### Implementação (Etapa 1)
- `src/CamMicIndicator.Core/Detection/Camera/`: `CameraSensorProvider` (lógica testável), `ICameraActivitySource` + `CameraReport`/`CameraProcess`, `MediaFoundationCameraSource` (*wrapper* COM, fora da cobertura).
- `src/CamMicIndicator.Core/Interop/`: `ReferenceCountedStartup` (contagem do `MFStartup`/`MFShutdown`) e `MediaFoundationRuntime`.
- `src/CamMicIndicator.Core/Detection/ProcessUsages.cs`: `ProcessSnapshot` → `DeviceUsage` (será reaproveitado pela ATV-06); processo inacessível mantém o uso com `AppId` `pid:<n>` (`AppIds.ForProtectedProcess`).
- `src/CamMicIndicator.Core/Platform/ProcessInspector.cs`: versão **mínima** do inspetor real (caminho, horário de criação, ainda rodando), decidida com o usuário para os testes manuais mostrarem o executável. A ATV-07 completa (pacote, cache, testes).
- O app inicia o provedor depois da instância única e grava no log cada relatório e cada mudança de usos (`Camera usages changed (...)`).
- `Stop()` dispara `UsageChanged` com a lista vazia (na thread de quem chamou) quando havia usos, como o `FakeDeviceUsageProvider`.

## Notas técnicas
- O *callback* chega numa thread do Media Foundation, não na thread da UI. A troca de thread é responsabilidade da camada de cima.
- O CsWin32 marca essas APIs com `SupportedOSPlatform("windows10.0.15063")`: o projeto `Core` precisa de um TFM com versão (ATV-03), senão o analisador CA1416 quebra o build.
- Na PoC, um mesmo uso gerou vários relatórios seguidos (por exemplo, `streaming` alternando durante a abertura da chamada). A comparação de conjuntos evita eventos repetidos; a oscilação fica com o *debounce* da ATV-09.

## Fase de teste

### Casos unitários
| # | Relatório recebido | Esperado |
|---|---|---|
| U1 | 1 câmera, 1 processo com `streaming = TRUE` | 1 uso ativo com o PID |
| U2 | 1 processo com `streaming = FALSE` | Nenhum uso |
| U3 | Relatório vazio depois de um uso ativo | Lista vazia; `UsageChanged` disparado |
| U4 | Dois relatórios iguais seguidos | Um único `UsageChanged` |
| U5 | 2 câmeras, processos diferentes em cada uma | Todos listados |
| U6 | Processo com o PID do próprio app | Ignorado |
| U7 | Falha ao ler um processo do relatório | Esse processo é ignorado; os demais são lidos; nada é lançado para o chamador |
| U8 | Falha ao criar o monitor | `IsAvailable = false`, log gravado, sem exceção |

### Cenários reais (manuais)
| # | Ação | Esperado |
|---|---|---|
| C1 | Abrir o app Câmera do Windows | Uso de `WindowsCamera.exe` em < 1 s |
| C2 | Fechar o app Câmera | Lista vazia em < 1 s |
| C3 | Meet no Chrome com câmera | Uso de `chrome.exe` |
| C4 | Desligar e religar a câmera dentro do Meet | Uso sai e volta |
| C5 | Discord aberto, sem chamada | Nenhum uso (ele só consulta a câmera) |
| C6 | Repouso por 10 min (Process Explorer) | CPU ~0%, *handles* e memória estáveis |
| C7 | `Stop()` e `Start()` 100× | Sem vazamento de objetos COM ou memória |

### DEVE
- Detectar o início e o fim do uso da câmera em menos de 1 s.
- Contar só processos com `streaming = TRUE`.
- Informar o PID de cada uso.
- Funcionar sem administrador.
- Ficar sem consumir CPU enquanto nada muda (sem *polling*).
- Liberar todos os objetos COM e chamar `MFShutdown` ao parar.

### NÃO DEVE
- Abrir a câmera ou criar uma fonte de mídia (`MFCreateDeviceSource`, `IMFSourceReader` etc.).
- Deixar uma exceção atravessar o *callback* nativo.
- Disparar `UsageChanged` quando o conjunto de usos não mudou.
- Disparar o evento na thread da UI.
- Derrubar o app quando o Media Foundation não estiver disponível.

### Resultado esperado
Provedor que informa, por evento e com o PID, quais processos estão transmitindo imagem de alguma câmera, com CPU próxima de zero em repouso e sem falso positivo de apps que só consultam o dispositivo.

## Definição de pronto
- [x] U1–U8 passando (`CameraSensorProviderTests`; 100% de linhas e branches no `CameraSensorProvider`).
- [x] C1–C7 conferidos (C1–C6 pelo usuário em 14/12/2026; C7 no teste de integração `MediaFoundationCameraSourceIntegrationTests`).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Compile a solução na raiz do repositório: `dotnet build CamMicIndicator.slnx`.
- Abra o app com o log de depuração ligado: `src\CamMicIndicator.App\bin\Debug\net10.0-windows10.0.19041.0\CamMicIndicator.exe --debug-log`.
- Deixe o log aberto num editor que recarrega o arquivo: `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log`.
- Feche os apps que possam estar usando a câmera.
- O C7 (`Stop()`/`Start()` 100×) não precisa de câmera em uso e é feito pelo agente num teste de integração (`MediaFoundationCameraSourceIntegrationTests`, ✅ em 14/12/2026).

### Sequência
1. **C1 e C2 — App Câmera** ✅ (14/12/2026: início 7 ms e fim 1 ms após o relatório do Windows; `streaming=False` ignorado)
   1. Abra o app **Câmera** do Windows e espere a imagem aparecer; anote a hora.
   2. Esperado no log: uso de `WindowsCamera.exe` em menos de 1 s.
   3. Feche o app Câmera e anote a hora.
   4. Esperado no log: lista de usos da câmera vazia em menos de 1 s.
2. **C3 e C4 — Meet no Chrome** ✅ (14/12/2026: `chrome.exe` detectado; desligar/religar no Meet tirou e devolveu o uso no mesmo relatório; relatórios repetidos sem evento duplicado)
   1. No Chrome, abra o Google Meet e entre na pré-visualização de uma reunião, com a câmera ligada.
   2. Esperado: uso de `chrome.exe`.
   3. Desligue a câmera no botão do Meet: o uso sai. Religue: o uso volta.
   4. Feche a aba: o uso sai.
3. **C5 — Discord sem chamada** ✅ (14/12/2026: o processo pid 23064 consultou a câmera duas vezes com `streaming=False` e nenhum uso foi gerado. O Discord estava aberto, mas sem vídeo no Brasil no momento, então a consulta pode não ter sido dele; a regra "só consulta = sem uso" foi validada)
   1. Abra o Discord, sem entrar em chamada, e espere pelo menos 6 minutos (ele consulta a câmera a cada ~5 min).
   2. Esperado: nenhum uso da câmera no log.
4. **C6 — Repouso** ✅ (14/12/2026, medido com `Get-Process` em 8 min: CPU +0,047 s, *handles* 415 → 417, memória privada 13,9 → 13,1 MB)
   1. Abra o Process Explorer (Sysinternals), dê dois cliques em `CamMicIndicator.exe` → aba **Performance**; anote CPU, *Handles* e *Private Bytes*.
   2. Deixe 10 minutos sem usar a câmera e anote de novo.
   3. Esperado: CPU perto de 0% e *handles* e memória estáveis.
