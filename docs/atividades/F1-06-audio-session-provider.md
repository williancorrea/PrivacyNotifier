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
- [ ] Gerar o interop com o CsWin32 (`NativeMethods.txt`), como na PoC.
- [ ] Separar o *wrapper* COM fino (`[ExcludeFromCodeCoverage(Justification = "...")]`) de uma classe testável que trabalha com sessões já convertidas (`AudioSessionInfo(EndpointName, Pid, State, IsSystemSounds)`), via uma interface como `IAudioSessionSource`.
- [ ] Registrar e desregistrar os *callbacks* (`RegisterSessionNotification`, `RegisterAudioSessionNotification`, `RegisterEndpointNotificationCallback`) e liberar todos os objetos COM ao parar.
- [ ] Ao receber um evento, reler as sessões na thread MTA do provedor (os *callbacks* chegam em threads do sistema e não devem fazer trabalho pesado).
- [ ] Recriar a observação quando um microfone é conectado ou removido.
- [ ] Leitura de segurança com temporizador injetável (`IClock`) para testes determinísticos.
- [ ] Garantir que nenhuma exceção atravesse um *callback* de volta para o código nativo.
- [ ] Testes unitários com uma fonte falsa de sessões.

## Notas técnicas
- Para receber `OnSessionCreated`, a documentação pede que `GetSessionEnumerator` seja chamado depois de `RegisterSessionNotification`.
- Na PoC, o Chrome usou um processo auxiliar (PID diferente do da câmera) para o microfone. A agregação por app fica na ATV-09, pelo `AppId` (caminho do executável).
- Um app com o microfone silenciado por dentro mantém a sessão ativa e continua aparecendo como uso (T29).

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
- [ ] U1–U8 passando.
- [ ] W1–W9 conferidos.
