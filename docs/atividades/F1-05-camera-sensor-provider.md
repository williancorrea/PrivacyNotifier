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
- [ ] Gerar o interop com o CsWin32 (`NativeMethods.txt`), como na PoC.
- [ ] Separar o *wrapper* COM fino (`[ExcludeFromCodeCoverage(Justification = "...")]`) de uma classe testável que recebe relatórios já convertidos para tipos simples (`CameraReport(DeviceName, IReadOnlyList<CameraProcess(Pid, Streaming)>)`), via uma interface como `ICameraActivitySource`.
- [ ] Garantir que nenhuma exceção atravesse o *callback* de volta para o código nativo (capturar, registrar no log e seguir).
- [ ] Liberar todos os objetos COM recebidos em cada relatório.
- [ ] Ignorar o próprio PID.
- [ ] `Start()` / `Stop()` idempotentes; `Stop()` encerra o monitor antes do `MFShutdown`.
- [ ] Testes unitários com uma fonte falsa de relatórios.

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
- [ ] U1–U8 passando.
- [ ] C1–C7 conferidos.
