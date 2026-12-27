# Análise — Indicador de Uso de Câmera e Microfone para Windows

> Nome: **CamMic Indicator**
> Data: 14/12/2026
> Status: implementada na versão 1.0.0; faltam a rodada final de testes manuais e a publicação na Microsoft Store
> Decisões tomadas durante a implementação: [`Decisoes.md`](Decisoes.md)
> Revisão: 14/12/2026 — fontes de detecção trocadas após as PoCs da Fase 0 (seção 4); compartilhamento de tela e borda removidos do escopo (4.7)

---

## 1. Visão geral

### 1.1 Objetivo
Aplicativo leve para Windows cuja **única** função é avisar o usuário quando a **câmera** e/ou o **microfone** estão sendo usados por qualquer programa, e manter esse aviso visível o tempo todo por meio de um **ícone flutuante** (sempre por cima das outras janelas) enquanto o uso continuar.

### 1.2 Problema
- O Windows 11 já mostra um ícone pequeno na bandeja do sistema, mas ele é fácil de não ver, some quando a barra de tarefas está oculta e fica escondido atrás de jogos ou apresentações em tela cheia.
- Muitas webcams não têm LED, ou têm LED que pode ser desligado.
- Não há nada visível para o microfone, além do ícone na bandeja.
- O usuário quer saber **quem** está usando o dispositivo, não só **se** ele está em uso.

### 1.3 Escopo
**Dentro do escopo**
- Detectar o uso de câmera e microfone por qualquer aplicativo (Win32 e da Store).
- Mostrar um ícone flutuante enquanto houver uso.
- Notificar (toast) quando o uso começa e, opcionalmente, quando termina.
- Mostrar quais aplicativos estão usando cada dispositivo.
- Ícone na bandeja do sistema, com configurações básicas.
- Iniciar junto com o Windows (opcional).

**Fora do escopo (pelo menos no MVP)**
- Bloquear câmera ou microfone (isso é feito nas configurações de privacidade do Windows ou no próprio app de reunião).
- Detectar o compartilhamento de tela e desenhar uma borda em volta do que é compartilhado: removido em 14/12/2026 (ver 4.7).
- Gravar ou transmitir áudio e vídeo.
- Histórico detalhado ou telemetria. Nada sai da máquina. (Um histórico local **opcional**, desligado por padrão, entrou na Fase 3 com a ATV-31; ver seção 9.)
- Monitorar outros sensores (localização, etc.). A localização foi descartada pelo usuário em 18/12/2026 (ATV-33 cancelada).

---

## 2. Público e cenários de uso

| Persona | Cenário |
|---|---|
| Usuário preocupado com privacidade | Quer ter certeza de que nenhum app está ouvindo ou filmando em segundo plano. |
| Profissional em reuniões | Quer ver com clareza se o microfone ainda está aberto depois de sair de uma chamada. |
| Streamer / gamer | Joga em tela cheia e quer saber se o microfone ou a câmera estão ativos sem precisar sair do jogo. |
| Usuário de notebook sem LED na câmera | Precisa de um "LED virtual". |

---

## 3. Requisitos

### 3.1 Requisitos funcionais

| ID | Requisito | Prioridade |
|---|---|---|
| RF01 | Detectar quando a câmera começa e para de ser usada. | Alta |
| RF02 | Detectar quando o microfone começa e para de ser usado. | Alta |
| RF03 | Identificar o(s) aplicativo(s) que estão usando cada dispositivo (nome do executável ou do pacote). | Alta |
| RF04 | Mostrar um **ícone flutuante** sempre por cima enquanto houver uso. | Alta |
| RF05 | O ícone muda de forma conforme o estado: só câmera, só microfone, ou os dois. | Alta |
| RF06 | O ícone pode ser arrastado, e a posição fica salva entre execuções. | Alta |
| RF07 | Passar o mouse ou clicar no ícone mostra a lista de apps em uso. | Média |
| RF08 | Notificação toast quando o uso começa (e, opcionalmente, quando termina). | Média |
| RF09 | Ícone na bandeja com menu: Configurações, Pausar notificações, Sair. | Alta |
| RF10 | Opção de **iniciar junto com o Windows** (ligada por padrão), que pode ser alterada na bandeja, nas Configurações e nas configurações de inicialização do Windows. Ao iniciar com o Windows, o app abre de forma silenciosa, sem janela. Detalhes na seção 8.2. | Alta |
| RF11 | Opção de "ícone sempre visível" (cinza quando nada está em uso) ou "só quando em uso" (padrão). | Baixa |
| RF12 | Lista de apps ignorados (ex.: não notificar o Teams). | Baixa |
| RF13 | Opção para o ícone não aparecer em gravações e compartilhamentos de tela. | Baixa |
| RF14 | Ajuste de tamanho e opacidade do ícone. | Baixa |

### 3.2 Requisitos não funcionais

| ID | Requisito |
|---|---|
| RNF01 | **Leve**: CPU média abaixo de 0,5% em repouso e RAM abaixo de ~50 MB. |
| RNF02 | **Sem privilégios de administrador** para instalar e rodar. |
| RNF03 | **Sem rede**: o app não faz nenhuma conexão de saída. |
| RNF04 | **Não intrusivo**: o ícone nunca rouba o foco nem atrapalha cliques em outras janelas, a não ser que o usuário clique nele. |
| RNF05 | **Latência**: o aviso aparece em menos de 1 segundo depois que o uso começa. |
| RNF06 | **Compatibilidade**: Windows 10 versão 1903 ou mais nova, e Windows 11. |
| RNF07 | Suporte a vários monitores e DPI alto (Per-Monitor V2). |
| RNF08 | **Instância única**: só uma cópia do app roda por vez. |
| RNF09 | Interface em português, com textos isolados para permitir tradução. Desde a ATV-35 também em outros idiomas (27 no total desde 26/12/2026, com árabe e hebraico da direita para a esquerda); o idioma segue o do Windows (inglês, se não houver tradução) ou a escolha nas Configurações. |

---

## 4. Análise técnica: como detectar o uso

Essa é a parte mais crítica do projeto. O Windows **não tem uma única API** que diga "o dispositivo X está sendo usado pelo processo Y". Por isso, cada dispositivo tem a sua fonte. As escolhas abaixo foram confirmadas pelas provas de conceito da Fase 0 ([resultado do registro](poc/resultado-deteccao.md) e [resultado em tempo real](poc/resultado-deteccao-tempo-real.md)).

| Dispositivo | Fonte | Situação |
|---|---|---|
| Câmera | Media Foundation `IMFSensorActivityMonitor` (4.1) | ✅ Escolhida, validada na PoC |
| Microfone | Sessões de áudio WASAPI (4.2) | ✅ Escolhida, validada na PoC |
| Câmera e microfone | Registro do CapabilityAccessManager (4.3) | ❌ Descartada: parou de ser atualizado |
| Tela | Nenhuma fonte sem administrador (4.7) | ❌ Removido do escopo |

### 4.1 Câmera: Media Foundation `IMFSensorActivityMonitor` ✅ (recomendada)

API documentada (Windows 10 1703 ou mais novo) que avisa quais processos estão usando cada câmera. É a mesma informação que o Frame Server, o serviço do Windows que compartilha a câmera entre os apps, usa para controlar o acesso.

**Como funciona:**
- `MFStartup` e `MFCreateSensorActivityMonitor(callback)` → `IMFSensorActivityMonitor::Start()`.
- A cada mudança, o Windows chama `IMFSensorActivitiesReportCallback::OnActivitiesReport` numa thread do Media Foundation, com um relatório completo:
  - `IMFSensorActivitiesReport` → um `IMFSensorActivityReport` por câmera (nome amigável e *symbolic link*);
  - para cada câmera, um `IMFSensorProcessActivity` por processo: **PID**, `GetStreamingState` (transmitindo ou não), modo (`Controller`/`Shared`) e horário do relatório.
- **Regra de detecção:** um processo está usando a câmera quando aparece no relatório com `streaming = TRUE`.
- Processos com `streaming = FALSE` só abriram ou consultaram o dispositivo, sem transmitir imagem. Na PoC, o Discord fazia isso a cada 5 minutos, e o Chrome antes de começar a transmitir. Eles **não** contam como uso.

| Prós | Contras |
|---|---|
| API oficial e documentada | Só serve para câmera |
| Informa o **PID** do processo que usa a câmera | Exige COM (resolvido com o gerador CsWin32) |
| Por evento: CPU parada quando nada muda; aviso em milissegundos | Apps que acessam o hardware sem passar pelo Frame Server não aparecem (raro: drivers proprietários; câmeras virtuais a validar) |
| Não exige administrador e não abre a câmera | |

### 4.2 Microfone: sessões de áudio WASAPI ✅ (recomendada)

Com `IMMDeviceEnumerator` → endpoints de captura (`eCapture`) ativos → `IAudioSessionManager2` → `IAudioSessionEnumerator`, dá para listar as sessões de captura de cada microfone. Uma sessão em `AudioSessionStateActive` significa que o microfone está sendo usado, e `IAudioSessionControl2::GetProcessId` informa o **PID**.

**Como monitorar:**
- Eventos: `IAudioSessionNotification::OnSessionCreated` (sessão nova), `IAudioSessionEvents::OnStateChanged` (ativa/inativa/expirada) e `IMMNotificationClient` (microfone conectado, removido ou trocado).
- Junto com isso, uma **leitura de segurança** a cada 2–5 s, para cobrir eventos perdidos e processos encerrados à força (ver 4.5).
- Descartar a sessão "Sons do sistema" (`IsSystemSoundsSession`) e o próprio processo.
- Toda a parte COM roda numa thread MTA dedicada.

| Prós | Contras |
|---|---|
| API oficial e documentada | Só serve para áudio |
| Informa o **PID** do processo | Exige COM e mais código (CsWin32) |
| Por evento, com aviso em tempo real (na PoC, por leitura a cada 250 ms) | Microfone **silenciado dentro do app** continua com a sessão ativa (ver 4.5) |
| Não exige administrador e não abre o microfone | |

### 4.3 Registro do CapabilityAccessManager ❌ (descartada)

Era a opção recomendada na primeira versão desta análise: o Windows gravava em `HKCU\...\CapabilityAccessManager\ConsentStore\{webcam,microphone}` os valores `LastUsedTimeStart`/`LastUsedTimeStop` de cada app, e `Stop == 0` significava "em uso agora". A PoC da ATV-01 mostrou que **não funciona mais**:
- Na build 26300 (Windows 11), o registro **parou de ser atualizado** em 23/09/2026, provavelmente por uma atualização do Windows.
- O histórico passou para um banco SQLite em `C:\ProgramData\Microsoft\Windows\CapabilityAccessManager`, que **só o SYSTEM** consegue ler (nem administradores). Ler esse banco exigiria um serviço instalado com administrador, o que contraria o RNF02.
- Mesmo assim, o banco só grava o uso **depois que ele termina**. Serve para histórico, não para avisar em tempo real.

Em builds antigas o registro ainda pode funcionar, mas como a 4.1 e a 4.2 cobrem o RNF06 (Windows 10 1903+), ele não é usado.

### 4.4 Outras opções descartadas ❌
- **Tentar abrir a câmera** com Media Foundation ou DirectShow e ver se ela está "ocupada": invasiva. Pode acender o LED, atrapalhar o app legítimo e fazer o nosso app aparecer como "usuário" da câmera no indicador do Windows.
- **ETW / driver de kernel:** poderosa, mas exige administrador e possivelmente assinatura de driver. É complexidade demais para o objetivo do projeto.

### 4.5 Tratamento de casos especiais

| Caso | Estratégia |
|---|---|
| **Processo que só consulta a câmera** (`streaming = FALSE`) | Ignorar. Só `streaming = TRUE` conta como uso. |
| **Abertura com oscilação** | Ao iniciar uma chamada, o app pode ligar e desligar o dispositivo várias vezes (na PoC, até 724 ms desligado). O *debounce* de ~1 s no fim do uso (7.2) evita que o ícone pisque. |
| **App encerrado à força** | A leitura de segurança confere se o PID ainda existe e descarta o uso de processos mortos (até ~5 s). A validar se o Windows já avisa sozinho nesse caso. |
| **Microfone silenciado dentro do app** | A sessão de áudio continua ativa, então o app aparece como "usando o microfone". O indicador do próprio Windows se comporta igual e não há API pública para saber se o app está silenciado. **Limitação conhecida**, explicada ao usuário. Desligar a câmera dentro do app, ao contrário, libera o dispositivo e é detectado. |
| **Vários apps ao mesmo tempo** | Somar todos; o ícone mostra a quantidade e o tooltip lista os apps. |
| **Navegadores e apps com processos auxiliares** (Chrome, Edge, Teams, Electron) | A câmera e o microfone podem vir de PIDs diferentes do mesmo app. Agrupar pelo caminho do executável (todos são `chrome.exe`) e mostrar "Google Chrome", com a observação de que é "uma aba do navegador". |
| **Processo elevado ou protegido** | `QueryFullProcessImageName` com `PROCESS_QUERY_LIMITED_INFORMATION` funciona sem administrador para a maioria dos processos. Se falhar, mostrar o uso mesmo assim, com o PID (um indicador de privacidade não pode esconder um uso). |
| **Câmeras virtuais (OBS, etc.)** | A validar. Registrar como limitação conhecida se não aparecerem. |
| **Acesso negado pela privacidade** | Se o acesso foi negado, o app não consegue usar o dispositivo e não há o que indicar. Sem tratamento especial. |
| **Vários usuários / sessões RDP** | A validar quais processos de outras sessões aparecem. O objetivo é cobrir o usuário logado. |
| **O nosso próprio app** | Ele nunca abre câmera nem microfone. Mesmo assim, o próprio PID é filtrado. |

### 4.6 Pseudocódigo da detecção

```csharp
record DeviceUsage(DeviceKind Kind, string AppId, string DisplayName, DateTime SinceUtc, string Source, int? ProcessId);

// Câmera: o Windows chama este método numa thread do Media Foundation.
void OnActivitiesReport(IMFSensorActivitiesReport report)
{
    var active = new List<DeviceUsage>();
    foreach (var camera in report.Cameras())                // GetCount + GetActivityReport
        foreach (var process in camera.Processes())         // GetProcessCount + GetProcessActivity
            if (process.Streaming)                          // ignora quem só consulta a câmera
                active.Add(ToUsage(DeviceKind.Camera, process.ProcessId, "MediaFoundation"));
    Publish(DeviceKind.Camera, active);                     // evento só se o conjunto mudou
}

// Microfone: relido a cada evento de sessão e na leitura de segurança.
IEnumerable<DeviceUsage> ReadMicrophone()
{
    foreach (var endpoint in enumerator.EnumAudioEndpoints(eCapture, DEVICE_STATE_ACTIVE))
        foreach (var session in endpoint.Activate<IAudioSessionManager2>().Sessions())
            if (session.State == AudioSessionStateActive
                && !session.IsSystemSoundsSession
                && session.ProcessId != Environment.ProcessId)
                yield return ToUsage(DeviceKind.Microphone, session.ProcessId, "WASAPI");
}

DeviceUsage ToUsage(DeviceKind kind, uint pid, string source)
{
    var path = processResolver.ImagePath(pid);              // QueryFullProcessImageName
    return new(kind, AppId: path.ToLowerInvariant(), DisplayName: Path.GetFileName(path), clock.UtcNow, source, (int)pid);
}
```

### 4.7 Compartilhamento de tela ❌ (removido do escopo)

A primeira versão desta análise previa detectar o compartilhamento de tela (RF15) e desenhar uma borda colorida em volta do monitor, da janela ou da área compartilhada (RF16–RF18). Os dois foram **removidos em 14/12/2026**:
- **Detecção:** a única fonte automática encontrada eram as chaves `graphicsCaptureProgrammatic` e `graphicsCaptureWithoutBorder` do `ConsentStore`, que pararam de ser atualizadas junto com as de câmera e microfone (4.3). Não há API documentada que informe, sem administrador, que outro processo está capturando a tela ([resultado da ATV-02](poc/resultado-captura-tela.md)).
- **Borda:** sem detecção automática, ela dependeria só do modo manual, e foi retirada por decisão do produto.

As atividades ATV-24 a ATV-28 e ATV-32 foram canceladas. O RF13 (esconder o **ícone** de gravações e compartilhamentos) continua, porque é sobre o próprio ícone.

---

## 5. Análise técnica: o ícone flutuante

### 5.1 Requisitos da janela
- Sem borda, com fundo transparente e formato circular ou de "pílula".
- **Sempre por cima** (`Topmost` / `HWND_TOPMOST`).
- **Não aparece** na barra de tarefas nem no Alt+Tab.
- **Não rouba o foco** quando aparece.
- Pode ser arrastada; a posição fica salva (com o monitor e o DPI).
- Opção de "atravessar cliques" (click-through), para quando o usuário só quer ver o ícone.

### 5.2 Estilos Win32 envolvidos

| Estilo | Para quê |
|---|---|
| `WS_EX_TOPMOST` | Fica por cima das outras janelas |
| `WS_EX_TOOLWINDOW` | Some da barra de tarefas e do Alt+Tab |
| `WS_EX_NOACTIVATE` | Não rouba o foco |
| `WS_EX_LAYERED` | Transparência por pixel |
| `WS_EX_TRANSPARENT` | Click-through (opcional, alternável) |
| `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` | Esconde o ícone de capturas e compartilhamentos de tela (Windows 10 2004+) — RF13 |

### 5.3 Limitações conhecidas
- **Jogos em tela cheia exclusiva** (DirectX exclusive fullscreen) ficam por cima de qualquer janela topmost. A maioria dos jogos modernos usa "borderless fullscreen", onde o ícone aparece. Nesse caso, o toast e o som servem de alternativa.
- Outros apps topmost podem disputar a posição. Mitigação: reafirmar o `Topmost` periodicamente enquanto o ícone estiver visível.
- Telas seguras (UAC, tela de bloqueio) ficam sempre por cima. Isso é esperado.

### 5.4 Design dos estados do ícone

| Estado | Visual sugerido |
|---|---|
| Nada em uso | Oculto (padrão) ou cinza translúcido (se "sempre visível") |
| Só microfone | Círculo **laranja** com ícone de microfone |
| Só câmera | Círculo **vermelho** com ícone de câmera |
| Câmera + microfone | Pílula vermelha com os dois ícones |
| Notificações pausadas | Ícone com um pequeno "pause" |

- Animação de "pulso" suave por alguns segundos no início do uso, depois parada (para não distrair). Opcional, desligado por padrão: manter o pulso enquanto houver uso (ATV-20).
- Tamanho padrão de 40×40 px (com escala por DPI), ajustável entre 24 e 64 px.
- Opacidade ajustável entre 40% e 100%.
- **Painel:** os apps por dispositivo, com o horário de início, ao passar o mouse sobre o ícone (seção 5.5).

### 5.5 Interações
- **Arrastar:** move o ícone, com encaixe magnético nas bordas da tela.
- **Passar o mouse:** abre o painel com a lista de apps, sem tirar o foco da janela em uso; ele fecha quando o mouse sai do ícone e do painel (decisão do usuário, 26/12/2026).
- **Clique simples:** fixa o painel aberto até um clique fora, `Esc` ou outro clique no ícone.
- **Botão ✕ de cada app no painel:** força o encerramento do app, com confirmação (ATV-36).
- **Clique duplo:** abre as Configurações de Privacidade do Windows (`ms-settings:privacy-webcam` ou `ms-settings:privacy-microphone`).
- **Botão direito:** menu com Ocultar até o próximo uso, Configurações e Sair.

---

## 6. Escolha de tecnologia

| Opção | Prós | Contras | Avaliação |
|---|---|---|---|
| **C# .NET 10 + WPF** | Fácil fazer janela transparente e topmost; acesso simples ao registro; P/Invoke direto; executável único; equipe produtiva | Runtime .NET (pode ir embutido, ~60 MB, ou como pré-requisito) | ✅ **Recomendada** |
| C# + WinUI 3 (Windows App SDK) | Visual moderno (Fluent) | Janelas topmost e transparentes são trabalhosas; empacotamento mais complexo | ⚠️ |
| C++ Win32 puro | Mínimo de RAM e disco | Muito mais código para interface e configurações | ⚠️ Só se o tamanho for crítico |
| Rust + Tauri | Binário pequeno | WebView2 para um ícone é exagero; P/Invoke mais trabalhoso | ❌ |
| Electron | Fácil para quem já sabe web | 100+ MB de RAM para um ícone; contradiz o RNF01 | ❌ |
| Python (pystray/tkinter) | Protótipo rápido | Empacotamento pesado, antivírus costuma reclamar | ❌ (bom só para uma prova de conceito) |

### 6.1 Stack recomendada
- **.NET 10 (LTS) + WPF**
- **H.NotifyIcon.Wpf** (ou `System.Windows.Forms.NotifyIcon`) para o ícone na bandeja
- **Microsoft.Toolkit.Uwp.Notifications** / `CommunityToolkit.WinUI.Notifications` para os toasts
- **CommunityToolkit.Mvvm** para MVVM
- **Microsoft.Windows.CsWin32** para gerar o interop com Media Foundation, Core Audio e Win32 (P/Invoke e COM)
- Configurações em JSON em `%APPDATA%\CamMicIndicator\settings.json`
- Publicação: `dotnet publish -r win-x64 -p:PublishSingleFile=true` (framework-dependent para um executável pequeno, ou self-contained)
- Instalador: **MSIX**, por usuário e sem administrador, distribuído pela Microsoft Store, que assina o pacote. Decisão da ATV-29 (16/12/2026); o Inno Setup foi descartado.

---

## 7. Arquitetura

### 7.1 Visão em camadas

```
┌──────────────────────────────────────────────────────────┐
│                         UI (WPF)                         │
│  FloatingIndicatorWindow   TrayIcon   SettingsWindow     │
│              ▲                ▲             ▲            │
│              └──── IndicatorViewModel ──────┘            │
├──────────────────────────────────────────────────────────┤
│                        Aplicação                         │
│  UsageStateAggregator  →  NotificationService (toast)    │
│          ▲                  SettingsService (JSON)       │
│          │                  StartupService (Run key)     │
├──────────┼───────────────────────────────────────────────┤
│          │                 Detecção                      │
│  IDeviceUsageProvider                                    │
│   ├─ CameraSensorProvider  (Media Foundation – câmera)   │
│   └─ AudioSessionProvider  (WASAPI – microfone)          │
│  ProcessResolver  (PID → caminho; processo ainda vivo?)  │
│  AppInfoResolver  (nome amigável + ícone do app)         │
└──────────────────────────────────────────────────────────┘
```

### 7.2 Componentes

| Componente | Responsabilidade |
|---|---|
| `IDeviceUsageProvider` | Interface: `event UsageChanged`, `IReadOnlyList<DeviceUsage> GetActive()`, `Start()`, `Stop()` |
| `CameraSensorProvider` | Recebe os relatórios do `IMFSensorActivityMonitor` e publica os processos com `streaming = TRUE` (4.1) |
| `AudioSessionProvider` | Eventos WASAPI das sessões de captura numa thread MTA dedicada, mais uma leitura de segurança (4.2) |
| `ProcessResolver` | Converte PID em caminho do executável (`QueryFullProcessImageName`) e confirma que o processo ainda está rodando |
| `AppInfoResolver` | Converte o caminho do executável (ou o pacote do processo) em nome amigável (`FileVersionInfo.FileDescription`, manifesto do pacote) e ícone |
| `UsageStateAggregator` | Junta os provedores, tira duplicatas, aplica a lista de ignorados, calcula o estado (`Idle / Mic / Cam / Both`) e aplica um *debounce* (~300 ms) para evitar piscadas |
| `NotificationService` | Mostra os toasts conforme a configuração |
| `SettingsService` | Lê e grava o JSON de configurações |
| `StartupService` | Liga e desliga o início com o Windows (`HKCU\...\Run`), lê o estado real (inclusive quando o usuário desativou pelo Gerenciador de Tarefas) e corrige o caminho do executável se ele mudar (seção 8.2) |
| `FloatingIndicatorWindow` | A janela flutuante (estilos, arrastar, posição, DPI) |
| `TrayIcon` | Menu da bandeja |

### 7.3 Máquina de estados

```
            mic inicia                 cam inicia
   ┌──────┐ ─────────► ┌─────────┐ ─────────► ┌──────────┐
   │ Idle │            │ MicOnly │            │   Both   │
   └──────┘ ◄───────── └─────────┘ ◄───────── └──────────┘
      │ ▲    mic para                cam para     ▲  │
      │ │                                         │  │
      │ │ cam para   ┌─────────┐   mic inicia     │  │
      │ └─────────── │ CamOnly │ ─────────────────┘  │
      └────────────► └─────────┘ ◄───────────────────┘
        cam inicia                  mic para
```
Cada transição dispara: a atualização do ícone (mostrar, ocultar ou trocar o visual) e, se configurado, um toast.

### 7.4 Fluxo principal

1. O app inicia → mutex de instância única → carrega as configurações.
2. Liga os provedores e faz uma leitura inicial (caso algo já esteja em uso).
3. O Windows avisa (relatório da câmera ou evento de sessão de áudio) → o provedor resolve os PIDs → emite `UsageChanged`.
4. O agregador calcula o novo estado → *debounce* → notifica o ViewModel.
5. A UI mostra ou atualiza o ícone flutuante e envia o toast.
6. Quando o uso termina, o ícone some (ou fica cinza) depois de um atraso de ~1 s.

---

## 8. Configurações (MVP)

### 8.1 Arquivo de configurações

```json
{
  "showFloatingIcon": true,
  "floatingIconMode": "OnlyWhenActive",   // ou "Always"
  "iconSize": 40,
  "iconOpacity": 0.9,
  "position": { "monitor": "\\\\.\\DISPLAY1", "x": 1850, "y": 80 },
  "clickThrough": false,
  "pulseContinuously": false,             // ATV-20: pulso enquanto houver uso
  "hideFromScreenCapture": false,
  "notifyOnStart": true,                  // toasts ligados por padrão (ATV-21: apps confiáveis vão para a lista de ignorados)
  "notifyOnStop": false,
  "startWithWindows": true,
  "historyEnabled": false,                // ATV-31: histórico local opcional, desligado por padrão
  "historyRetentionDays": 30,             // 7, 30 ou 90
  "ignoredApps": []
}
```

> `startWithWindows` guarda a **preferência** do usuário. O estado **real** vem sempre do registro (ver 8.2), porque o usuário pode mudar isso por fora do app.

### 8.2 Iniciar junto com o Windows

Um indicador de privacidade só é útil se estiver rodando **antes** de qualquer app abrir a câmera ou o microfone. Por isso, essa opção vem **ligada por padrão**.

#### 8.2.1 Mecanismos avaliados

| Mecanismo | Admin? | Prós | Contras | Avaliação |
|---|---|---|---|---|
| **Chave `Run` do usuário** (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) | Não | Simples, padrão de mercado; aparece em *Configurações → Apps → Inicialização* e no Gerenciador de Tarefas | Inicia com o pequeno atraso que o Windows aplica aos apps de inicialização | ✅ **Recomendado** (instalação Win32 / Inno Setup) |
| Atalho na pasta Inicializar (`shell:startup`) | Não | Fácil de ver e remover | Atalho quebra se o executável mudar de lugar; mais fácil de apagar sem querer | ⚠️ Alternativa |
| Agendador de Tarefas (gatilho "ao fazer logon") | Não (por usuário) | Permite atraso configurável e reinício automático em caso de falha | Mais complexo; não aparece na lista de apps de inicialização do Windows | ⚠️ Só se precisar reiniciar o app automaticamente |
| **`StartupTask` do MSIX** (`windows.startupTask` no manifesto + `StartupTask.RequestEnableAsync()`) | Não | Forma oficial para apps empacotados; integra com as Configurações do Windows | Só funciona se o app for distribuído como MSIX | ✅ **Obrigatório** se o instalador for MSIX |
| Serviço do Windows | Sim | Roda antes do logon | Serviços não podem mostrar interface na sessão do usuário; exagero para este caso | ❌ |

**Decisão:** a distribuição é MSIX (ATV-29, 16/12/2026), então o app instalado usa o `StartupTask` (`PackagedStartupService`), atrás da mesma interface `IStartupService`. A chave `Run` do HKCU (`StartupService`) continua só para o app sem pacote, rodando de `bin/` ou de `publish/` no desenvolvimento. O app escolhe a implementação pela identidade do pacote (`PackagedApp.IsPackaged`). As seções 8.2.2 a 8.2.5 descrevem a chave `Run`; no pacote, o Windows guarda o estado da tarefa (`StartupTaskState`) e o app nunca reativa uma tarefa desativada pelo usuário (`DisabledByUser`) ou por política.

#### 8.2.2 Como fica no registro

```
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
    CamMicIndicator  (REG_SZ) = "C:\Users\<usuário>\AppData\Local\Programs\CamMicIndicator\CamMicIndicator.exe" --autostart
```
- O caminho fica **entre aspas** (por causa de espaços).
- O argumento `--autostart` indica que o app foi aberto pelo Windows, e não pelo usuário.

#### 8.2.3 Comportamento ao iniciar com o Windows (`--autostart`)
- Abre **em silêncio**: nenhuma janela e nenhum toast de "app iniciado". Só o ícone aparece na bandeja.
- Faz uma **leitura inicial** do uso (relatório da câmera e sessões de áudio). Se algum app já estiver usando a câmera ou o microfone (por exemplo, um app que abriu antes), o ícone flutuante aparece na hora.
- Se já houver outra instância rodando (mutex), a nova sai sem fazer nada.
- Quando aberto **manualmente** (sem `--autostart`) com outra instância já rodando, a instância existente abre a janela de Configurações, para o usuário perceber que o app já está ativo.

#### 8.2.4 Desativado pelo Windows (Gerenciador de Tarefas / Configurações)
O usuário pode desativar o app em *Gerenciador de Tarefas → Aplicativos de inicialização* ou em *Configurações → Apps → Inicialização*. Nesse caso, o Windows **não apaga** a chave `Run`; ele grava o estado em:
```
HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run
    CamMicIndicator  (REG_BINARY)   ← primeiro byte 02 = ativado, 03 = desativado
```
Regras:
- O app **lê** esse valor para mostrar o estado real, mas **nunca escreve** nele. A escolha feita no Windows é do usuário e não deve ser revertida em silêncio.
- Se estiver desativado pelo Windows, as Configurações mostram: *"Desativado nas configurações de inicialização do Windows"* com um botão **Abrir configurações** (`ms-settings:startupapps`).
- O formato desse valor não é documentado. Se não for possível interpretá-lo, o app considera apenas a chave `Run`.

#### 8.2.5 Manter o caminho correto
- A cada execução, o `StartupService` compara o caminho gravado na chave `Run` com o caminho atual do executável (`Environment.ProcessPath`).
- Se a preferência estiver ligada e o caminho for diferente (o app foi movido ou atualizado para outra pasta), o valor é **regravado** com o caminho novo.
- No pacote MSIX não há chave `Run`: a desinstalação feita pelo Windows remove a tarefa de inicialização, o registro de notificações e os dados do pacote.

#### 8.2.6 Onde o usuário controla

| Local | Controle |
|---|---|
| **Pacote MSIX** | Tarefa de inicialização declarada no manifesto, ligada por padrão (`Enabled="true"`) |
| **Menu da bandeja** | Item marcável "Iniciar com o Windows" |
| **Janela de Configurações** | Interruptor "Iniciar junto com o Windows", com o aviso de 8.2.4 quando aplicável |

Os três usam o mesmo `StartupService`, então ficam sempre sincronizados.

#### 8.2.7 Esboço do `StartupService`

```csharp
public sealed class StartupService
{
    const string RunKey      = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string ValueName   = "CamMicIndicator";

    static string Command => $"\"{Environment.ProcessPath}\" --autostart";

    public bool IsRegistered()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(ValueName) is string;
    }

    /// true quando o usuário desativou o app pelo Gerenciador de Tarefas/Configurações.
    public bool IsDisabledByWindows()
    {
        using var k = Registry.CurrentUser.OpenSubKey(ApprovedKey);
        return k?.GetValue(ValueName) is byte[] { Length: > 0 } data && data[0] == 0x03;
    }

    public void Enable()
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        k.SetValue(ValueName, Command, RegistryValueKind.String);
    }

    public void Disable()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        k?.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    /// Chamado a cada inicialização: corrige o caminho se o executável mudou de lugar.
    public void Reconcile(bool preferenceEnabled)
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        var current = k?.GetValue(ValueName) as string;
        if (preferenceEnabled && current != Command) Enable();
        if (!preferenceEnabled && current is not null) Disable();
    }
}
```

---

## 9. Segurança e privacidade

- O app **só consulta** o estado mantido pelo Windows (relatórios da câmera e sessões de áudio); nunca escreve em `ConsentStore`.
- Não abre câmera nem microfone, nunca.
- Nenhuma conexão de rede e nenhuma telemetria.
- Por padrão, não guarda histórico (no máximo um log de depuração local, desligado por padrão).
- Histórico local **opcional** (ATV-31): só se o usuário ligar "Guardar histórico local" nas Configurações. Guarda apenas metadados (dispositivo, app, início e fim de cada uso) em `%APPDATA%\CamMicIndicator\history.jsonl`, nunca áudio, vídeo ou imagens, e nada sai da máquina. A retenção (7, 30 ou 90 dias) apaga os usos antigos a cada início do app e ao longo do uso; "Apagar histórico" apaga tudo, e desligar a opção pergunta se o histórico já guardado também deve ser apagado.
- O executável deve ser **assinado digitalmente** (Authenticode) para evitar alertas do SmartScreen e do antivírus. Um app que "monitora a câmera" pode parecer suspeito para heurísticas.
- O código pode ser aberto, para aumentar a confiança dos usuários.

---

## 10. Riscos

| Risco | Probabilidade | Impacto | Mitigação |
|---|---|---|---|
| A Microsoft mudar o comportamento das APIs de detecção (já aconteceu com o registro, 4.3) | Baixa | Alto | APIs oficiais e documentadas; código isolado atrás de `IDeviceUsageProvider`; testes em cada versão nova do Windows |
| Falsos positivos (processo que só consulta a câmera; processo encerrado à força) | Média | Médio | Filtro `streaming = TRUE`; `ProcessResolver` + leitura de segurança |
| Microfone silenciado dentro do app aparecer como "em uso" | Alta | Baixo | Limitação conhecida, igual à do Windows; explicar no tooltip ou na ajuda |
| App que acessa a câmera sem passar pelo Frame Server não ser detectado | Baixa | Médio | Documentar como limitação |
| Ícone escondido por jogo em tela cheia exclusiva | Média | Baixo | Toast + som opcional |
| Antivírus ou SmartScreen bloquearem | Média | Médio | Assinatura de código; sem comportamento suspeito (sem injeção, sem hooks) |
| Ícone atrapalhar o usuário | Média | Médio | Arrastar, opacidade, click-through, "ocultar até o próximo uso" |

---

## 11. Plano de testes

### 11.1 Matriz de cenários

| # | Cenário | Esperado |
|---|---|---|
| T01 | Abrir o app Câmera do Windows | Ícone vermelho; toast "Câmera em uso: Câmera" |
| T02 | Gravar no Gravador de Voz | Ícone laranja |
| T03 | Chamada no Teams/Zoom com câmera e microfone | Ícone dos dois; tooltip lista o app |
| T04 | Google Meet no Chrome / Edge | Detecta o navegador (processos auxiliares agrupados num único app) |
| T05 | Discord só com áudio | Só microfone |
| T06 | OBS capturando a webcam | Câmera em uso pelo OBS |
| T07 | Encerrar à força (kill) o app durante o uso | Ícone some em até ~5 s (leitura de segurança com o `ProcessResolver`) |
| T08 | Dois apps usando o microfone; fechar um | Continua em uso; lista atualizada |
| T09 | Iniciar o indicador com a câmera já em uso | Detecta logo na inicialização |
| T10 | Arrastar o ícone para o segundo monitor (DPI diferente) e reiniciar | Volta para a mesma posição, no tamanho certo |
| T11 | Jogo em borderless fullscreen | Ícone visível |
| T12 | Compartilhar a tela com "ocultar da captura" ligado | Ícone não aparece na captura |
| T13 | Monitoramento por 8 h | CPU < 0,5%, sem vazamento de memória |
| T14 | Windows 10 22H2 e Windows 11 24H2/25H2 | Mesmo comportamento |
| T15 | Ligar "Iniciar com o Windows" e reiniciar o PC | App abre em silêncio (só bandeja), sem janela nem toast |
| T16 | Reiniciar o PC com uma chamada que abre sozinha no logon (ex.: Teams) | Uso detectado na leitura inicial |
| T17 | Desativar o app no Gerenciador de Tarefas → Inicialização | Configurações mostram "Desativado pelo Windows"; o app não reativa sozinho |
| T18 | Mover a pasta do app e abri-lo manualmente | Chave `Run` atualizada com o novo caminho |
| T19 | Desligar a opção pela bandeja | Valor removido da chave `Run`; a opção aparece desligada nas Configurações |
| T20 | Desinstalar o app | Nenhuma entrada de inicialização sobra no registro |
| T21 | Silenciar o microfone dentro do Meet | Continua "microfone em uso" (limitação conhecida, 4.5) |
| T22 | Discord aberto, sem chamada | Nenhum uso (o Discord só consulta a câmera, `streaming = FALSE`) |
| T23 | Ligar uma chamada no Meet (oscilação na abertura) | O ícone acende uma vez, sem piscar |

### 11.2 Testes automatizados
- Unitários do `UsageStateAggregator` e da máquina de estados, com um provedor falso.
- Unitários dos provedores de câmera e microfone com fontes falsas (relatórios e sessões simulados), sem COM real.
- Unitários do `StartupService` com uma chave de teste em `HKCU\Software\CamMicIndicatorTests`.
- Testes manuais e exploratórios para a interface e os apps reais (matriz acima).

---

## 12. Roadmap

### Fase 0: Prova de conceito (1–2 dias)
- ~~Console app que lê o registro~~: feito; o registro não funciona mais (4.3).
- Console app com Media Foundation e WASAPI que imprime "Câmera/Mic em uso por X" em tempo real: feito (`tools/PocLiveDetection`).
- ~~Procurar uma fonte para a captura de tela sem administrador (ATV-02)~~: feito; não há (4.7).

### Fase 1: MVP (1–2 semanas)
- `CameraSensorProvider` (Media Foundation) + `AudioSessionProvider` (WASAPI) + `ProcessResolver`.
- Ícone flutuante com os estados, arrastar, salvar posição, tooltip com os apps.
- Bandeja com menu Sair / Iniciar com o Windows.
- `StartupService` com a chave `Run`, inicialização silenciosa (`--autostart`) e correção automática do caminho.
- Toast quando o uso começa.

### Fase 2: Polimento
- Janela de configurações completa (tamanho, opacidade, click-through, apps ignorados).
- Ocultar da captura de tela.
- Ícones dos apps no painel.
- Instalador e assinatura de código.

### Fase 3: Extras (opcional)
- Histórico local opcional ("quem usou a câmera hoje").
- ~~Outros recursos de privacidade (localização).~~ Descartado em 18/12/2026 (ATV-33 cancelada).
- ~~Atalho global para mostrar ou ocultar o ícone.~~ Descartado em 18/12/2026 (ATV-34 cancelada).
- Mais idiomas: 27 no total (ATV-35).

---

## 13. Critérios de aceite do MVP

- [ ] Ao abrir qualquer app que use a câmera, o ícone aparece em menos de 1 s.
- [ ] Ao abrir qualquer app que use o microfone, o ícone aparece em menos de 1 s.
- [ ] O ícone mostra corretamente se é câmera, microfone ou os dois.
- [ ] O ícone fica por cima das janelas normais e não rouba o foco.
- [ ] O ícone pode ser arrastado e mantém a posição depois de reiniciar.
- [ ] O tooltip mostra o nome dos apps em uso.
- [ ] O ícone some quando todo uso termina, inclusive quando o app é encerrado à força.
- [ ] Roda sem administrador, sem acesso à rede e com CPU < 0,5% em repouso.
- [ ] Com "Iniciar com o Windows" ligado (padrão), o app abre em silêncio a cada logon e já detecta usos que estavam em andamento.
- [ ] Ligar e desligar a opção pela bandeja ou pelas Configurações reflete imediatamente no registro, e o app respeita a desativação feita pelo Windows.

---

## 14. Referências

- Configurações de privacidade do Windows: `ms-settings:privacy-webcam`, `ms-settings:privacy-microphone`
- Media Foundation: `MFCreateSensorActivityMonitor`, `IMFSensorActivityMonitor`, `IMFSensorActivitiesReportCallback`, `IMFSensorProcessActivity`
- Core Audio APIs: `IMMDeviceEnumerator`, `IAudioSessionManager2`, `IAudioSessionControl2`, `IAudioSessionNotification`, `IAudioSessionEvents`
- Win32 `QueryFullProcessImageName` (kernel32)
- Gerador de interop: [CsWin32](https://github.com/microsoft/CsWin32)
- `SetWindowDisplayAffinity` com `WDA_EXCLUDEFROMCAPTURE`
- Extended Window Styles: `WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`, `WS_EX_TRANSPARENT`, `WS_EX_LAYERED`
