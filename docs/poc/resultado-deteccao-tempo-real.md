# Resultado — PoC de detecção em tempo real (WASAPI + Media Foundation)

> Contexto: a fonte escolhida na análise (registro, Opção A) não funciona mais nesta build. Ver [resultado-deteccao.md](resultado-deteccao.md).
> Ferramenta: [`tools/PocLiveDetection`](../../tools/PocLiveDetection/README.md)
> Status: **funcionou — câmera e microfone detectados em tempo real, sem administrador e com o processo real**

## Ambiente

| Item | Valor |
|---|---|
| Data do teste | 14/12/2026 |
| Windows | Windows 11 26H2, build 26300.10253 |
| Sessão | Usuário comum, **sem** administrador |
| Câmera | USB Camera |
| Microfone | G435 Wireless Gaming Headset |
| Comando usado | `PocLiveDetection.exe --log docs/poc/poc-live.log` (leitura do microfone a cada 250 ms) |

## Como a PoC detecta

| Dispositivo | API | Como recebe a mudança | O que informa |
|---|---|---|---|
| Câmera | Media Foundation `IMFSensorActivityMonitor` (`MFCreateSensorActivityMonitor`, Windows 10 1703+) | **Evento**: o Windows chama um callback a cada mudança | Câmera (nome amigável), PID do processo, `streaming` (transmitindo ou não), modo e horário do relatório |
| Microfone | WASAPI: `IMMDeviceEnumerator` → endpoints de captura ativos → `IAudioSessionManager2` → sessões | **Leitura periódica** (250 ms) das sessões em estado `AudioSessionStateActive` | Microfone (nome amigável), PID do processo. A sessão "Sons do sistema" é descartada |

Nenhuma das duas APIs abre a câmera ou o microfone: elas só consultam o estado mantido pelo Windows. O caminho do executável vem de `QueryFullProcessImageName` com `PROCESS_QUERY_LIMITED_INFORMATION`.

## Roteiro

| # | Ação | Câmera | Microfone | Observações |
|---|---|---|---|---|
| T1 | Abrir e fechar o app Câmera do Windows | ✅ início 17:26:06.941, fim 17:26:16.688 | — | `WindowsCamera.exe` com o caminho completo do pacote. Do relatório `streaming=True` ao aviso: 6 ms |
| T2 | Gravar ~5 s no Gravador de Som | — | ✅ início 17:28:24.711, fim 17:28:32.549 | `VoiceRecorder.exe` no G435. Atraso máximo de 250 ms (intervalo de leitura) |
| T3 | Câmera e microfone no Chrome (pré-visualização do Meet) | ✅ início 17:30:54.673, fim 17:31:08.767 | ✅ início 17:30:53.973, fim 17:31:08.741 | Ambos como `chrome.exe`, mas em **PIDs diferentes** (câmera 7040, microfone 5900): processos auxiliares do Chrome. Oscilação na abertura (abaixo) |
| T4 | Meet com o microfone **silenciado** e a câmera desligada e religada | ✅ desligou 17:34:02.814, religou 17:34:07.810 | ⚠️ continuou ativo até fechar a aba (17:34:11.137) | Desligar a câmera no app libera o dispositivo. Silenciar o microfone **não** libera |

## O que foi encontrado

1. **As duas APIs funcionam sem administrador** nesta build, onde o registro parou de ser atualizado.
2. **Informam o processo que usa o dispositivo**, com o caminho completo, inclusive para apps empacotados (`C:\Program Files\WindowsApps\...`).
3. **Câmera por evento, quase instantâneo.** O relatório com `streaming=True` chega e a PoC avisa em poucos milissegundos. Não há leitura periódica, então a CPU fica parada quando nada muda.
4. **Processos que só consultam a câmera aparecem com `streaming=False`.** O Discord abriu a câmera às 17:24:01 e às 17:29:01 (a cada 5 minutos) sem transmitir, e o Chrome também aparece assim antes de transmitir. Só `streaming=True` deve contar como uso.
5. **O Chrome usa processos auxiliares.** A câmera veio do pid 7040 e o microfone do pid 5900, os dois `chrome.exe`. Para mostrar o nome do app, o caminho basta. Para agrupar por app de verdade (ex.: Teams, Electron), será preciso subir até o processo pai.
6. **Abertura com oscilação.** Ao iniciar, o site abriu e fechou os dispositivos várias vezes em poucos segundos:

   | Dispositivo | Desligou | Religou | Intervalo |
   |---|---|---|---|
   | Microfone | 17:30:54.973 | 17:30:55.233 | 260 ms |
   | Câmera | 17:30:55.229 | 17:30:55.953 | 724 ms |
   | Câmera | 17:30:56.563 | 17:30:57.236 | 673 ms |

   Todos abaixo de 1 s: o debounce de ~1 s no fim do uso (ATV-09) é necessário e suficiente para o ícone não piscar.
7. **Microfone silenciado no app continua "em uso".** O Meet silenciado mantém a sessão de áudio ativa e só descarta o som. O indicador do próprio Windows se comporta igual, e não há API pública para saber se cada app está silenciado. Fica como **limitação conhecida**, a documentar para o usuário.
8. **O microfone exige leitura periódica nesta PoC.** O WASAPI tem eventos (`IAudioSessionNotification` para sessões novas e `IAudioSessionEvents::OnStateChanged` para mudança de estado), mas a PoC não os usou. No produto, vale usar os eventos e manter uma leitura de segurança mais espaçada.

## Verificações

### DEVE
- [x] Detectou o início e o fim de uso de câmera e microfone nos apps do roteiro.
- [x] Mostrou o caminho do executável (Win32 e empacotado).
- [x] Reagiu em menos de 1 s (câmera em milissegundos; microfone em até 250 ms).
- [x] Rodou como usuário comum, sem elevação.
- [ ] Detectou o uso já em andamento ao iniciar. Não testado com um app já transmitindo antes da PoC; a primeira leitura do microfone e o primeiro relatório da câmera indicam que sim.

### NÃO DEVE
- [x] Abrir câmera ou microfone (as APIs só consultam o estado).
- [x] Gerar falso positivo com o Discord e o Chrome apenas consultando a câmera (filtro `streaming=True`).
- [x] Mostrar os "Sons do sistema" como uso do microfone.
- [ ] A PoC não aparece em *Atividade recente*. Não conferido.

## Pendências e riscos

- **Builds anteriores:** testado só na build 26300. A API da câmera existe desde o Windows 10 1703, e o WASAPI desde o Vista; o comportamento do `IMFSensorActivityMonitor` no Windows 10 19041+ ainda precisa ser conferido.
- **Câmeras de rede ou virtuais** (OBS Virtual Camera, câmeras IP) não foram testadas.
- **Microfone por aplicação de áudio exclusiva** (modo exclusivo do WASAPI) não foi testado.
- **Teams, Zoom e Discord em chamada** não foram testados.

## Decisão (confirmada em 14/12/2026)

- **Câmera:** `IMFSensorActivityMonitor` como fonte principal, contando só `streaming=True`.
- **Microfone:** WASAPI (sessões ativas nos endpoints de captura), com os eventos de sessão e uma leitura de segurança.
- **Registro (`ConsentStore`):** deixa de ser fonte principal. Pode servir de complemento em builds antigas, se ainda funcionar nelas.
- A seção 4 da análise e as atividades ATV-05, ATV-06 e ATV-07 foram revistas com base nesta decisão; a ATV-22 foi cancelada (absorvida pela ATV-06).
