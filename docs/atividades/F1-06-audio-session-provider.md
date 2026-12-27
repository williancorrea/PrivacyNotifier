# ATV-06 — `AudioSessionProvider`: microfone pelo WASAPI

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 2 dias |
| Requisitos | RF02, RF03, RNF01, RNF02, RNF05 |
| Seções da análise | 4.2, 4.5, 4.6, 7.2 |
| Depende de | ATV-04 |

## Objetivo
Detectar em tempo real quais processos estão usando o microfone, pelas sessões de captura do WASAPI, e publicar a lista de usos ativos pelo contrato `IDeviceUsageProvider`. A leitura das sessões foi validada na PoC `tools/PocLiveDetection` ([resultado](../poc/resultado-deteccao-tempo-real.md)); os eventos de sessão ainda não.

> Esta atividade substitui a antiga ATV-22 (Fase 2): o WASAPI passou de fonte complementar a fonte principal do microfone.

## Escopo
**Dentro**
- `IMMDeviceEnumerator` → todos os endpoints `eCapture` com `DEVICE_STATE_ACTIVE`.
- Para cada endpoint: `IAudioSessionManager2` → `IAudioSessionEnumerator`; `IAudioSessionControl2::GetProcessId` + `GetState`.
- **Regra:** uso ativo = sessão em `AudioSessionStateActive`.
- Filtrar a sessão "Sons do sistema" (`IsSystemSoundsSession`) e o próprio processo.
- Eventos:
  - `IAudioSessionNotification::OnSessionCreated` (sessão nova);
  - `IAudioSessionEvents::OnStateChanged` e `OnSessionDisconnected` (sessão ativa, inativa, expirada ou desconectada);
  - `IMMNotificationClient` (microfone conectado, removido, ativado ou desativado).
- **Leitura de segurança** a cada 2–5 s (configurável), para cobrir eventos perdidos e processos encerrados à força.
- Conversão PID → `DeviceUsage(Microphone, AppId, ...)` via `IProcessInspector` (ATV-07).
- `UsageChanged` disparado só quando o conjunto de usos muda.
- Toda a parte COM numa thread MTA dedicada, com encerramento limpo.

**Fora**
- Câmera (ATV-05).
- Saber se o app silenciou o microfone por dentro: não há API pública (limitação conhecida, 4.5).
- *Debounce* e estado agregado (ATV-09).

## Tarefas
- [x] Gerar o interop com o CsWin32 (`NativeMethods.txt`), como na PoC.
- [x] Separar o *wrapper* COM fino (`[ExcludeFromCodeCoverage(Justification = "...")]`) de uma classe testável que trabalha com sessões já convertidas (`AudioSessionInfo(EndpointName, Pid, State, IsSystemSounds)`), via uma interface como `IAudioSessionSource`.
- [x] Registrar e desregistrar os *callbacks* (`RegisterSessionNotification`, `RegisterAudioSessionNotification`, `RegisterEndpointNotificationCallback`) e liberar todos os objetos COM ao parar.
- [x] Ao receber um evento, reler as sessões na thread MTA do provedor (os *callbacks* chegam em threads do sistema e não devem fazer trabalho pesado).
- [x] Recriar a observação quando um microfone é conectado ou removido.
- [x] Leitura de segurança com temporizador injetável (`TimeProvider`) para testes determinísticos.
- [x] Garantir que nenhuma exceção atravesse um *callback* de volta para o código nativo.
- [x] Testes unitários com uma fonte falsa de sessões (`FakeAudioSessionSource`, `ManualWorkerThread` e `ManualTimeProvider` com temporizadores manuais): `AudioSessionProviderTests`, `MtaWorkerThreadTests`, `ProcessUsageBuilderTests` e o teste de integração do W9 (`WasapiAudioSessionSourceIntegrationTests`).

### Como ficou (Etapa 1)
- `Detection/Microphone/AudioSessionProvider`: lógica testável. Roda a fonte numa `MtaWorkerThread` própria; cada notificação só agenda uma leitura (várias seguidas viram uma); leitura de segurança a cada 3 s (`DefaultSafetyInterval`, vira configuração na ATV-10); `Start()` faz a primeira leitura antes de retornar; falha ao ler as sessões mantém os usos atuais até a próxima leitura.
- `Detection/Microphone/WasapiAudioSessionSource`: *wrapper* COM. A cada leitura sincroniza a observação com os microfones ativos (novos passam a ser observados, removidos são liberados) e com as sessões; sessões expiradas ou que sumiram deixam de ser observadas.
  - **Correção nos testes manuais (14/12/2026):** a primeira versão enumerava as sessões sempre pelo mesmo `IAudioSessionManager2` e lia o estado nos objetos de sessão guardados. Depois de algumas sessões, o app deixou de ver o Chrome reabrindo o Meet (a PoC via o uso; o app, não). Agora cada leitura ativa um gerenciador novo e lê sessões e estados dele, como a PoC; o gerenciador fixo serve só para o `OnSessionCreated`, e os objetos guardados, só para os eventos de cada sessão. Conferido com um diagnóstico de longa duração ao lado da PoC: início, silenciar, fim e reabertura detectados, sempre antes da PoC (que lê a cada 250 ms).
- `Threading/MtaWorkerThread` (+ `IWorkerThread`): thread MTA dedicada com fila; `Invoke` espera o resultado, `Post` só enfileira.
- `Detection/ProcessUsageBuilder`: conversão PID → `DeviceUsage` (com o `SinceUtc` preservado) e linha de log, extraídas do `CameraSensorProvider` e usadas pelos dois provedores.

## Notas técnicas
- Para receber `OnSessionCreated`, a documentação pede que `GetSessionEnumerator` seja chamado depois de `RegisterSessionNotification`.
- Na PoC, o Chrome usou um processo auxiliar (PID diferente do da câmera) para o microfone. A agregação por app fica na ATV-09, pelo `AppId` (caminho do executável).
- Um app com o microfone silenciado por dentro mantém a sessão ativa e continua aparecendo como uso (T21).

## Fase de teste

### Casos unitários
| # | Sessões | Esperado |
|---|---|---|
| U1 | 1 sessão ativa | 1 uso ativo com o PID |
| U2 | Sessão inativa ou expirada | Nenhum uso |
| U3 | Sessão "Sons do sistema" ativa | Nenhum uso |
| U4 | Sessão do próprio PID | Ignorada |
| U5 | 2 microfones com apps diferentes | Os dois usos |
| U6 | Evento sem mudança real no conjunto | Nenhum `UsageChanged` |
| U7 | Sessão some sem evento (processo morto) | Detectado na leitura de segurança |
| U8 | Falha ao ler um endpoint ou uma sessão | Ignorado; os demais são lidos; nada é lançado para o chamador |

### Cenários reais (manuais)
| # | Ação | Esperado |
|---|---|---|
| W1 | Gravar no Gravador de Som | Uso de `VoiceRecorder.exe` em < 1 s; some ao parar |
| W2 | Meet no Chrome com microfone | Uso de `chrome.exe` |
| W3 | Discord em chamada | Uso do Discord |
| W4 | Dois microfones (USB + interno) usados por apps diferentes | Os dois detectados |
| W5 | Conectar ou desconectar um microfone USB durante o uso | Sem erro; estado correto |
| W6 | Sons do sistema tocando | Não aparecem como uso |
| W7 | Silenciar o microfone dentro do Meet | Continua em uso (limitação conhecida) |
| W8 | Repouso por 10 min (Process Explorer) | CPU ~0% (só a leitura de segurança), *handles* e memória estáveis |
| W9 | `Stop()` e `Start()` 100× | Sem vazamento de objetos COM ou memória |

### DEVE
- Detectar o início e o fim do uso do microfone em menos de 1 s.
- Informar o PID de cada uso.
- Reagir por evento, usando a leitura periódica só como segurança.
- Funcionar com vários dispositivos de captura e com dispositivos conectados depois.
- Funcionar sem administrador.
- Liberar todos os objetos COM ao parar.

### NÃO DEVE
- Abrir o microfone ou iniciar uma sessão de captura (`IAudioClient::Initialize`, `Start`).
- Listar a sessão "Sons do sistema" como uso.
- Rodar COM na thread da UI.
- Deixar uma exceção atravessar um *callback* nativo.
- Disparar `UsageChanged` quando o conjunto de usos não mudou.

### Resultado esperado
Provedor que informa, por evento e com o PID, quais processos estão capturando áudio de qualquer microfone, com CPU próxima de zero em repouso e sem vazamento de objetos COM.

## Definição de pronto
- [x] U1–U8 passando (14/12/2026: 259 testes, 84 novos, aprovados em 5 execuções seguidas; cobertura de 100% de linhas e branches em `AudioSessionProvider`, `MtaWorkerThread`, `ProcessUsageBuilder` e `CameraSensorProvider`).
- [x] W1–W9 conferidos, com exceções: W4 não feito pelo usuário; W5 adiado pelo usuário. W9 aprovado no teste de integração: 100 ciclos de `Start()`/`Stop()` sem exceção, `IsAvailable` estável e a contagem de *handles* do processo dentro da tolerância depois de uma coleta de lixo.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Feche o app se estiver aberto (o `dotnet build` não consegue substituir a DLL em uso) e compile a solução na raiz do repositório: `dotnet build CamMicIndicator.slnx`.
- Abra o app com o log de depuração ligado: `src\CamMicIndicator.App\bin\Debug\net10.0-windows10.0.19041.0\CamMicIndicator.exe --debug-log`.
- Deixe o log aberto num editor que recarrega o arquivo: `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log`.
- Feche os apps que possam estar usando o microfone.
- O W9 (`Stop()`/`Start()` 100×) não precisa de microfone em uso e é feito pelo agente num teste de integração.

### Sequência
1. **W1 — Gravador de Som** ✅ (14/12/2026, app corrigido, automatizado pelo agente com o controle do computador: duas gravações seguidas na mesma instância do app; uso de `VoiceRecorder.exe` às 20:17:20 e às 20:17:40, saída no fim de cada gravação)
   1. Abra o **Gravador de Som**, comece a gravar e anote a hora.
   2. Esperado no log: uso de `VoiceRecorder.exe` em menos de 1 s.
   3. Pare a gravação: o uso sai em menos de 1 s.
2. **W2 — Meet no Chrome** ✅ (14/12/2026, app corrigido, feito pelo usuário: uso de `chrome.exe` às 20:21:00 e, na reabertura, às 20:21:30; saída junto com o fechamento da aba, em 20:21:11 e 20:21:40)
   1. Entre na pré-visualização de uma reunião do Meet com o microfone ligado.
   2. Esperado: uso de `chrome.exe`. Feche a aba ao final.
3. **W7 — Microfone silenciado no Meet** ✅ (14/12/2026, app corrigido, feito pelo usuário: silenciado entre 20:21:00 e 20:21:11, o uso continuou até o fechamento da aba, como previsto; na 1ª rodada, com o defeito, o app não tinha visto a segunda reunião)
   1. Repita o W2 e clique no botão de silenciar do Meet; espere 5 s.
   2. Esperado: o uso **continua** (limitação conhecida). Feche a aba.
4. **W3 — Discord** ✅ (14/12/2026, app corrigido, automatizado pelo agente: em vez de entrar num canal de voz de um servidor público, abriu Configurações → Voz e vídeo, que liga o microfone; uso de `Discord.exe` às 20:20:11 e saída às 20:20:23 ao fechar as configurações)
   1. Entre num canal de voz do Discord (pode estar sozinho).
   2. Esperado: uso do Discord. Saia do canal: o uso sai.
5. **W4 — Dois microfones** ➖ (14/12/2026: não feito pelo usuário) (precisa de dois microfones, ex.: headset USB e o microfone do notebook)
   1. Grave no Gravador de Som com o microfone 1.
   2. Ao mesmo tempo, use o microfone 2 em outro app (no Meet, escolha o microfone 2 nas configurações de áudio).
   3. Esperado: os dois usos no log, cada um no seu microfone.
6. **W5 — Conectar e desconectar um microfone USB** ☑️ (adiado pelo usuário em 14/12/2026; pode ser feito com o receptor USB do G435)
   1. Com o Gravador de Som gravando no microfone USB, desconecte o microfone; depois conecte de novo.
   2. Esperado: nenhum erro no log e o estado final correto.
7. **W6 — Sons do sistema** ✅ (14/12/2026: a sessão "Sons do sistema", pid 0, foi descartada; nenhum uso)
   1. Em **Painel de Controle → Som → Sons**, escolha um evento e clique em **Testar**.
   2. Esperado: nenhum uso de microfone.
8. **W8 — Repouso** ✅ (14/12/2026, app corrigido, medido pelo agente de 20:21:47 a 20:31:47: CPU 0,813 s → 1,234 s, ou 0,42 s em 10 min, média de 0,07%; *handles* 448 → 443; memória privada 15,8 → 16,3 MB; threads 17 → 12, o pool de threads encolheu. A sessão expirada do Gravador de Som saiu da observação às 20:22:51)
   1. No Process Explorer, anote CPU, *Handles* e *Private Bytes* de `CamMicIndicator.exe`.
   2. Deixe 10 minutos sem usar o microfone e anote de novo.
   3. Esperado: CPU perto de 0% (só a leitura de segurança) e *handles* e memória estáveis.
