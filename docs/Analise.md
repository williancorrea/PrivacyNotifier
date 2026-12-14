# Análise — Indicador de Uso de Câmera e Microfone para Windows

> Nome provisório: **CamMic Indicator**
> Data: 14/12/2026
> Status: análise / pré-desenvolvimento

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
- **Borda vermelha configurável** ao redor do monitor, janela ou área que está sendo compartilhada (Fase 2; ver 4.7 e 5.6).

**Fora do escopo (pelo menos no MVP)**
- Bloquear câmera, microfone ou compartilhamento de tela (isso é feito nas configurações de privacidade do Windows ou no próprio app de reunião).
- Gravar ou transmitir áudio e vídeo.
- Histórico detalhado ou telemetria. Nada sai da máquina.
- Monitorar outros sensores (localização, etc.). Pode entrar no futuro, porque usam o mesmo mecanismo.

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
| RF10 | Opção de **iniciar junto com o Windows** (ligada por padrão), que pode ser alterada na bandeja, nas Configurações e no instalador. Ao iniciar com o Windows, o app abre de forma silenciosa, sem janela. Detalhes na seção 8.2. | Alta |
| RF11 | Opção de "ícone sempre visível" (cinza quando nada está em uso) ou "só quando em uso" (padrão). | Baixa |
| RF12 | Lista de apps ignorados (ex.: não notificar o Teams). | Baixa |
| RF13 | Opção para o ícone não aparecer em gravações e compartilhamentos de tela. | Baixa |
| RF14 | Ajuste de tamanho e opacidade do ícone. | Baixa |
| RF15 | Detectar, quando o Windows permitir, que a tela está sendo capturada ou compartilhada e por qual app (ver 4.7). | Média |
| RF16 | Mostrar uma **borda colorida** (vermelha por padrão) ao redor do monitor, janela ou área compartilhada, sem bloquear cliques (ver 5.6). | Média |
| RF17 | Borda configurável: cor, espessura, opacidade, estilo (contínua, tracejada ou pulsante), etiqueta "Compartilhando" e se aparece ou não para quem assiste. | Média |
| RF18 | Ativar a borda **manualmente** (menu da bandeja ou atalho de teclado), escolhendo monitor, janela ou área, para os casos em que a detecção automática não funciona ou não sabe o alvo. | Média |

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
| RNF09 | Interface em português, com textos isolados para permitir tradução no futuro. |

---

## 4. Análise técnica: como detectar o uso

Essa é a parte mais crítica do projeto. O Windows **não tem uma API pública e documentada** que diga "o dispositivo X está sendo usado pelo processo Y". Abaixo estão as alternativas avaliadas.

### 4.1 Opção A: Registro do CapabilityAccessManager ✅ (recomendada)

A partir do Windows 10 1903, o Windows registra cada acesso a recursos protegidos pelas configurações de privacidade (câmera, microfone, localização...). É essa mesma informação que alimenta o ícone de privacidade da bandeja e a tela *Configurações → Privacidade → Câmera → "Atividade recente"*.

**Caminhos no registro (usuário atual, só leitura):**
```
HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam
HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone
```

**Estrutura:**
```
ConsentStore\webcam
├── Microsoft.WindowsCamera_8wekyb3d8bbwe        ← apps empacotados (Store/MSIX)
│     LastUsedTimeStart  (QWORD, FILETIME)
│     LastUsedTimeStop   (QWORD, FILETIME)
└── NonPackaged                                  ← apps Win32 "clássicos"
      └── C:#Program Files#Google#Chrome#Application#chrome.exe
            LastUsedTimeStart
            LastUsedTimeStop
```
- Em apps não empacotados, o nome da subchave é o caminho do executável com `\` trocado por `#`.
- **Regra de detecção:** `LastUsedTimeStop == 0` (e `LastUsedTimeStart > 0`) significa que o app está **usando o dispositivo agora**.
- Existe uma árvore parecida em `HKLM\...\ConsentStore`, com entradas de serviços e do sistema. Vale ler as duas árvores, já que a leitura não exige privilégio de administrador.

**Como monitorar:**
- `RegNotifyChangeKeyValue` com `bWatchSubtree = TRUE` e o filtro `REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_CHANGE_NAME`, nas chaves `webcam` e `microphone`. O app só acorda quando algo muda, então o custo de CPU fica praticamente em zero.
- Junto com isso, um **polling de segurança** a cada 2–5 s, para cobrir notificações perdidas e para validar entradas "presas" (ver 4.5).

| Prós | Contras |
|---|---|
| Cobre câmera **e** microfone com o mesmo código | Não é uma API documentada oficialmente; a Microsoft pode mudar o formato |
| Identifica o app (caminho ou pacote) | Se um app trava, a entrada pode ficar com `Stop = 0` (falso positivo) |
| Não exige administrador | Apps que acessam o hardware sem passar pelo sistema de privacidade não aparecem (raro: drivers proprietários, algumas câmeras virtuais) |
| Não interfere no dispositivo | Não informa o PID, só o caminho ou o pacote |
| É o mesmo mecanismo que o próprio Windows usa | |

### 4.2 Opção B: Sessões de áudio WASAPI (só microfone) ➕ complementar

Com `IMMDeviceEnumerator` → endpoints de captura (`eCapture`) → `IAudioSessionManager2` → `IAudioSessionEnumerator`, dá para listar as sessões de captura. Quando uma sessão está em `AudioSessionStateActive`, o microfone está sendo usado, e `IAudioSessionControl2::GetProcessId` informa o **PID**.

| Prós | Contras |
|---|---|
| API oficial e documentada | Só serve para áudio (não ajuda com a câmera) |
| Informa o PID exato e funciona em tempo real (eventos `OnSessionCreated` / `OnStateChanged`) | Exige COM e mais código |
| Ajuda a confirmar ou descartar falsos positivos da opção A | Algumas sessões aparecem como "System Sounds" ou svchost |

**Uso sugerido:** depois do MVP, como **fonte secundária** para o microfone, para enriquecer a informação (PID) e conferir o resultado da opção A.

### 4.3 Opção C: Tentar abrir a câmera ❌ (descartada)
Tentar abrir a câmera com Media Foundation ou DirectShow e ver se ela está "ocupada".
- **Descartada** porque é invasiva: pode acender o LED, atrapalhar o app legítimo e disparar o próprio indicador de privacidade do Windows com o nosso app como "usuário" da câmera.

### 4.4 Opção D: ETW / driver de kernel ❌ (descartada)
É poderosa, mas exige administrador e possivelmente assinatura de driver. É complexidade demais para o objetivo do projeto.

### 4.5 Tratamento de casos especiais

| Caso | Estratégia |
|---|---|
| **Entrada "presa"** (o app travou com `Stop = 0`) | Para NonPackaged: conferir se existe processo rodando com aquele caminho (`Process.GetProcesses()` + `MainModule.FileName`, ou `QueryFullProcessImageName`). Se não existir, ignorar a entrada. Para apps empacotados: conferir se há processo do pacote (via `GetPackageFullName` do processo). |
| **Vários apps ao mesmo tempo** | Somar todos; o ícone mostra a quantidade e o tooltip lista os apps. |
| **Navegadores** (Chrome, Edge, Firefox) | O registro mostra só o executável do navegador, não a aba. Mostrar "Google Chrome", com a observação de que é "uma aba do navegador". |
| **Câmeras virtuais (OBS, etc.)** | Aparecem quando o app consumidor abre o dispositivo, desde que passe pelo Frame Server. Registrar como limitação conhecida. |
| **Acesso negado pela privacidade** | Se o acesso foi negado, o app não consegue usar o dispositivo e não há o que indicar. Sem tratamento especial. |
| **Vários usuários / sessões RDP** | O HKCU cobre só o usuário logado, o que é suficiente para o objetivo. |
| **O nosso próprio app** | Ele nunca abre câmera nem microfone, então nunca aparece na lista. |

### 4.6 Pseudocódigo da detecção (opção A)

```csharp
record DeviceUsage(DeviceKind Kind, string AppId, string DisplayName, DateTime Since);

IEnumerable<DeviceUsage> ReadActive(DeviceKind kind)
{
    string sub = kind == DeviceKind.Camera ? "webcam" : "microphone";
    foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
    {
        using var store = root.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\{sub}");
        if (store is null) continue;

        // Apps empacotados
        foreach (var name in store.GetSubKeyNames().Where(n => n != "NonPackaged"))
            if (TryActive(store, name, out var since))
                yield return new(kind, name, PackageDisplayName(name), since);

        // Apps Win32
        using var np = store.OpenSubKey("NonPackaged");
        if (np is null) continue;
        foreach (var name in np.GetSubKeyNames())
            if (TryActive(np, name, out var since))
            {
                var exePath = name.Replace('#', '\\');
                if (IsProcessRunning(exePath))          // descarta entradas "presas"
                    yield return new(kind, exePath, FileDescription(exePath), since);
            }
    }
}

bool TryActive(RegistryKey parent, string name, out DateTime since)
{
    using var k = parent.OpenSubKey(name);
    long start = Convert.ToInt64(k?.GetValue("LastUsedTimeStart") ?? 0L);
    long stop  = Convert.ToInt64(k?.GetValue("LastUsedTimeStop")  ?? 0L);
    since = start > 0 ? DateTime.FromFileTimeUtc(start) : default;
    return start > 0 && stop == 0;
}
```

### 4.7 Detecção de compartilhamento de tela

**Resposta curta:** dá para saber, em boa parte dos casos, **que** a tela está sendo capturada e **por qual app**. Mas o Windows **não informa qual monitor, janela ou área** está sendo capturado por outro programa. Por isso, a borda combina detecção automática com escolha do alvo pelo usuário (ver 5.6.1).

#### Como os apps capturam a tela

| Técnica | Quem usa (exemplos) | Dá para detectar? | Dá para saber o alvo? |
|---|---|---|---|
| **Windows Graphics Capture (WGC)**, a API moderna | Navegadores modernos (Meet e Teams web), Teams novo, Ferramenta de Captura, vários apps de reunião | ⚠️ Parcialmente, pelo registro (abaixo) | ❌ |
| DXGI Desktop Duplication | OBS (modo monitor), alguns clientes de reunião e acesso remoto | ❌ Sem API pública | ❌ |
| GDI (`BitBlt` da tela) | Apps antigos, alguns acessos remotos | ❌ | ❌ |

#### Fonte 1: registro do CapabilityAccessManager (automático)
Nas versões recentes do Windows 11, o mesmo `ConsentStore` usado para câmera e microfone também registra a captura de tela feita pela API moderna (WGC), em chaves como:
```
...\CapabilityAccessManager\ConsentStore\graphicsCaptureProgrammatic
...\CapabilityAccessManager\ConsentStore\graphicsCaptureWithoutBorder
```
- A regra é a mesma da seção 4.1 (`LastUsedTimeStop == 0` significa que está em uso), então o `CapabilityAccessProvider` pode ser reaproveitado com um terceiro tipo de dispositivo: `Screen`.
- ⚠️ **A validar na Fase 0:** em quais versões do Windows essas chaves existem, e quais apps (Teams, Zoom, Meet no Chrome/Edge, Discord, OBS) realmente aparecem nelas. No Windows 10, esse recurso provavelmente não existe.
- Quando um app usa WGC **com** borda, o próprio Windows já desenha uma borda amarela fina. A nossa borda é mais visível, configurável e funciona também com a captura **sem** borda.

#### Fonte 2: heurísticas por app (opcional, frágil)
Zoom, Teams e o Chrome/Edge abrem barras ou molduras próprias durante o compartilhamento ("Você está compartilhando a tela", "Parar compartilhamento"). Dá para detectar essas janelas por classe ou título com `EnumWindows` e `SetWinEventHook`.
- Às vezes isso indica o alvo (por exemplo, a moldura do app fica em volta do monitor compartilhado).
- **Frágil:** quebra quando o app é atualizado ou muda de idioma. Só entra como "perfis de app" na Fase 3, desligados por padrão.

#### Fonte 3: o usuário (manual)
Pela bandeja ou por um atalho (ex.: `Ctrl+Alt+B`), o usuário escolhe "Estou compartilhando: Monitor 2 / esta janela / esta área". É o único jeito de saber o alvo com certeza, e funciona com qualquer app e qualquer técnica de captura.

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
| Tela sendo compartilhada | Ícone de monitor **roxo** na pílula (junto com câmera e microfone, se houver) |
| Notificações pausadas | Ícone com um pequeno "pause" |

- Animação de "pulso" suave por alguns segundos no início do uso, depois parada (para não distrair).
- Tamanho padrão de 40×40 px (com escala por DPI), ajustável entre 24 e 64 px.
- Opacidade ajustável entre 40% e 100%.
- **Tooltip / popup:** "Câmera: Microsoft Teams (desde 14:32) · Microfone: Teams, Discord".

### 5.5 Interações
- **Arrastar:** move o ícone, com encaixe magnético nas bordas da tela.
- **Clique simples:** abre ou fecha o painel com a lista de apps.
- **Clique duplo:** abre as Configurações de Privacidade do Windows (`ms-settings:privacy-webcam` ou `ms-settings:privacy-microphone`).
- **Botão direito:** menu com Ocultar até o próximo uso, Mostrar borda de compartilhamento, Configurações e Sair.

### 5.6 Borda de compartilhamento de tela

Uma moldura colorida (vermelha por padrão) desenhada na borda do monitor, da janela ou da área compartilhada. Ela lembra o usuário, o tempo todo, **o que** os outros estão vendo.

#### 5.6.1 Quando a borda aparece e onde

| Situação | Onde a borda aparece |
|---|---|
| **Automático:** captura detectada pelo registro (4.7), alvo desconhecido | No alvo padrão configurado: **todos os monitores** (padrão), só o monitor principal ou um monitor escolhido |
| **Automático + perfil de app** (Fase 3) | No alvo que a heurística do app indicar (ex.: Zoom → monitor com a moldura do Zoom) |
| **Manual: monitor** | Em volta do monitor escolhido no menu |
| **Manual: janela** | Em volta da janela escolhida (o usuário clica nela, como no "selecionar janela" de apps de captura). A borda **acompanha** a janela quando ela é movida ou redimensionada |
| **Manual: área** | Em volta de um retângulo que o usuário desenha na tela (como na Ferramenta de Captura) |

- No modo **automático**, a borda some sozinha quando a captura termina (após ~1 s de *debounce*).
- No modo **manual**, a borda fica até o usuário desligar (bandeja, atalho ou clique na etiqueta, ver 5.6.3). Se a janela-alvo for fechada, a borda some.
- Se a detecção automática ligar a borda em "todos os monitores", um toast oferece: *"Tela sendo compartilhada pelo Zoom. Qual monitor?"* com botões por monitor, para restringir a borda.

#### 5.6.2 Implementação

**Por que 4 faixas, e não uma janela transparente do tamanho da tela:** uma janela "tela cheia" transparente, mesmo que deixe os cliques passarem, pode fazer o Windows achar que há um app em tela cheia (o que silencia notificações e afeta otimizações de jogos), além de custar mais para a composição da tela. Quatro janelas finas (superior, inferior, esquerda, direita) evitam esses problemas.

| Item | Como |
|---|---|
| Janelas | 4 janelas WPF por alvo, com `WS_EX_TOPMOST`, `WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`, `WS_EX_LAYERED` e **`WS_EX_TRANSPARENT`** (cliques sempre passam para o que está embaixo) |
| Monitor | Usa `rcMonitor` (o monitor inteiro, inclusive a barra de tarefas), e não `rcWork`. A borda fica **por dentro** do monitor |
| Janela-alvo | Limites lidos com `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` (ignora as bordas invisíveis de redimensionamento). Movimento acompanhado com `SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE)` filtrado para o processo da janela; também observa minimizar, restaurar e fechar |
| Área | Janela de seleção em tela cheia, temporária, com fundo escurecido: o usuário arrasta o retângulo e `Esc` cancela |
| DPI / multimonitor | Coordenadas em pixels físicos (Per-Monitor V2); a espessura é escalada pelo DPI de cada monitor |
| Aparecer ou não para quem assiste | `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` **ligado por padrão**: só o usuário vê a borda, quem assiste não. Pode ser desligado se o usuário quiser que os outros vejam a moldura |
| Desempenho | As faixas só são redesenhadas quando mudam de posição ou de estilo; a animação de pulso usa a composição da GPU (opacidade) e pode ser desligada |

#### 5.6.3 Opções de personalização

| Opção | Valores | Padrão |
|---|---|---|
| Cor | Paleta pronta (vermelho, laranja, amarelo, verde, azul, roxo) + campo hexadecimal | `#E81123` (vermelho) |
| Espessura | 2 a 16 px | 4 px |
| Opacidade | 30% a 100% | 90% |
| Estilo | Contínua / Tracejada / Pulsante | Contínua |
| Etiqueta | Mostrar uma pequena etiqueta no centro superior: *"● Compartilhando — Zoom"*. Ao clicar nela, a borda é ocultada (é o único ponto clicável) | Ligada |
| Visível para quem assiste | Sim / Não (5.6.2) | Não |
| Alvo padrão no modo automático | Todos os monitores / Monitor principal / Monitor X | Todos os monitores |
| Atalho de teclado | Ligar ou desligar a borda manual (`RegisterHotKey`) | `Ctrl+Alt+B` |

#### 5.6.4 Limitações (precisam ficar claras para o usuário)
- **Não há como saber automaticamente** qual monitor, janela ou área outro app está capturando. A borda automática usa o alvo padrão, e o usuário ajusta.
- Apps que capturam por Desktop Duplication ou GDI **não são detectados** automaticamente; nesses casos só o modo manual funciona.
- Jogos em tela cheia exclusiva ficam por cima da borda (mesma limitação do ícone, 5.3).
- No modo janela, se outra janela ficar por cima da janela compartilhada, a borda continua visível por cima de tudo (é topmost). Isso é intencional: mostra onde está o conteúdo compartilhado.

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
- Configurações em JSON em `%APPDATA%\CamMicIndicator\settings.json`
- Publicação: `dotnet publish -r win-x64 -p:PublishSingleFile=true` (framework-dependent para um executável pequeno, ou self-contained)
- Instalador: **MSIX** ou **Inno Setup** (por usuário, sem administrador)

---

## 7. Arquitetura

### 7.1 Visão em camadas

```
┌──────────────────────────────────────────────────────────┐
│                         UI (WPF)                         │
│  FloatingIndicatorWindow   TrayIcon   SettingsWindow     │
│  ShareBorderOverlay (4 faixas)   AreaPickerWindow        │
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
│   ├─ CapabilityAccessProvider  (registro – câm/mic/tela) │
│   ├─ AudioSessionProvider      (WASAPI – mic, fase 2)    │
│   └─ ShareAppHeuristics        (perfis de app, fase 3)   │
│  ShareTargetTracker (segue monitor/janela/área)          │
│  ProcessValidator (descarta entradas "presas")           │
│  AppInfoResolver  (nome amigável + ícone do app)         │
└──────────────────────────────────────────────────────────┘
```

### 7.2 Componentes

| Componente | Responsabilidade |
|---|---|
| `IDeviceUsageProvider` | Interface: `event UsageChanged`, `IReadOnlyList<DeviceUsage> GetActive()`, `Start()`, `Stop()` |
| `CapabilityAccessProvider` | Observa o registro com `RegNotifyChangeKeyValue` numa thread em segundo plano, mais um polling de segurança |
| `AudioSessionProvider` | (Fase 2) Eventos WASAPI para o microfone |
| `ProcessValidator` | Confirma que o processo de uma entrada ainda está rodando |
| `AppInfoResolver` | Converte caminho ou pacote em nome amigável (`FileVersionInfo.FileDescription`, manifesto do pacote) e ícone |
| `UsageStateAggregator` | Junta os provedores, tira duplicatas, aplica a lista de ignorados, calcula o estado (`Idle / Mic / Cam / Both`) e aplica um *debounce* (~300 ms) para evitar piscadas |
| `NotificationService` | Mostra os toasts conforme a configuração |
| `SettingsService` | Lê e grava o JSON de configurações |
| `StartupService` | Liga e desliga o início com o Windows (`HKCU\...\Run`), lê o estado real (inclusive quando o usuário desativou pelo Gerenciador de Tarefas) e corrige o caminho do executável se ele mudar (seção 8.2) |
| `FloatingIndicatorWindow` | A janela flutuante (estilos, arrastar, posição, DPI) |
| `ShareBorderOverlay` | As 4 faixas da borda de compartilhamento: estilo, cor, etiqueta, exclusão da captura |
| `ShareTargetTracker` | Calcula e acompanha o retângulo do alvo (monitor, janela via `SetWinEventHook` ou área fixa) |
| `AreaPickerWindow` | Seleção de área ou janela pelo usuário |
| `HotkeyService` | Atalho global para ligar e desligar a borda manual |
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
3. O registro muda → o provedor relê as chaves → valida os processos → emite `UsageChanged`.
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
  "hideFromScreenCapture": false,
  "notifyOnStart": true,
  "notifyOnStop": false,
  "startWithWindows": true,
  "ignoredApps": [],
  "shareBorder": {
    "enabled": true,
    "autoDetect": true,
    "autoTarget": "AllMonitors",          // "AllMonitors" | "PrimaryMonitor" | "SpecificMonitor"
    "specificMonitor": null,
    "color": "#E81123",
    "thickness": 4,
    "opacity": 0.9,
    "style": "Solid",                     // "Solid" | "Dashed" | "Pulse"
    "showLabel": true,
    "visibleToViewers": false,
    "hotkey": "Ctrl+Alt+B"
  }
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

**Decisão:** usar a chave `Run` do HKCU na versão Win32. Se no futuro houver distribuição MSIX, trocar a implementação do `StartupService` por `StartupTask`, mantendo a mesma interface.

#### 8.2.2 Como fica no registro

```
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
    CamMicIndicator  (REG_SZ) = "C:\Users\<usuário>\AppData\Local\Programs\CamMicIndicator\CamMicIndicator.exe" --autostart
```
- O caminho fica **entre aspas** (por causa de espaços).
- O argumento `--autostart` indica que o app foi aberto pelo Windows, e não pelo usuário.

#### 8.2.3 Comportamento ao iniciar com o Windows (`--autostart`)
- Abre **em silêncio**: nenhuma janela e nenhum toast de "app iniciado". Só o ícone aparece na bandeja.
- Faz uma **leitura inicial** do registro de uso. Se algum app já estiver usando a câmera ou o microfone (por exemplo, um app que abriu antes), o ícone flutuante aparece na hora.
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
- O **desinstalador** remove o valor `CamMicIndicator` da chave `Run` (e da `StartupApproved\Run`, se existir).

#### 8.2.6 Onde o usuário controla

| Local | Controle |
|---|---|
| **Instalador** | Caixa "Iniciar junto com o Windows", marcada por padrão |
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

- O app **só lê** o registro; nunca escreve em `ConsentStore`.
- Não abre câmera nem microfone, nunca.
- Nenhuma conexão de rede e nenhuma telemetria.
- Não guarda histórico (no máximo um log de depuração local, desligado por padrão).
- O executável deve ser **assinado digitalmente** (Authenticode) para evitar alertas do SmartScreen e do antivírus. Um app que "monitora a câmera" pode parecer suspeito para heurísticas.
- O código pode ser aberto, para aumentar a confiança dos usuários.

---

## 10. Riscos

| Risco | Probabilidade | Impacto | Mitigação |
|---|---|---|---|
| A Microsoft mudar o formato do registro do CapabilityAccessManager | Baixa/Média | Alto | Isolar o código atrás de `IDeviceUsageProvider`; ter o WASAPI como alternativa para o microfone; testes em cada versão nova do Windows |
| Falsos positivos (entradas "presas") | Média | Médio | `ProcessValidator` + polling periódico |
| App que acessa a câmera sem passar pelo Frame Server não ser detectado | Baixa | Médio | Documentar como limitação |
| Ícone escondido por jogo em tela cheia exclusiva | Média | Baixo | Toast + som opcional |
| Antivírus ou SmartScreen bloquearem | Média | Médio | Assinatura de código; sem comportamento suspeito (sem injeção, sem hooks) |
| Ícone atrapalhar o usuário | Média | Médio | Arrastar, opacidade, click-through, "ocultar até o próximo uso" |
| Chaves de captura de tela (`graphicsCapture*`) não existirem ou não registrarem os apps principais | Média | Médio | Validar na Fase 0; o modo manual funciona de qualquer jeito |
| Borda automática no monitor errado (alvo desconhecido) | Alta | Baixo | Padrão "todos os monitores" + toast para escolher o monitor + modo manual |
| Borda atrapalhar a visão ou os cliques | Baixa | Médio | `WS_EX_TRANSPARENT`, espessura e opacidade ajustáveis, atalho para ocultar |

---

## 11. Plano de testes

### 11.1 Matriz de cenários

| # | Cenário | Esperado |
|---|---|---|
| T01 | Abrir o app Câmera do Windows | Ícone vermelho; toast "Câmera em uso: Câmera" |
| T02 | Gravar no Gravador de Voz | Ícone laranja |
| T03 | Chamada no Teams/Zoom com câmera e microfone | Ícone dos dois; tooltip lista o app |
| T04 | Google Meet no Chrome / Edge | Detecta o executável do navegador |
| T05 | Discord só com áudio | Só microfone |
| T06 | OBS capturando a webcam | Câmera em uso pelo OBS |
| T07 | Encerrar à força (kill) o app durante o uso | Ícone some em até ~5 s (validação de processo) |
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
| T21 | Compartilhar a tela inteira no Google Meet (Chrome/Edge) | Captura detectada; borda vermelha no(s) monitor(es) do alvo padrão; etiqueta "Compartilhando — Chrome" |
| T22 | Compartilhar no Teams e no Zoom | Registrar se a detecção automática funciona em cada um (alimenta a tabela de compatibilidade) |
| T23 | Borda manual numa janela; mover e redimensionar a janela | A borda acompanha sem atraso visível |
| T24 | Borda manual numa área desenhada | A borda fica exatamente no retângulo escolhido, em DPI 100% e 150% |
| T25 | Clicar e digitar em algo embaixo da borda | Cliques e teclado passam normalmente |
| T26 | Gravar a tela com "visível para quem assiste" desligado e depois ligado | A borda não aparece e depois aparece na gravação |
| T27 | Mudar cor, espessura e estilo nas Configurações | A borda é atualizada na hora |
| T28 | Atalho `Ctrl+Alt+B` | Liga e desliga a borda manual |

### 11.2 Testes automatizados
- Unitários do `UsageStateAggregator` e da máquina de estados, com um provedor falso.
- Unitários do parser de registro, com uma chave de teste em `HKCU\Software\CamMicIndicatorTests`.
- Testes manuais e exploratórios para a interface e os apps reais (matriz acima).

---

## 12. Roadmap

### Fase 0: Prova de conceito (1–2 dias)
- Console app que lê o registro e imprime "Câmera/Mic em uso por X" em tempo real.
- Validar nos apps do plano de testes.
- Verificar se as chaves `graphicsCaptureProgrammatic` / `graphicsCaptureWithoutBorder` existem e quais apps de reunião aparecem nelas ao compartilhar a tela.

### Fase 1: MVP (1–2 semanas)
- `CapabilityAccessProvider` + `ProcessValidator`.
- Ícone flutuante com os estados, arrastar, salvar posição, tooltip com os apps.
- Bandeja com menu Sair / Iniciar com o Windows.
- `StartupService` com a chave `Run`, inicialização silenciosa (`--autostart`) e correção automática do caminho.
- Toast quando o uso começa.

### Fase 2: Polimento
- Janela de configurações completa (tamanho, opacidade, click-through, apps ignorados).
- `AudioSessionProvider` (WASAPI) para o microfone.
- Ocultar da captura de tela.
- Ícones dos apps no painel.
- **Borda de compartilhamento:** detecção automática pelo registro + modo manual (monitor, janela, área), configurações de cor, espessura e estilo, e atalho de teclado.
- Instalador e assinatura de código.

### Fase 3: Extras (opcional)
- Histórico local opcional ("quem usou a câmera hoje").
- Perfis de app para a borda (Zoom, Teams, Meet), que tentam descobrir o monitor compartilhado.
- Outros recursos de privacidade (localização).
- Atalho global para mostrar ou ocultar o ícone.
- Mais idiomas.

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
- Win32 `RegNotifyChangeKeyValue` (advapi32)
- Core Audio APIs: `IAudioSessionManager2`, `IAudioSessionControl2`
- `SetWindowDisplayAffinity` com `WDA_EXCLUDEFROMCAPTURE`
- Extended Window Styles: `WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`, `WS_EX_TRANSPARENT`, `WS_EX_LAYERED`
