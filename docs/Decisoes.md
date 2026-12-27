# Decisões do projeto

Decisões técnicas e de produto do CamMic Indicator, em ordem de data. A coluna "Onde está" aponta a classe, o arquivo ou a seção da [análise](Analise.md) em que a decisão aparece.

| Data | Decisão | Onde está |
|---|---|---|
| 14/12/2026 | Fontes de detecção: câmera por Media Foundation (`IMFSensorActivityMonitor`, só `streaming=TRUE`), microfone por sessões WASAPI ativas (sem "Sons do sistema"). Registro `ConsentStore` descartado | Análise 4.1–4.3; [resultado](poc/resultado-deteccao-tempo-real.md) |
| 14/12/2026 | Compartilhamento de tela e borda fora do escopo (RF15–RF18 removidos); RF13 (ocultar o ícone de capturas) continua | Análise 4.7 |
| 14/12/2026 | TFM `net10.0-windows10.0.19041.0` com `SupportedOSPlatformVersion` 10.0.18362.0 (exigência do CA1416 nas APIs de MF) | `*.csproj` |
| 14/12/2026 | Instância única: mutex `Local\CamMicIndicator.SingleInstance` + *named pipe* `CurrentUserOnly` com o comando `show-settings` | `SingleInstanceGuard` |
| 14/12/2026 | Log de depuração ligado pelo argumento `--debug-log` (desligado por padrão), em `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log` | `AppArguments`, `FileDebugLog` |
| 14/12/2026 | Relógio e temporizadores pelo `TimeProvider` do .NET, sem `IClock` próprio | ATV-04 |
| 14/12/2026 | `ProcessInspector` real em versão mínima já na ATV-05 (caminho, horário de criação, rodando), para os testes manuais mostrarem o executável; a ATV-07 completa | `Platform/ProcessInspector.cs` |
| 14/12/2026 | Processo vivo mas inacessível mantém o uso com `AppId` `pid:<n>` | `ProcessUsages`, `AppIds.ForProtectedProcess` |
| 14/12/2026 | `Stop()` de um provedor dispara `UsageChanged` com a lista vazia (na thread de quem chamou) quando havia usos | `CameraSensorProvider`, `AudioSessionProvider` |
| 14/12/2026 | Microfone: a thread MTA é do provedor (`MtaWorkerThread`); notificações do WASAPI só agendam uma releitura; leitura de segurança a cada 3 s; `Start()` faz a primeira leitura de forma síncrona; falha ao ler mantém os usos atuais | `AudioSessionProvider` |
| 14/12/2026 | Observação do WASAPI ressincronizada a cada leitura (microfones e sessões novos entram, removidos e expirados saem), em vez de reagir a cada notificação | `WasapiAudioSessionSource` |
| 14/12/2026 | Cada leitura do WASAPI usa um `IAudioSessionManager2` novo; o fixo fica só para o `OnSessionCreated`. O enumerador do gerenciador fixo ficava desatualizado e o app perdeu o Chrome na segunda reunião do Meet | `WasapiAudioSessionSource` |
| 14/12/2026 | *Package family name* levado no campo opcional `DeviceUsage.PackageFamilyName` (fora da identidade do uso), para a ATV-08 | `DeviceUsage`, `ProcessUsages` |
| 14/12/2026 | Câmera: conferência dos processos dos usos ativos a cada 3 s por PID + horário de criação; microfone: a leitura de segurança já reinspeciona os processos | `CameraSensorProvider`, `ProcessUsageBuilder.RemoveEnded` |
| 14/12/2026 | Cache do `ProcessInspector` por PID com o horário de criação (só caminho e pacote; a confirmação de "vivo" é sempre feita); horário ilegível não prova reutilização do PID | `ProcessInspector` |
| 14/12/2026 | Nome amigável resolvido no provedor (`ProcessUsageBuilder`), fora da thread da UI: os usos já chegam com o `DisplayName` final (análise 7.1 põe o `AppInfoResolver` na camada de detecção) | `ProcessUsageBuilder`, `AppInfoResolver` |
| 14/12/2026 | Textos "(aba do navegador)" (browser tab) e "Processo protegido (PID n)" (protected process) ficam no `Strings.resx` e chegam ao Core pela interface `IAppNameTexts` (RNF09; o Core não depende do App) | `IAppNameTexts`, `AppNameTexts` |
| 14/12/2026 | Agregador: *debounce* de 300 ms no início (todos os inícios pendentes saem juntos quando o mais antigo vence, então câmera e microfone juntos viram uma transição) e de 1 s no fim (uso que volta nesse tempo não para) | `UsageStateAggregator` |
| 14/12/2026 | Uso visto por menos de 300 ms é publicado assim mesmo (e para 1 s depois): o indicador não esconde um uso, por mais curto que seja | `UsageStateAggregator` |
| 14/12/2026 | Duplicatas juntadas por `(Kind, AppId)`; o representante é o uso mais antigo (depois o menor PID e a fonte). Eventos só quando o conjunto de apps muda; troca de PID do mesmo app não gera evento | `AppUsages`, `UsageStateAggregator` |
| 14/12/2026 | O agregador liga e desliga os provedores (não os libera); o `Start()` publica sempre o evento inicial (`IsInitial`, inclusive `Idle`), sem *debounce*; o `Stop()` publica a volta a `Idle` quando havia uso | `UsageStateAggregator` |
| 14/12/2026 | Lista de ignorados (ATV-21) entra pelo `IUsageFilter` e o `Refresh()` reaplica o filtro; filtro que lança é registrado e o uso fica (sem marca) | `IUsageFilter`, `UsageStateAggregator` |
| 15/12/2026 | Configurações: `AppSettings` imutável, alterado por `Update(s => s with {...})`; o valor novo vale na hora e o `SettingsChanged` sai na thread de quem chamou; gravação 500 ms depois da última alteração (cada alteração reinicia o prazo) e no `Dispose` | `SettingsService` |
| 15/12/2026 | Gravação atômica: `settings.json.tmp` com *flush* em disco + `File.Replace` (ou `File.Move` na primeira vez); falha registrada e repetida na próxima alteração, `Flush` ou `Dispose` | `SettingsService` |
| 15/12/2026 | JSON inválido, vazio ou `null` → `settings.json.bak` e padrões; arquivo ilegível (bloqueado) → padrões sem mexer no arquivo; números fora da faixa ajustados; enums só como texto (número é JSON inválido) | `SettingsService`, `AppSettingsNormalizer` |
| 15/12/2026 | Ícone flutuante mostrado pelo `Show()` do WPF com `ShowActivated=False` (que usa `SW_SHOWNA`), em vez de `ShowWindow(SW_SHOWNOACTIVATE)` direto, para o WPF continuar sabendo se a janela está visível; os estilos `WS_EX_NOACTIVATE`/`WS_EX_TOOLWINDOW` entram antes do primeiro `Show` (`EnsureHandle` no construtor) | `FloatingIndicatorWindow` |
| 15/12/2026 | Intervalos de detecção (leitura de segurança, conferência da câmera) continuam constantes: não fazem parte da seção 8.1 | `App.xaml.cs` |
| 15/12/2026 | ViewModels no Core com o CommunityToolkit.Mvvm (sem WPF), para serem testáveis; a janela só faz o *binding* | `IndicatorViewModel` |
| 15/12/2026 | Pulso a cada transição com uso novo (inclusive o evento inicial e um segundo app com o ícone já visível), não só na saída de `Idle`; sem pulso com "Efeitos de animação" desligado | `IndicatorViewModel`, `FloatingIndicatorWindow` |
| 15/12/2026 | Contador de apps = `AppId`s distintos entre os usos ativos, mostrado só quando > 1 | `IndicatorViewModel` |
| 15/12/2026 | Posição salva = **centro** do ícone em pixels físicos, relativo ao canto do monitor: a largura (círculo ↔ pílula) e o DPI mudam o tamanho sem mover o centro, e o ícone encostado numa borda continua nela (fica sempre dentro da área de trabalho) | `IconPlacement`, `IconPosition` |
| 15/12/2026 | Monitor salvo ausente ou ponto fora dele (na abertura ou com o app aberto) → posição padrão no monitor principal; o arquivo só muda num novo arraste | `IconPlacement.Locate` |
| 15/12/2026 | `WM_DPICHANGED` fica com o WPF (aplica o retângulo sugerido); depois o `DpiChanged` reposiciona pelo centro salvo. Encaixe só ao soltar | `FloatingIndicatorWindow` |
| 15/12/2026 | "Pausar notificações" só em memória (cada abertura começa com as notificações ligadas); afeta só os toasts e desenha a marca de pausa no ícone flutuante | `TrayIconViewModel` |
| 15/12/2026 | Bandeja: "Iniciar com o Windows" desabilitado até a ATV-16 (nunca mostrar um estado diferente do registro) e "Configurações" desabilitado até a ATV-19 | `TrayIconHost` |
| 15/12/2026 | Ícone da bandeja criado com o *efficiency mode* desligado (ele baixaria a prioridade do processo inteiro, inclusive a detecção) | `TrayIconHost` |
| 15/12/2026 | Opção "pulso contínuo" do ícone flutuante (desligada por padrão; o pulso de ~3 s da ATV-12 continua sendo o padrão) entra na ATV-20, com o campo `pulseContinuously` no `settings.json` | ATV-20, análise 5.4 e 8.1 |
| 15/12/2026 | O H.NotifyIcon libera o `Icon` anterior quando a propriedade muda: entregar sempre uma cópia, nunca o mesmo objeto duas vezes | `TrayIconHost` |
| 15/12/2026 | Painel de apps do ícone flutuante é ativado ao abrir (recebe o `Esc` e fecha ao perder a ativação); o ícone continua sem ativação. O RNF04 permite roubar o foco depois de um clique do usuário | `UsagePanelWindow` |
| 15/12/2026 | Clique simples no ícone espera o tempo de clique duplo do Windows (`GetDoubleClickTime`, área `SM_CXDOUBLECLK`) antes de abrir o painel; arraste cancela o clique pendente | `ClickSequencer` |
| 15/12/2026 | Tooltip do ícone: uma linha por dispositivo, cada app com "(desde HH:mm)"; mesmo nome aparece uma vez com o horário mais antigo | `DeviceAppGroups` |
| 15/12/2026 | Desativado pelo Windows: o item "Iniciar com o Windows" da bandeja fica desmarcado e o clique abre `ms-settings:startupapps`; a preferência não muda e `StartupApproved` nunca é escrito | `StartWithWindowsOption` |
| 15/12/2026 | `Reconcile` em toda abertura: preferência ligada e valor diferente do comando atual → regrava (mesmo se desativado pelo Windows, que continua valendo); preferência desligada → apaga | `StartupService` |
| 15/12/2026 | Toasts: com `--autostart`, os usos da leitura inicial não geram toast (começaram com o logon); aberto pelo usuário, os usos em andamento são anunciados | `NotificationService`, ATV-17 |
| 15/12/2026 | Toasts agrupados por app numa janela de 500 ms; silêncio de 15 s contra repetição por app e dispositivo; toast não mostrado (pausa, configuração) é descartado, nunca guardado | `NotificationService` |
| 15/12/2026 | Clique e botão do toast usam ativação de protocolo (página de privacidade do Windows): o app não é ativado por toasts. O toast do app sai da central quando o uso termina e todos saem ao fechar o app | `ToastPresenter`, `NotificationService` |
| 15/12/2026 | ~~Toasts desligados por padrão (`notifyOnStart` = `false`)~~ — revertida em 16/12/2026 (ver abaixo) | `AppSettings`, análise 8.1 |
| 15/12/2026 | Tempo do toast na tela fica com o Windows ("Ignorar notificações após", mínimo de 5 s): o app não remove o toast antes, porque ele sumiria também da central | `ToastPresenter` |
| 15/12/2026 | Publicação self-contained em arquivo único `win-x64`, sem compressão (ela dobrava a memória privada): o destino final é a Microsoft Store, cujo MSIX não instala o runtime do .NET 10. Formato da Store (MSIX × EXE) decidido na ATV-29 | `win-x64.pubxml`, ATV-18, ATV-29 |
| 15/12/2026 | Exceções não tratadas: registradas; na thread da UI o app continua, salvo mais de 5 em 1 min; tarefas não observadas nunca fecham o app | `UnhandledExceptionPolicy` |
| 15/12/2026 | Ícone flutuante sem tamanho mínimo de arraste: *subclass* nativo na frente do WPF troca o `ptMinTrackSize` por 1×1 (um *hook* do `HwndSource` chega tarde); sem isso a janela não fica menor que 136 px de largura | `Win32Interop.TryRemoveMinimumTrackSize` |
| 15/12/2026 | "Restaurar padrões" volta as preferências da seção 8.1 e mantém a posição do ícone e a lista de apps ignorados; religa a inicialização só quando ela está desligada (nunca reverte a desativação do Windows) | `SettingsViewModel` |
| 15/12/2026 | Janela de Configurações única, com tema Fluent do WPF seguindo o Windows (`ThemeMode="System"`) só nela; a segunda instância libera o primeiro plano (`AllowSetForegroundWindow`) antes de pedir a janela | `SettingsWindow`, `App.xaml.cs` |
| 15/12/2026 | Textos no XAML por `{x:Static res:Strings...}`: a classe `Strings` é pública e o código do `.resx` é gerado antes do assembly temporário do WPF | `CamMicIndicator.App.csproj` |
| 16/12/2026 | Tamanho do ícone por escala do desenho de 40 DIPs (`LayoutTransform`) e opacidade na janela inteira; em `Idle` no modo "sempre visível", círculo cinza translúcido com os dois símbolos | `FloatingIndicatorWindow`, `IndicatorViewModel` |
| 16/12/2026 | Click-through liga `WS_EX_TRANSPARENT \| WS_EX_LAYERED` e desliga só o `WS_EX_TRANSPARENT` (o WPF precisa do `WS_EX_LAYERED`); a saída fica no item "Desligar click-through" da bandeja | `OverlayWindowStyles`, `TrayIconViewModel` |
| 16/12/2026 | "Ocultar da captura" só com build ≥ 19041 (`Environment.OSVersion`, lido por `RtlGetVersion`); sem suporte, opção desabilitada com explicação e valor salvo ignorado; nunca `WDA_MONITOR` | `ScreenCaptureExclusion` |
| 16/12/2026 | Pulso contínuo substitui o pulso curto enquanto toca; para em `Idle`, ao desligar a opção, ao esconder o ícone e quando "Efeitos de animação" do Windows são desligados | `IndicatorViewModel`, `FloatingIndicatorWindow` |
| 16/12/2026 | App ignorado só perde os toasts: o agregador marca `IsIgnored` e o uso continua no ícone, no painel ("(ignorado)") e na bandeja; mudança da marca gera um evento sem inícios/fins | `UsageStateAggregator`, `NotificationService`, ATV-21 |
| 16/12/2026 | Ignorar: `AppId` exato sem diferenciar maiúsculas; `pid:<n>` não pode; navegador pede confirmação (vale para todas as abas); apps da sessão só em memória | `IgnoredAppList`, `IgnoredAppsEditor`, `SessionApps` |
| 16/12/2026 | Toasts de início ligados por padrão de novo (`notifyOnStart` = `true`), com a opção mantida nas Configurações: apps confiáveis vão para a lista de ignorados | `AppSettings`, análise 8.1 |
| 16/12/2026 | Ícones dos apps por `IAppIconResolver<TImage>` próprio (genérico, o Core não depende do WPF), e não dentro do `IAppInfoResolver`; o App usa `BitmapSource` congelado | `AppIconResolver`, ATV-23 |
| 16/12/2026 | Ícone do painel com 20 DIPs, pedido no tamanho exato em pixels físicos (20 px a 100 %, 40 px a 200 %); sem ícone legível (arquivo ausente, processo protegido) fica o genérico vetorial | `AppIconImage`, `AppIconResolver` |
| 16/12/2026 | Ícone do toast: PNG de 96 px por app em `%LOCALAPPDATA%\CamMicIndicator\toast-icons`, apagado na abertura e ao sair; sem ícone, o toast fica com o logo do próprio app | `ToastIconFiles`, `ToastPresenter` |
| 16/12/2026 | Distribuição só por MSIX (Store; ampliada em 27/12/2026, ver abaixo), sem Inno Setup: `StartupTask` no pacote e chave `Run` só fora dele; desinstalação limpa feita pelo Windows (configurações vão junto, sem pergunta) | ATV-29, análise 6.1 e 8.2.1 |
| 16/12/2026 | MSIX self-contained em pasta (perfil `win-x64-msix`), não em arquivo único; ferramentas do SDK pelo NuGet `Microsoft.Windows.SDK.BuildTools`; pacote da Store sem assinatura (a Store assina) e certificado autoassinado só para testes locais | `build-msix.ps1`, ATV-29 |
| 26/12/2026 | Nome definitivo do produto: "CamMic Indicator" | `AppConstants`, `Resources.resw` |
| 26/12/2026 | Interface, pacote e ficha da Store em 27 idiomas, com árabe e hebraico da direita para a esquerda; a política de privacidade continua só em português, inglês e espanhol, por ser um compromisso que não deve depender de tradução sem revisão | `AppLanguages`, `Strings.*.resx`, ATV-35 |
| 26/12/2026 | "Igual ao Windows" com português fora do Brasil usa os textos de Portugal (antes, os brasileiros) | `AppLanguages.Resolve` |
| 26/12/2026 | Nomes dos idiomas num recurso único e não traduzido, em vez de uma chave por idioma em cada `Strings.*.resx` | `LanguageNames.resx`, `SettingsTexts` |
| 27/12/2026 | Rodada final de testes manuais encerrada pelo usuário, sem resultado individual por item; os itens antes pendentes ficam com ☑️, e não ✅ | `docs/atividades/`, `docs/testes/` |
| 27/12/2026 | O *release* do GitHub oferece também a versão portátil (zip com o executável único do perfil `win-x64`, sem assinatura), porque o MSIX sem assinatura não instala fora da Store. Uma única execução manual do *workflow* na `main` cria a tag (a partir do `<Version>`) e publica o *release*, com as notas de `docs/releases/<tag>.md` | `release.yml`, `build-portable.ps1`, ATV-29 |

## Pendências conhecidas

- **Traduções feitas por IA:** os 24 idiomas acrescentados em 26/12/2026 (app, pacote e ficha da Store) precisam de revisão por falantes nativos.
- **Testes que dependem da publicação ou de serviço externo:** instalação pela Store numa máquina limpa (Q8) e VirusTotal (Q9), na [ATV-29](atividades/F2-29-instalador-assinatura.md).
- **Envio à Microsoft Store:** o que falta está no [passo a passo](loja/certificacao.md). O pacote 1.0.0.0 foi gerado em 27/12/2026; gerar de novo se o código mudar. Remover o certificado `CN=CamMicIndicator Dev` de `LocalMachine\TrustedPeople` e de `CurrentUser\My`.
- Memória privada de ~73 MB logo depois de abrir, acima da meta de ~50 MB (análise, seção 13). Confirmar na medição de longa duração (T13).
- Primeira gravação do Gravador de Som depois de abri-lo: o ícone aparece ~4 s depois do clique em gravar. A sessão WASAPI só fica ativa nesse momento, e o app reage em ~400 ms. Comparar com um microfone com fio e com o indicador do Windows.
- `SingleInstanceGuardTests.Given_ClientClosesWithoutWriting_When_Received_Then_EmptyCommandIsIgnored` estourou o *timeout* de 5 s uma vez, com a máquina carregada: possível teste instável.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `tools/PocDetection.Tests`: 5 testes falham (`ConsentStoreLocationTests` e 4 do `PocRunnerTests`). As provas de conceito são descartáveis e ficam fora do CI. Esses testes também deixam a chave `HKCU\Software\CamMicIndicatorTests\PocDetection`.

## Observações para o desenvolvimento

- Com o app aberto, o `dotnet build` em Debug falha ao copiar o `CamMicIndicator.Core.dll` (arquivo em uso). Feche o app antes de compilar.
- No pacote MSIX, o log de depuração fica em `%LOCALAPPDATA%\Packages\<pacote>\LocalCache\Local\CamMicIndicator\logs`.
- O teste de integração da câmera com 100 ciclos termina sem verificar nada quando o Media Foundation não está disponível (ex.: Windows Server do CI).
- `Stop()`/`Dispose()` dos provedores propagam a exceção de um *handler* do `UsageChanged`; o `Dispose()` libera a fonte mesmo assim.
