# Progresso do projeto

Arquivo para retomar o trabalho numa sessão nova, sem o histórico do chat. **Atualize-o ao concluir cada etapa de uma atividade e antes de cada commit.**

Última atualização: 16/12/2026 (ATV-23 com as Etapas 1 e 2 concluídas; aguardando a confirmação para o commit).

## Como retomar

1. Leia o [`AGENTS.md`](../AGENTS.md) (regras do projeto e fluxo em duas etapas) e este arquivo.
2. Veja a seção **Em andamento**: ela diz a atividade atual, a etapa e o próximo passo.
3. Abra o arquivo da atividade em [`docs/atividades/`](atividades/README.md) e siga o escopo, a Fase de teste e a seção **Testes manuais** (se houver).
4. Confira o estado do repositório com `git status` e `git log --oneline -5`, e compile com `dotnet build CamMicIndicator.slnx`.

Fluxo de cada atividade (detalhes no `AGENTS.md`):
**Etapa 1** implementação (só `dotnet build`) → pergunta "Posso gerar os testes?" → **Etapa 2** testes automatizados (Sonnet) e cobertura → pergunta "Posso realizar o commit?" → commit (sem push, sem co-author).

## Em andamento

**ATV-23 — Ícones dos apps no painel** ([atividade](atividades/F2-23-icones-apps-painel.md)) — Etapas 1 e 2 concluídas (16/12/2026). Próximo passo: commit (com o sim do usuário) e depois a ATV-29 (instalador e assinatura, pela ordem numérica). Testes manuais K1–K6 ficam para a rodada final.

- Etapa 2 (16/12/2026): 1281 testes (81 novos) aprovados em 1 execução do subagente e 1 do agente principal (com cobertura). Cobertura total de 99,8% das linhas e 100% dos branches (884/884); 100% em `AppIconResolver<T>`, `PackageLogoFiles`, `ToastIconFiles`, `NotificationService`, `DeviceAppGroups` e `AppConstants`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Apps/AppIconResolverTests` (validação, `pid:<n>` sem leitura, logo do pacote e cada *fallback* para o executável, exceções registradas, cache por chave inclusive com 32 chamadas concorrentes), `Apps/PackageLogoFilesTests` (arquivos reais em pasta temporária: exato, `targetsize`, `altform-unplated`, `scale`, `contrast-*`, extensão mais longa, qualificadores inválidos), `Notifications/ToastIconFilesTests` (gravação, cache, escritor sem imagem ou que lança, arquivo parcial preso, `DeleteAll` com arquivo preso); casos novos em `NotificationServiceTests` (`AppId`/`PackageFamilyName` nos toasts de início e fim), `DeviceAppGroupsTests` e `AppConstantsTests`; dublês `FakeAppIconLoader`, `FakePackageLogoReader` e `TestImage`.

- Criado/alterado na Etapa 1:
  - Core, `Apps/`: `IAppIconResolver<TImage>` e `IAppIconLoader<TImage>` (genéricos: o Core não depende do WPF); `AppIconResolver<TImage>` (logo do pacote → ícone do executável → `null` = genérico; `pid:<n>` → `null` sem ler nada; carga no *thread pool* com `Task.Run`, uma vez por `AppId` + pacote + tamanho, cache em memória com `Lazy<Task>`; falhas registradas no log e trocadas pela próxima fonte); `PackageLogoFiles` (o manifesto cita `Assets\CameraStoreLogo.png`, mas o pacote só tem `CameraStoreLogo.scale-200.png`: escolhe o arquivo exato, senão o `targetsize` mais próximo por cima com preferência pelo `altform-unplated`, senão o maior `scale`; nunca `contrast-*`).
  - Core, `Platform/`: `IPackageLogoReader` (interface separada do `IPackageInfoReader`, para não mexer nos dublês existentes), implementada pelo `PackageInfoReader` com `Package.Logo`.
  - Core, painel e toasts: `DeviceAppEntry.PackageFamilyName` (parâmetro opcional no fim); `ToastMessage.AppId`/`PackageFamilyName` (opcionais), preenchidos pelo `NotificationService` nos toasts de início e de fim; `ToastIconFiles` (um PNG por app em `%LOCALAPPDATA%\CamMicIndicator\toast-icons`, nome = hash do `TagFor`; falha registrada e tentada de novo no próximo toast; `DeleteAll`); `AppConstants.ToastIconsFolder`.
  - App: `ShellAppIconLoader` (`SHDefExtractIcon` → `Imaging.CreateBitmapSourceFromHIcon` → `Freeze` → `DestroyIcon` no `finally`; logo por `BitmapImage` com `DecodePixelWidth` e `OnLoad`, sem arquivo travado); `Interop/ShellIconInterop`; `AppIconImage` (controle `Image` de 20 DIPs: mostra o genérico na hora e troca quando o ícone chega; pede o tamanho em pixels físicos do DPI atual e de novo no `OnDpiChanged`; resposta antiga descartada; o resolvedor é uma *attached property* herdada, definida uma vez na janela); `UsagePanelWindow` com o ícone à esquerda de cada app e o ícone genérico vetorial (janela cinza) nos recursos; `FloatingIndicatorWindow` repassa o resolvedor; `ToastPresenter` com `AddAppLogoOverride` (ícone de 96 px salvo uma vez por app; espera até 2 s no *thread* do *timer*, senão o toast sai sem o ícone); `App.xaml.cs` cria o resolvedor com o mesmo `PackageInfoReader`, apaga os PNGs na abertura (sobras de uma queda) e ao sair, depois de tirar os toasts.
- `dotnet build` da solução: 0 avisos, 0 erros. Teste rápido do agente: o app abriu com `--debug-log` e ficou de pé por 6 s, sem exceção no log (nada em uso); a pasta `toast-icons` não ficou para trás. Conferido no PowerShell que o logo do app Câmera só existe como variante `scale-200`.

### ATV-21 (concluída no commit `b7ba48b`)

Etapas 1 e 2 concluídas (16/12/2026). Concluída no commit `b7ba48b`. Próximo passo: ATV-23 (ícones dos apps no painel, pela ordem numérica). Testes manuais L1–L4 ficam para a rodada final (L5 é automatizado).

- Etapa 2 (16/12/2026): 1200 testes (90 novos) aprovados em 1 execução do subagente e 1 do agente principal (com cobertura). Cobertura total de 99,8% das linhas e 100% dos branches (826/826); 100% em `UsageStateAggregator`, `NotificationService`, `DeviceAppGroups`, `IndicatorViewModel`, `IgnoreAppRequestedEventArgs`, `SettingsViewModel` e em todas as classes de `IgnoredApps/`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `IgnoredApps/IgnoredAppListTests`, `IgnoredAppsFilterTests`, `IgnoredAppsEditorTests`, `SessionAppsTests`, `IgnoredAppsViewModelTests`, `Overlay/IgnoreAppRequestedEventArgsTests`; testes do filtro do agregador reescritos para a marca (`IsIgnored` publicado, evento sem inícios/fins no `Refresh`, filtro que lança); casos novos em `NotificationServiceTests` (sem toast de início/fim para ignorado, toast pendente descartado), `DeviceAppGroupsTests`, `IndicatorViewModelTests` (`IgnoreAppCommand`) e `SettingsViewModelTests` (novo padrão do `NotifyOnStart`); dublês `FakeIgnoreAppConfirmation` e `FakeExecutablePicker`.

- Criado/alterado na Etapa 1:
  - Core: `DeviceUsage.IsIgnored` (fora da identidade); `UsageStateAggregator` marca em vez de tirar (filtro chamado depois da junção por app; `Refresh` publica um evento sem inícios/fins quando a marca de um uso publicado muda; filtro que lança → uso não marcado); `IUsageFilter` com a nova semântica; `NotificationService` pula toasts de início e de fim de apps ignorados e descarta o toast pendente de um app que acabou de ser ignorado.
  - Core, `IgnoredApps/`: `IgnoredAppList` (comparação sem maiúsculas, `CanIgnore` recusa `pid:<n>`, `IsBrowser`), `IgnoredAppsFilter` (`IUsageFilter` sobre o `ISettingsService`, com *lookup* refeito só quando a lista muda), `IgnoredAppsEditor` (`Add` com confirmação para navegador → `Added`/`AlreadyIgnored`/`NotAllowed`/`Cancelled`; `Remove`), `SessionApps` (apps vistos na sessão, só em memória), `IIgnoreAppConfirmation`, `IExecutablePicker`, `IgnoredAppsViewModel` (lista, remover, adicionar da sessão ou por `.exe`, segue o `SettingsChanged`).
  - Painel: `DeviceAppEntry` com `AppId`, `Label` ("Teams (ignorado)"), `IsIgnored` e `CanIgnore`; `IIndicatorTexts.IgnoredApp`; `IndicatorViewModel.IgnoreAppCommand` → `IgnoreAppRequested`. `SettingsViewModel` perdeu `IgnoredApps`/`HasIgnoredApps` (foram para o `IgnoredAppsViewModel`; os 2 testes deles saíram).
  - App: menu de botão direito em cada app do painel ("Não notificar para este app"); aba "Apps ignorados" com remover, adicionar da sessão e "Procurar programa..."; parágrafo da decisão no "Sobre"; `IgnoreAppConfirmation` (caixa de mensagem, padrão "Não"), `ExecutablePicker`, `ActiveWindow`; `App.xaml.cs` usa o `IgnoredAppsFilter`, chama `Refresh` do agregador quando a lista muda e registra os apps da sessão; textos novos no `Strings.resx`.
  - `notifyOnStart` voltou a ser `true` por padrão (pedido do usuário, 16/12/2026; a opção continua nas Configurações): `AppSettings`, análise 8.1 e as asserções de padrão em `AppSettingsTests`, `SettingsServiceTests` e `SettingsViewModelTests`.
- `dotnet build` da solução: 0 avisos, 0 erros. Teste rápido do agente: o app abriu com `--debug-log`, uma segunda instância abriu as Configurações (XAML da aba nova carregado sem exceção) e o processo foi finalizado.

### ATV-20 (concluída no commit `321df14`)

Etapas 1 e 2 concluídas (16/12/2026). Concluída no commit `321df14`. Próximo passo: ATV-21 (apps ignorados, pela ordem numérica). Testes manuais P1–P12 ficam para a rodada final.

- Etapa 2 (16/12/2026): 1112 testes (60 novos) aprovados em 1 execução do subagente e 1 do agente principal (com cobertura). Cobertura total de 99,8% das linhas e 100% dos branches (762/762); 100% em `IndicatorViewModel`, `TrayIconViewModel`, `SettingsViewModel`, `FloatingIconVisibility`, `OverlayWindowStyles`, `ScreenCaptureExclusion` e `AppSettings`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Overlay/ScreenCaptureExclusionTests` (novo) e casos novos em `FloatingIconVisibilityTests`, `OverlayWindowStylesTests`, `IndicatorViewModelTests` (`ApplySettings`, `IsIdle`, visibilidade pelas configurações, painel e click-through, matriz do pulso contínuo e do `PulseRequested`), `TrayIconViewModelTests` (`DisableClickThroughCommand`), `AppSettingsTests`, `SettingsServiceTests` (`pulseContinuously` no JSON) e `SettingsViewModelTests`.

- Criado/alterado na Etapa 1:
  - Core: `AppSettings.PulseContinuously` (`pulseContinuously`, padrão `false`); `FloatingIconVisibility.ShouldShow(state, settings)` ("Mostrar o ícone flutuante" e modo "sempre visível"); `OverlayWindowStyles.Transparent`/`Layered`/`WithClickThrough`; `ScreenCaptureExclusion` (build ≥ 19041, `WDA_EXCLUDEFROMCAPTURE`, nunca `WDA_MONITOR`); `IndicatorViewModel.ApplySettings` com `IsIdle`, `IconScale`, `IconOpacity`, `IsClickThrough`, `HidesFromScreenCapture` e `IsPulsingContinuously` (pulso curto não é pedido enquanto o contínuo toca; painel não abre com click-through); `TrayIconViewModel.ApplySettings`, `IsClickThrough`, `DisableClickThroughCommand` → `DisableClickThroughRequested`; `SettingsViewModel.PulseContinuously` e `IsHideFromScreenCaptureSupported` (`init`).
  - App: `FloatingIndicatorWindow` (escala por `LayoutTransform`, opacidade da janela, círculo cinza em `Idle`, `Storyboard` do pulso contínuo, click-through e afinidade de exibição aplicados no lugar, reação a "Efeitos de animação" por `SystemParameters.StaticPropertyChanged`); `Win32Interop.TrySetClickThrough` e `TrySetDisplayAffinity`; item "Desligar click-through" da bandeja (só com a opção ligada); `App.xaml.cs` aplica as configurações depois de criar o ícone e a bandeja e segue o `SettingsChanged`; Configurações com "Manter o ícone pulsando enquanto houver uso" e o aviso de versão do "Ocultar da captura"; textos novos no `Strings.resx` (e o texto de ajuda do click-through corrigido: o painel não fica na bandeja).
- `dotnet build` da solução: 0 avisos, 0 erros. Teste rápido do agente: o app abriu com `--debug-log` e ficou de pé por 6 s, sem exceção no log (modo padrão, nada em uso).

### ATV-19 (concluída no commit `64393f8`)

Etapas 1 e 2 concluídas (15/12/2026). Concluída no commit `64393f8`. Testes manuais G1–G9 ficam para a rodada final (G2 depende da ATV-20).

- Etapa 2 (15/12/2026): 1052 testes (48 novos) aprovados em 1 execução do subagente e 4 do agente principal (3 sem cobertura e 1 com). Cobertura total de 99,8% das linhas e 100% dos branches (728/728); 100% em `SettingsViewModel`, `StartWithWindowsOption`, `TrayIconViewModel` e `IndicatorViewModel`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2. Numa execução com cobertura do subagente, 1 teste falhou (não identificado; provavelmente o teste instável da `SingleInstanceGuard`, ver pendências); não se repetiu nas execuções seguintes.
- Testes criados: `Settings/SettingsViewModelTests` (argumentos, leitura de cada preferência, alterações e não alterações com o mesmo valor, *radio buttons*, faixas de tamanho e opacidade, arredondamento e `NaN`, ignorados, "Iniciar com o Windows" ligado/desligado/desativado pelo Windows, eventos de mudança, "Restaurar padrões" nos três estados da inicialização, `Dispose`), testes novos em `StartWithWindowsOptionTests`, `TrayIconViewModelTests` e `IndicatorViewModelTests` (comandos de Configurações) e o dublê `FakeSettingsTexts`.

- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Settings/`: `SettingsViewModel` (todas as preferências da seção 8.1 ligadas ao `ISettingsService`, sem botão "Salvar"; tamanho e opacidade presos às faixas; modo por dois *radio buttons*; "Iniciar com o Windows" pela mesma `StartWithWindowsOption` da bandeja, com o aviso de desativado pelo Windows; lista de ignorados só leitura; "Restaurar padrões" mantém posição e ignorados e religa a inicialização se estiver só desligada; segue o `SettingsChanged`; `Refresh`; `Dispose`) e `ISettingsTexts`.
  - `StartWithWindowsOption`: `OpenWindowsStartupSettingsCommand` (botão "Abrir configurações" do aviso). `TrayIconViewModel` e `IndicatorViewModel`: `SettingsCommand` → `SettingsRequested`.
  - App: `SettingsWindow.xaml(.cs)` (abas Geral / Ícone flutuante / Apps ignorados / Sobre, tema Fluent `ThemeMode="System"` só nesta janela, textos por `{x:Static res:Strings...}`, limites dos *sliders* de `AppSettings` no code-behind antes do `DataContext`, relê a inicialização ao ser ativada, `BringToFront`, `Esc` fecha); `SettingsTexts`; textos `Settings*` no `Strings.resx`; itens "Configurações" da bandeja e do menu do ícone habilitados; `App.xaml.cs` com janela única (`ShowSettings`), comando `ShowSettings` da segunda instância e versão sem o *hash* do commit; `Win32Interop.TryAllowAnyProcessToSetForeground` chamado pela segunda instância antes de enviar o comando.
  - `CamMicIndicator.App.csproj`: classe `Strings` pública (`PublicClass`: o `x:Static` só resolve membros públicos em tempo de execução) e o alvo `AddStringsToTemporaryAssembly`, que gera o código do `.resx` antes do assembly temporário do WPF (`_wpftmp`) e o entrega a ele.
- `dotnet build` da solução: 0 avisos, 0 erros. Teste rápido do agente: com o app aberto, uma segunda instância trouxe a janela para a frente com foco; as quatro abas conferidas na tela (tema escuro) sem alterar valores. Duas falhas achadas e corrigidas nesse teste (`Strings` interno no `x:Static`; constante `int` no `Minimum` do `Slider`).

### ATV-18 (concluída no commit `31c899b`)

Etapas 1 e 2 concluídas (15/12/2026). Os testes manuais (blocos 1–7, inclusive os adiados N1, N4, N6, B3, S2–S4, W5) foram adiados para o fim do projeto, como os de todas as atividades. Concluída no commit `31c899b`. Próximo passo: ATV-19 (Fase 2, pela ordem numérica). O relatório, os critérios da seção 13 e a tag `v0.1.0-mvp` ficam para a rodada final de testes manuais.

- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Diagnostics/UnhandledExceptionPolicy.cs`: registra toda exceção não tratada; na thread da UI devolve "tratada" (app continua), salvo mais de 5 em 1 min (janela deslizante com `TimeProvider`), quando deixa o app fechar; `UnobservedTaskException` só registra; `AppDomain.UnhandledException` só registra (o processo termina de qualquer jeito).
  - `App.xaml.cs`: tratadores globais registrados logo depois do log (e removidos no `OnExit`); ordem de inicialização da seção 7.4: instância única → configurações → `Reconcile` → provedores e agregador (`CreateDetection`, sem iniciar) → ícone, bandeja e toasts → `_aggregator.Start()` (leitura inicial) por último.
  - Publicação: perfil `src/CamMicIndicator.App/Properties/PublishProfiles/win-x64.pubxml` (self-contained, arquivo único, nativos do WPF embutidos, sem compressão, sem *trimming*, PDB embutido, só o `.exe` na saída) → `publish\win-x64\CamMicIndicator.exe` (~151 MB); `publish/` no `.gitignore`.
  - Documentos: `docs/testes/relatorio-mvp.md` (modelo do relatório, com as medições rápidas); decisão de publicação na ATV-18; na ATV-29, a decisão marcada e a nova escolha do caminho da Store (MSIX × EXE).
- `dotnet build` da solução: 0 avisos, 0 erros. `dotnet publish` com o perfil: sem avisos. O executável publicado abriu e ficou de pé por 8 s (depois foi finalizado). Ao abrir, ele regravou o valor `Run` com o caminho de `publish\win-x64\` (esperado pelo `Reconcile`).
- Etapa 2 (15/12/2026): 1004 testes (22 novos) aprovados em 1 execução do subagente e 3 do agente principal. Cobertura total de 99,8% das linhas e 100% dos branches (710/710); 100% em `UnhandledExceptionPolicy`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Diagnostics/UnhandledExceptionPolicyTests` (argumentos, padrões, limite de falhas na janela, borda da janela, remoção das falhas antigas, volta a tratar depois da janela, 32 threads com `Barrier`, tarefas não observadas, exceção do processo com `Exception`, outro objeto e `null`), com os dublês existentes `RecordingDebugLog` e `ManualTimeProvider`.
- Medições rápidas (8 s depois de abrir, sem uso): Debug 71 MB privados; publicado com compressão 136 MB; sem compressão 73 MB, 22 threads, 774 *handles*. Já acima da meta de ~50 MB da seção 13: confirmar no T13.

### ATV-17 (concluída no commit `73d8548`)

Etapas 1 e 2 concluídas (15/12/2026). A Etapa 2 foi adiantada a pedido do usuário, que faz só os testes manuais que o agente não consegue validar. Os testes reais que sobraram (N1, N4, N6) foram adiados para a ATV-18, no fim do projeto (pedido do usuário). Concluída no commit `73d8548`. Próximo passo: ATV-18 (validação do MVP, com os testes reais adiados).

- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Notifications/`: `INotificationTexts` (textos dos toasts, implementados no App), `IToastPresenter` + `ToastMessage(Tag, Text, LaunchUri, ButtonText)` e `NotificationService` (`OnStateChanged` na thread do agregador; agrupamento por app numa janela de 500 ms; silêncio de 15 s: dispositivo liberado pelo mesmo app que volta nesse prazo não gera toast, e o toast de "liberada" do mesmo app e dispositivo não se repete; `NotifyOnStart`/`NotifyOnStop` e a pausa lidos na hora de mostrar, toast não mostrado é descartado; quando o app libera todos os dispositivos, o toast dele sai da central; `Dispose` limpa todos; *tag* = hash SHA-256 curto do `AppId`).
  - App: pacote `Microsoft.Toolkit.Uwp.Notifications` 7.1.3; `ToastPresenter` (texto único, clique e botão "Configurações de privacidade" por ativação de protocolo para `ms-settings:privacy-webcam`/`privacy-microphone`, então o app nunca é ativado por um toast; falhas registradas no log); `NotificationTexts`; textos `Toast*` no `Strings.resx`; `AssemblyTitle` = `$(Product)` (nome mostrado pelo Windows nos toasts); `AppSettings.NotifyOnStart` passou a ser `false` por padrão (análise 8.1 e as duas asserções de padrão em `AppSettingsTests`/`SettingsServiceTests` acompanharam); `App.xaml.cs` cria o serviço com `notifyInitialUsages = !--autostart`, repassa as transições (fora da thread da UI) e a pausa da bandeja, e o libera no `OnExit`.
- `dotnet build` da solução: 0 avisos, 0 erros. O app abriu e ficou de pé por 5 s (teste rápido do agente; depois foi finalizado).
- Testes manuais (15/12/2026): N2 ✅ (Meet no Chrome, um único toast). N3, N5 e N7 ✅ cobertos pelos testes automatizados (lógica do `NotificationService`). N8: sem APIs de rede no código e nenhuma conexão TCP/UDP do app aberto; o monitor do agente (15:22–15:52, 3083 leituras a cada 0,5 s do PID 8200) não viu nenhuma conexão TCP/UDP. N8 ✅ também automatizado (`Security/NoNetworkAccessTests`: os assemblies do Core e do App não referenciam APIs de rede). N1, N4 e N6 adiados para a ATV-18.
- Etapa 2 (15/12/2026): 982 testes (62 novos) aprovados em 2 execuções do subagente e 4 do agente principal. Cobertura total de 99,8% das linhas e 100% dos branches (700/700); 100% em `NotificationService` e `ToastMessage`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03).
- Testes criados: `Notifications/NotificationServiceTests` (argumentos, janela de agrupamento, textos/tag/URI/botão, agrupamento por app, `NotifyOnStart`/`NotifyOnStop` lidos na hora de mostrar, pausa, evento inicial com e sem `--autostart`, remoção da central, prazo de silêncio de início e de fim, ciclo do N7, *timer* reutilizado/desarmado/atrasado, falhas no *timer* registradas, `Dispose`, `TagFor`) `Security/NoNetworkAccessTests` (lê os metadados do `CamMicIndicator.Core.dll` e, como teste de integração, do `CamMicIndicator.dll` do App; falha com qualquer tipo `System.Net.*`, `Windows.Networking.*`, `Windows.Web.*` ou assembly de rede) e os dublês `TickableTimeProvider` (relógio UTC, *timers* com `Change`, disparo direto), `FakeToastPresenter` e `FakeNotificationTexts`.
- Ajustes de produção na Etapa 2: as conferências de prazo de silêncio viraram `ContainsKey` (o `Prune` já tira as entradas vencidas, então a comparação de tempo nunca era falsa) e a chave `UsageKey` (*record struct*, com membros gerados sem cobertura) virou uma tupla.

### ATV-16 (concluída nos commits `d21432d` e `509b538`)

Testes manuais sem reinício aprovados (15/12/2026); os com reinício (passos 3–5) ficam adiados até no máximo a ATV-18.

- Testes manuais sem reinício (15/12/2026): S1, S5, S8 (`C:\Temp\Pasta de Teste ção\`), S4b e S6/B4 (B4 da ATV-15) ✅. Os com reinício (S2, S3, S4) continuam adiados.
- Etapa 2 (15/12/2026): 920 testes (72 novos) aprovados em 1 execução do subagente e 3 do agente principal. Cobertura total de 99,8% das linhas e 100% dos branches (634/634); 100% em `CurrentUserRegistryWriter`, `StartupService` e `StartWithWindowsOption`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Platform/CurrentUserRegistryWriterTests` (registro real em `HKCU\Software\CamMicIndicatorTests\<guid>`, falhas por chave com acesso negado), `Startup/StartupServiceTests` (S1, S5, S7, S8, `BuildCommand`, `IsDisabledByWindows`, todos os casos do `Reconcile`, nenhuma escrita fora da chave `Run`), `Startup/StartWithWindowsOptionTests` e os dublês `InMemoryRegistryWriter` (sobre o `InMemoryRegistryReader`, que ganhou `RemoveValue`), `FakeStartupService` e `FakeSettingsService`. Os testes nunca tocam a chave `Run` real.

- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Platform/`: `IRegistryWriter` (`SetString`, `DeleteValue`; falhas registradas e devolvidas como `false`) e `CurrentUserRegistryWriter` (só HKCU).
  - `src/CamMicIndicator.Core/Startup/`: `IStartupService` + `StartupState` (`Enabled`/`Disabled`/`DisabledByWindows`); `StartupService` (`IsRegistered`, `IsDisabledByWindows` com tolerância — `02` ativado, `03` desativado, outro formato registrado no log e ignorado —, `GetEffectiveState`, `Enable`, `Disable`, `Reconcile`; valor `"<caminho>" --autostart`; nunca escreve em `StartupApproved`; sem gravar quando o processo não é o `.exe` do app, ex.: `dotnet.exe`); `StartWithWindowsOption` (ViewModel do item: estado real, `IsChecked`, `Refresh`, `ToggleCommand` que liga/desliga e atualiza o `StartWithWindows` do `settings.json`, ou pede para abrir `ms-settings:startupapps` quando desativado pelo Windows).
  - App: `App.xaml.cs` chama `Reconcile` com a preferência salva logo depois de carregar as configurações e abre `ms-settings:startupapps` quando pedido; `TrayIconHost` liga o item "Iniciar com o Windows" (não marcável pelo clique; a marca vem do registro e é relida a cada abertura do menu).
  - `--autostart`: já não havia janela nem toast na abertura, e a leitura inicial do agregador sai sem *debounce*; nada mudou além do log.
- `dotnet build`: o app do usuário estava aberto (PID 15640) e travou a cópia do DLL; o App compilou numa pasta temporária e os testes compilaram normalmente (0 avisos, 0 erros). O agente não abriu o app (gravaria na chave `Run` o caminho da pasta temporária).

### ATV-14 (concluída no commit `afd0f08`)

- Testes manuais T-1 a T-9 aprovados (15/12/2026).
- Etapa 2 (15/12/2026): 848 testes (70 novos) aprovados em 2 execuções do subagente e 3 do agente principal. Cobertura total de 99,8% das linhas e 100% dos branches (582/582); 100% em `ClickSequencer`, `DeviceAppGroups`, `DeviceAppGroup`, `DeviceAppEntry`, `PanelPlacement`, `PrivacySettings` e `IndicatorViewModel`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Overlay/DeviceAppGroupsTests`, `PrivacySettingsTests`, `PanelPlacementTests`, `ClickSequencerTests` (tempo e área de clique duplo nos limites, clique tardio ou longe, `Cancel`/`Dispose`, *timer* antigo ignorado, *handler* que lança registrado no log), testes novos em `IndicatorViewModelTests` (grupos, tooltip, ocultar até o próximo uso, painel, URI de privacidade, `ExitCommand`) e o dublê `ControllableTimeProvider` (relógio e *timers* controlados juntos, avanço sem disparar *timers*, disparo de *timers* já descartados). Em seguida, pela ordem numérica: ATV-16, 17 e 18.
- As atividades seguem sempre a ordem numérica (pedido do usuário, 15/12/2026). A ATV-15 foi feita antes da 14. O commit `569da62` ("ATV-20: …") só registrou nos documentos a opção de pulso contínuo; a ATV-20 continua pendente (Fase 2).
- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Overlay/`: `IIndicatorTexts` (textos do tooltip e do painel, implementados no App); `DeviceAppGroups` (`Build`: um grupo por dispositivo, câmera primeiro, apps na ordem dos usos, nome repetido uma vez só com o horário mais antigo, horário local pelo `TimeProvider.LocalTimeZone`; `BuildToolTip`: uma linha por dispositivo, "Câmera: Teams (desde 14:32)"), `DeviceAppGroup`/`DeviceAppEntry`; `PrivacySettings.UriFor` (câmera em uso → `ms-settings:privacy-webcam`, só microfone → `ms-settings:privacy-microphone`, nada → `null`); `PanelPlacement.Place` (abaixo do ícone se couber, senão acima; alinhado à borda do ícone do lado de dentro da tela; preso na área de trabalho; folga de 8 DIPs); `ClickSequencer` (clique simples só depois do tempo de clique duplo, com `TimeProvider`; segundo clique dentro do tempo e da área → clique duplo; clique tardio ou longe → dois cliques simples; `Cancel` no início de um arraste).
  - `IndicatorViewModel`: construtor com `IIndicatorTexts` e `TimeProvider`; `Groups`, `ToolTipText`, `IsPanelOpen` (fecha sozinho quando o ícone some), `TogglePanel`, `IsHiddenUntilNextUse`/`HideUntilNextUse`/`HideUntilNextUseCommand` (vale até o estado passar por `Idle`), `PrivacySettingsUri`, `ExitCommand` → `ExitRequested`. `IsVisible` passou a ser guardado (estado e "ocultar").
  - App: `UsagePanelWindow.xaml(.cs)` (lista por dispositivo com "desde HH:mm", ativada ao abrir, fecha no `Esc` e ao perder a ativação, reposicionada quando muda de tamanho); `FloatingIndicatorWindow` com tooltip ligado ao `ToolTipText`, `ClickSequencer` (arraste cancela o clique e fecha o painel), clique duplo com `Process.Start` (falha registrada no log) e menu de botão direito (Ocultar até o próximo uso / Configurações desabilitado até a ATV-19 / Sair); `IndicatorTexts`; textos `Indicator*` no `Strings.resx`; `Win32Interop.GetDoubleClickTime`/`GetDoubleClickArea`; `App.xaml.cs` liga o "Sair" do ícone ao mesmo desligamento da bandeja.
  - Testes: só a assinatura do construtor nos `IndicatorViewModelTests` e o dublê `FakeIndicatorTexts` (para compilar).
- `dotnet build` da solução: 0 avisos, 0 erros. O app abriu e ficou de pé por 5 s (teste rápido do agente; depois foi finalizado).

### ATV-15 (concluída no commit `c564fb8`)

- Testes manuais B1–B3 e B5–B7 aprovados (15/12/2026); o B4 fica para a ATV-16.
- Etapa 2 (15/12/2026): 778 testes (28 novos) aprovados em 1 execução do subagente e 3 do agente principal. Cobertura total de 99,7% das linhas e 100% dos branches (526/526); 100% em `TrayToolTip` e `TrayIconViewModel`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Tray/TrayToolTipTests` (linhas por dispositivo, câmera primeiro, nomes sem repetição, pausa, corte em 127 com reticências e par substituto) e `Tray/TrayIconViewModelTests` (`IconKind` por estado, notificações, `IsPaused`, `ExitCommand`), e o dublê `FakeTrayTexts`.
- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Tray/`: `ITrayTexts` (textos do tooltip, implementados no App), `TrayToolTip.Build` (uma linha por dispositivo, câmera primeiro, nomes sem repetição na ordem dos usos; "nada em uso" quando não há; linha de pausa; corte em 127 caracteres com reticências, sem partir par substituto) e `TrayIconViewModel` (`State`, `IconKind` `Idle`/`Active`, `ToolTipText`, `IsPaused`, `ExitCommand` → `ExitRequested`, `Apply`).
  - App: pacote `H.NotifyIcon.Wpf` 2.4.1; `TrayIconHost` (`TaskbarIcon` criado com `ForceCreate(enablesEfficiencyMode: false)`, menu Pausar notificações / Iniciar com o Windows (desabilitado) / Configurações (desabilitado) / Sair, ícone pelo tamanho `SM_CXSMICON`, `Dispose` remove o ícone); `TrayTexts`; textos `Tray*` no `Strings.resx`; `Win32Interop.GetSmallIconSize`; ícones `Assets/tray-idle.ico` e `Assets/tray-active.ico` (gerados por `tools/TrayIcons/make_tray_icons.py`, com Pillow); `App.xaml.cs` cria a bandeja antes da detecção, repassa as transições a ela, liga a pausa à marca do ícone flutuante e fecha o app pelo "Sair".
- 1ª rodada dos testes manuais (15/12/2026): o app caiu ao voltar a "nada em uso" (`ObjectDisposedException` em `Icon`): o H.NotifyIcon libera o `Icon` anterior a cada troca. Corrigido: o `TrayIconHost` guarda os ícones como modelos e entrega uma cópia (`Clone`) a cada troca. No reteste (2ª rodada), o app não caiu mais e B1, B2, B5, B6 e B7 passaram. Na primeira gravação o ícone levou ~4 s para aparecer: pelo log, a sessão WASAPI do Gravador só ficou ativa nesse momento (o app mostrou o ícone 410 ms depois de vê-la). O atraso é do Gravador abrindo o microfone sem fio (G435), não da detecção.
- B3: a marca de pausa ficou longe do círculo. A janela tinha 136×40 px em vez de 40×40: o WPF aplica ao `SizeToContent` o tamanho mínimo de arraste que o Windows dá a toda janela (`SM_CXMINTRACK`). Tratar `WM_GETMINMAXINFO` num *hook* do `HwndSource` não bastou (3ª rodada: continuava 136 px): o WPF copia o `ptMinTrackSize` no próprio procedimento de janela, antes dos *hooks*, e guarda o valor desde a criação da janela. Correção: `Win32Interop.TryRemoveMinimumTrackSize` põe um *subclass* nativo (`GWLP_WNDPROC`) na frente do WPF, que troca o `ptMinTrackSize` por 1×1 antes de o WPF ler, e faz um redimensionamento 1×1 antes do primeiro `Show` para o WPF reler o valor; o *subclass* se retira no `WM_NCDESTROY`. Medido pelo agente: a janela oculta passou de 136×40 para 1×1 (o tamanho final, com o ícone visível, fica para o reteste). Isso também afeta o encaixe nas bordas e a posição do contador (ATV-12/13), que usavam a janela larga; a conferir no reteste.
- `dotnet build` da solução: 0 avisos, 0 erros. O app abriu e ficou de pé por 5 s (teste rápido do agente; depois foi finalizado).

### ATV-13 (concluída no commit `baeac68`)

- Etapa 2 (15/12/2026): 750 testes (111 novos); cobertura total de 99,7% das linhas e 100% dos branches (504/504). Testes manuais D1–D8 aprovados.
- Criado: `Overlay/PixelGeometry` (`PixelPoint`, `PixelSize`, `PixelRect`, `MonitorInfo`), `IconPlacement`, `DragGesture`; arrastar, posição salva, multimonitor e DPI no `FloatingIndicatorWindow`.

### ATV-12 (concluída no commit `fbe7365`)

- Etapa 2 (15/12/2026): 639 testes (21 novos) aprovados em 3 execuções seguidas do agente principal (e 1 do subagente). Cobertura total de 99,7% das linhas e 100% dos branches (454/454); 100% em `IndicatorViewModel`. Testes manuais I1–I9 aprovados.
- Capturas de cada estado para o PR (Definição de pronto): não há PR (o projeto não faz push); fica pendente.
- Criado: `Overlay/IndicatorViewModel` (estado, apps, contador, pausa, visibilidade, `PulseRequested`), visual vetorial e pulso no `FloatingIndicatorWindow.xaml(.cs)`.

### ATV-11 (concluída no commit `53915d0`)

- Etapa 2 (15/12/2026): 618 testes (30 novos) aprovados em 3 execuções seguidas do subagente e em mais 3 do agente principal. Cobertura total de 99,7% das linhas e 100% dos branches (444/444); 100% em `RecurringAction`, `OverlayWindowStyles` e `FloatingIconVisibility`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). A janela e o `Win32Interop` são `[ExcludeFromCodeCoverage]`. Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Threading/RecurringActionTests` (argumentos, `Start`/`Stop`/`Dispose`, *tick* de timer antigo ou já parado ignorado, ação que lança registrada no log), `Overlay/OverlayWindowStylesTests` e `Overlay/FloatingIconVisibilityTests`.
- Testes manuais (15/12/2026): J1–J7 ✅. Na primeira tentativa o usuário não viu o ícone: ele estava no canto superior direito do monitor principal (o da esquerda, 2560×1080), junto da divisa com o segundo monitor; a preparação da atividade passou a dizer isso.
- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Overlay/`: `OverlayWindowStyles` (valores Win32 e `ToOverlay`, que soma `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST`, tira `WS_EX_APPWINDOW` e mantém o resto, como o `WS_EX_LAYERED`) e `FloatingIconVisibility.ShouldShow` (provisório: visível quando o estado ≠ `Idle`).
  - `src/CamMicIndicator.Core/Threading/RecurringAction.cs`: ação periódica com `TimeProvider`, só enquanto iniciada (`Start`/`Stop`/`Dispose`), ignora *ticks* de um timer já parado e registra falhas no log.
  - App: `Interop/Win32Interop` (`LibraryImport` de `Get/SetWindowLongPtrW`, com as versões `*LongW` para processo de 32 bits, e `SetWindowPos`), `FloatingIndicatorWindow.xaml(.cs)` (propriedades da janela, estilos aplicados no `SourceInitialized` antes do primeiro `Show`, *hook* de `WM_MOUSEACTIVATE` → `MA_NOACTIVATE`, `ShowPassive`/`HidePassive`/`ShowFor`, *topmost* reafirmado a cada 5 s só enquanto visível), texto `FloatingIconTitle` no `Strings.resx`, `AllowUnsafeBlocks` no `.csproj` (exigido pelo `LibraryImport`) e `App.xaml.cs` ligando o `StateChanged` do agregador à janela.
  - Visual provisório (círculo escuro com ponto vermelho, 40×40, no canto superior direito da área de trabalho) até a ATV-12/13.
- Com o app aberto (PID 45852), o `dotnet build` da solução falhou só na cópia do DLL para o `bin` do App; o App foi compilado numa pasta temporária (0 avisos) e o projeto de testes compilou normalmente.

### ATV-10 (concluída no commit `1165611`)

- Etapa 2 (15/12/2026): 588 testes (88 novos) aprovados em 3 execuções seguidas do subagente e em mais 3 do agente principal. Cobertura total de 99,7% das linhas e 100% dos branches (436/436); 100% em `SettingsService`, `AppSettingsNormalizer`, `AppSettings`, `IconPosition`, `IgnoredApp`, `SettingsChangedEventArgs` e `AppConstants`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03). Nenhuma mudança de produção na Etapa 2.
- Testes criados: `Settings/SettingsServiceTests` (C1–C8, *debounce*, `Flush`/`Dispose`, arquivo bloqueado, `.bak` existente ou impossível de criar, versão, formato do JSON, falhas inesperadas no timer e no `Flush`), `AppSettingsNormalizerTests`, `AppSettingsTests`, `SettingsChangedEventArgsTests`, um teste novo em `AppConstantsTests` e o dublê `ThrowingDebugLog` (lança numa mensagem marcada, para chegar ao `catch` do timer e ao `finally` que restaura o *dirty*).
- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Settings/`: `AppSettings` (record imutável com os padrões da seção 8.1, `Version` = 1, faixas de tamanho e opacidade), `FloatingIconMode`, `IconPosition(Monitor, X, Y)` (nula até o primeiro arraste), `IgnoredApp(AppId, DisplayName)`, `AppSettingsNormalizer` (interno: *clamp*, modo desconhecido → padrão, ignorados sem vazios/repetidos, correções registradas no log), `ISettingsService` + `SettingsChangedEventArgs(Previous, Current)` e `SettingsService` (`Load`, `Update(Func<AppSettings, AppSettings>)`, `Flush`, `Dispose`).
  - `AppConstants`: `SettingsFileName` e `SettingsFilePath`.
  - `App.xaml.cs`: cria o `SettingsService`, chama `Load()` antes da detecção e o libera por último no `OnExit` (grava o que estiver pendente).
- Atividade corrigida: espessura/cor da borda e os enums `AllMonitors`/`Solid` eram da borda de compartilhamento (fora do escopo); não entram no `settings.json`.
- Com o app aberto (PID 45852), o `dotnet build` da solução falhou de novo só na cópia do DLL para o `bin` do App; o App foi compilado numa pasta temporária (0 avisos) e o projeto de testes compilou normalmente.

### ATV-09 (concluída no commit `5c974f1`)

- Etapa 2 (14/12/2026): 500 testes (87 novos) aprovados em 5 execuções seguidas do subagente e em mais 5 do agente principal. Cobertura total de 99,7% das linhas e 100% dos branches (374/374); 100% de linhas e branches em `UsageStateAggregator`, `AppUsages`, `AppUsageKey`, `NoUsageFilter` e `UsageStateChangedEventArgs`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03).
- Testes criados: `Aggregation/UsageStateAggregatorTests` (A1–A10, *debounce*, `Stop`/`Dispose`/`Refresh`, filtro, exceções de provedores e *handlers*, log), `AppUsagesTests`, `UsageStateChangedEventArgsTests`, `NoUsageFilterTests` e os dublês `ScriptedDeviceUsageProvider` (lança em `Start`/`Stop`, evento em voo depois do `Stop`), `DelegateUsageFilter`, `SwitchableDebugLog` e `CapturingTimeProvider` (dispara *callbacks* de timers já descartados, falha ao criar o timer). O A10 usa 8 threads com `Barrier`.
- Ajustes de produção na Etapa 2: dois branches inalcançáveis removidos do `UsageStateAggregator` (`_timer!` no `ScheduleTimer`, porque o timer sempre existe enquanto o agregador está inicializado; `Earliest` reescrito sem a comparação de `DateTimeOffset?`). Prefixo `A1_`…`A10_` tirado dos nomes dos testes (padrão `Given_When_Then`); o caso fica num comentário.
- Criado/alterado na ATV-09 (Etapa 1):
  - `src/CamMicIndicator.Core/Aggregation/`: `UsageStateAggregator` (assina N provedores, liga e desliga os provedores, leitura inicial, *debounce* assimétrico com `TimeProvider`, `Refresh()` para a lista de ignorados); `IUsageStateAggregator` + `UsageStateChangedEventArgs(Previous, Current, Active, Started, Stopped, IsInitial)`; `IUsageFilter` + `NoUsageFilter` (ponto de extensão da ATV-21); `AppUsages` (junta os usos por `(Kind, AppId)` e ordena a lista) e `AppUsageKey`.
  - `App.xaml.cs`: cria o agregador com a câmera e o microfone e chama só `_aggregator.Start()`; no fim, o agregador para os provedores antes de eles serem liberados.

### ATV-08 (concluída no commit `b7d80be`)

- Testes manuais trocados por testes de integração (pedido do usuário, 14/12/2026): R1 (Chrome, Edge, Firefox, Brave), R2 (pacote da Câmera) e R6 (Teams, Discord; OBS e Zoom não instalados, o teste termina sem verificar) rodam com os leitores reais em `Apps/AppInfoResolverIntegrationTests.cs`, mais um teste sobre todos os processos em execução. A atividade não tem mais teste manual.
- O nome real do pacote da Câmera em pt-BR é "Câmera do Windows" (o enunciado dizia "Câmera"); a atividade foi corrigida.
- Etapa 2 (14/12/2026): 410 testes (97 novos) aprovados em 5 execuções seguidas do subagente e em mais 4 do agente principal. Cobertura total de 99,6% das linhas e 100% dos branches (272/272); 100% em `AppInfoResolver`, `KnownBrowsers`, `AppIds`, `ProcessUsageBuilder`, `CameraSensorProvider` e `AudioSessionProvider`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03).
- Testes criados/alterados: `AppInfoResolverTests`, `KnownBrowsersTests`, `AppInfoResolverIntegrationTests`, os dublês `FakeFileVersionReader`, `FakePackageInfoReader`, `FakeAppNameTexts` e `FakeAppInfoResolver` (nome por `AppId`, registro das chamadas), e testes novos em `AppIdsTests`, `ProcessUsageBuilderTests`, `CameraSensorProviderTests` e `AudioSessionProviderTests`.
- Uma execução isolada do subagente teve *timeout* em `SingleInstanceGuardTests.Given_ClientClosesWithoutWriting_When_Received_Then_EmptyCommandIsIgnored` (ATV-03, logo depois do build); não se repetiu em 9 execuções. Ver pendências.
- Criado/alterado na Etapa 1:
  - `src/CamMicIndicator.Core/Apps/`: `IAppInfoResolver` + `AppInfo(DisplayName, IsBrowser)`; `AppInfoResolver` (pacote → `DisplayName` → parte legível do *family name*; Win32 → `FileDescription` → `ProductName` → nome do arquivo; navegador recebe o texto da aba; `pid:<n>` recebe o texto de processo protegido; cache com `ConcurrentDictionary` + `Lazy`; falhas de leitura registradas no log e substituídas pelo próximo nome); `KnownBrowsers` (chrome, msedge, firefox, brave, opera); `IAppNameTexts`.
  - `src/CamMicIndicator.Core/Platform/`: `IFileVersionReader`/`FileVersionReader` (`FileVersionInfo`) e `IPackageInfoReader`/`PackageInfoReader` (`PackageManager.FindPackagesForUser("", pfn)`), ambos *wrappers* `[ExcludeFromCodeCoverage]`.
  - `Domain/AppIds.cs`: `TryGetProtectedProcessId`.
  - `Detection/ProcessUsageBuilder.cs`: novo parâmetro `IAppInfoResolver`; o `DisplayName` de cada uso vem do resolvedor. `CameraSensorProvider` e `AudioSessionProvider` ganharam o parâmetro (depois de `processes`).
  - App: `AppNameTexts` (implementa `IAppNameTexts` com o `Strings.resx`), textos `AppNameBrowserTab` e `AppNameProtectedProcess` no `Strings.resx`, e `App.xaml.cs` criando o `AppInfoResolver`.

### ATV-07 (concluída no commit `2830376`)

- Testes manuais (14/12/2026): V6 ✅ e V7 ✅ (o Windows avisou sozinho: usos sumiram em < 1 s; a conferência de 3 s ficou só como segurança). V8 ✅ com o Brave como administrador (a 1ª tentativa usou o Gravador de Som, que não roda elevado). No V8 o uso do microfone piscou (1 → 0 → 1 em 60 ms): o *debounce* do agregador (ATV-09) deve absorver.
- Etapa 2 concluída (14/12/2026): 313 testes (54 novos) aprovados em 5 execuções seguidas. Cobertura total de 99,5% das linhas e 100% dos branches (232/232); 100% em `ProcessInspector`, `ProcessUsageBuilder`, `ProcessUsages`, `CameraSensorProvider`, `DeviceUsage` e `DeviceUsageSet`. As 4 linhas descobertas continuam sendo da `SingleInstanceGuard` (ATV-03).
- Ajustes de produção na Etapa 2: o cache do `ProcessInspector` passou a guardar o horário de criação como `DateTime` não nulo (sem branches inalcançáveis); o `CameraSensorProvider` só cria o temporizador se continuar iniciado depois da fonte, porque um *handler* do primeiro relatório pode chamar `Stop()` dentro do `Start()` (o `Lock` é reentrante) e o temporizador ficaria sem dono.
- Testes criados/alterados: `ProcessInspectorTests` (V1–V5, cache, *handles*, `IsRunning`), o dublê `FakeProcessQueryApi`/`FakeQueriedProcess`, `FakeProcessInspector` (horário de criação, PFN, `Remove`, `IsRunning` que lança, registro das chamadas) e testes novos em `ProcessUsageBuilderTests`, `ProcessUsagesTests`, `DeviceUsageTests`, `DeviceUsageSetTests` e `CameraSensorProviderTests`.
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
| 07 | ✅ Concluída — `ProcessInspector` completo, conferência periódica da câmera; V6–V8 aprovados; 313 testes no total | `2830376` |
| 08 | ✅ Concluída — `AppInfoResolver`; testes manuais trocados por testes de integração; 410 testes no total | `b7d80be` |
| 09 | ✅ Concluída — `UsageStateAggregator` (*debounce* 300 ms/1 s, deduplicação por app, evento inicial); 500 testes no total | `5c974f1` |
| 10 | ✅ Concluída — `SettingsService` (JSON, *clamp*, `.bak`, gravação atômica com *debounce*); 588 testes no total | `1165611` |
| 11 | ✅ Concluída — janela de sobreposição sem foco, fora da barra e do Alt+Tab, *topmost* reafirmado a cada 5 s; J1–J7 aprovados; 618 testes no total | `53915d0` |
| 12 | ✅ Concluída — estados visuais vetoriais (microfone, câmera, os dois, pausa), contador de apps, pulso de ~3 s; I1–I9 aprovados; 639 testes no total | `fbe7365` |
| 13 | ✅ Concluída — arrastar sem foco, encaixe a 16 DIPs, centro salvo por monitor, restauração e DPI; D1–D8 aprovados; 750 testes no total | `baeac68` |
| 14 | ✅ Concluída — tooltip com horário, painel de apps, clique/clique duplo, menu (ocultar até o próximo uso, Sair); T-1 a T-9 aprovados; 848 testes no total | `afd0f08` |
| 15 | ✅ Concluída — bandeja com H.NotifyIcon (ícone por estado, tooltip, pausa em memória, Sair); B1–B3, B5–B7 aprovados (B4 na ATV-16); 778 testes no total | `c564fb8` |
| 16 | ✅ Concluída — `StartupService`, `--autostart`, item "Iniciar com o Windows"; S1, S4b, S5, S6, S8 e B4 aprovados (S2–S4 com reinício adiados); 920 testes no total | `d21432d` |
| 17 | ✅ Concluída — toasts com agrupamento, silêncio contra repetição e pausa; N2, N3, N5, N7, N8 aprovados (N1, N4, N6 na ATV-18); 982 testes no total | `73d8548` |
| 18 | 🔧 Etapas 1 e 2 concluídas — composição final, tratadores globais de exceção, publicação self-contained; 1004 testes no total. Testes manuais, relatório e tag `v0.1.0-mvp` na rodada final | `31c899b` |
| 19 | 🔧 Etapas 1 e 2 concluídas — janela de Configurações (abas, efeito imediato, restaurar padrões, janela única, tema do Windows); 1052 testes no total | `64393f8` |
| 20 | 🔧 Etapas 1 e 2 concluídas — tamanho, opacidade, sempre visível, pulso contínuo, click-through (com saída pela bandeja), ocultar da captura; 1112 testes no total | `321df14` |
| 21 | 🔧 Etapas 1 e 2 concluídas — lista de apps ignorados (marca no agregador, sem toast, painel "(ignorado)", Configurações); 1200 testes no total | `b7ba48b` |
| 23 | 🔧 Etapas 1 e 2 concluídas — ícone de cada app no painel (genérico na hora, troca ao carregar, nítido no DPI) e nos toasts (`AppLogoOverride`, PNGs apagados ao sair); 1281 testes no total | — |
| 29, 30 | ⏳ Pendentes (Fase 2) | — |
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
| 14/12/2026 | Nome amigável resolvido no provedor (`ProcessUsageBuilder`), fora da thread da UI: os usos já chegam com o `DisplayName` final (análise 7.1 põe o `AppInfoResolver` na camada de detecção) | `ProcessUsageBuilder`, `AppInfoResolver` |
| 14/12/2026 | Textos "(aba do navegador)" (browser tab) e "Processo protegido (PID n)" (protected process) ficam no `Strings.resx` e chegam ao Core pela interface `IAppNameTexts` (RNF09; o Core não depende do App) | `IAppNameTexts`, `AppNameTexts` |
| 14/12/2026 | Agregador: *debounce* de 300 ms no início (todos os inícios pendentes saem juntos quando o mais antigo vence, então câmera e microfone juntos viram uma transição) e de 1 s no fim (uso que volta nesse tempo não para) | `UsageStateAggregator` |
| 14/12/2026 | Uso visto por menos de 300 ms é publicado assim mesmo (e para 1 s depois): o indicador não esconde um uso, por mais curto que seja | `UsageStateAggregator` |
| 14/12/2026 | Duplicatas juntadas por `(Kind, AppId)`; o representante é o uso mais antigo (depois o menor PID e a fonte). Eventos só quando o conjunto de apps muda; troca de PID do mesmo app não gera evento | `AppUsages`, `UsageStateAggregator` |
| 14/12/2026 | O agregador liga e desliga os provedores (não os libera); o `Start()` publica sempre o evento inicial (`IsInitial`, inclusive `Idle`), sem *debounce*; o `Stop()` publica a volta a `Idle` quando havia uso | `UsageStateAggregator` |
| 14/12/2026 | Lista de ignorados (ATV-21) entra pelo `IUsageFilter` e o `Refresh()` reaplica o filtro; filtro que lança é registrado e o uso fica (sem marca) | `IUsageFilter`, `UsageStateAggregator` |
| 14/12/2026 | Testes manuais só quando uma pessoa é indispensável (usar câmera/microfone, app real em uso, reinício, conferência visual); o resto vira teste de integração com `[Trait("Category", "Integration")]`, que termina sem verificar quando o recurso não existe | [índice](atividades/README.md), ATV-08 |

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
| 15/12/2026 | Tempo do toast na tela fica com o Windows ("Ignorar notificações após", mínimo de 5 s): o app não remove o toast antes, porque ele sumiria também da central (pedido do usuário) | `ToastPresenter` |
| 15/12/2026 | Publicação self-contained em arquivo único `win-x64`, sem compressão (ela dobrava a memória privada): o destino final é a Microsoft Store, cujo MSIX não instala o runtime do .NET 10. Formato da Store (MSIX × EXE) decidido na ATV-29 | `win-x64.pubxml`, ATV-18, ATV-29 |
| 15/12/2026 | Testes manuais de **todas** as atividades adiados para o fim do projeto: a seção **Testes manuais** fica no arquivo de cada atividade como roteiro (itens ⏳) e não bloqueia a Etapa 2 nem o commit (pedido do usuário) | `AGENTS.md`, [índice](atividades/README.md) |
| 15/12/2026 | Exceções não tratadas: registradas; na thread da UI o app continua, salvo mais de 5 em 1 min; tarefas não observadas nunca fecham o app | `UnhandledExceptionPolicy` |
| 15/12/2026 | Ícone flutuante sem tamanho mínimo de arraste: *subclass* nativo na frente do WPF troca o `ptMinTrackSize` por 1×1 (um *hook* do `HwndSource` chega tarde); sem isso a janela não fica menor que 136 px de largura | `Win32Interop.TryRemoveMinimumTrackSize` |
| 15/12/2026 | "Restaurar padrões" volta as preferências da seção 8.1 e mantém a posição do ícone e a lista de apps ignorados (pedido do usuário); religa a inicialização só quando ela está desligada (nunca reverte a desativação do Windows) | `SettingsViewModel` |
| 15/12/2026 | Janela de Configurações única, com tema Fluent do WPF seguindo o Windows (`ThemeMode="System"`) só nela; a segunda instância libera o primeiro plano (`AllowSetForegroundWindow`) antes de pedir a janela | `SettingsWindow`, `App.xaml.cs` |
| 16/12/2026 | Tamanho do ícone por escala do desenho de 40 DIPs (`LayoutTransform`) e opacidade na janela inteira; em `Idle` no modo "sempre visível", círculo cinza translúcido com os dois símbolos | `FloatingIndicatorWindow`, `IndicatorViewModel` |
| 16/12/2026 | Click-through liga `WS_EX_TRANSPARENT \| WS_EX_LAYERED` e desliga só o `WS_EX_TRANSPARENT` (o WPF precisa do `WS_EX_LAYERED`); a saída fica no item "Desligar click-through" da bandeja | `OverlayWindowStyles`, `TrayIconViewModel` |
| 16/12/2026 | "Ocultar da captura" só com build ≥ 19041 (`Environment.OSVersion`, lido por `RtlGetVersion`); sem suporte, opção desabilitada com explicação e valor salvo ignorado; nunca `WDA_MONITOR` | `ScreenCaptureExclusion` |
| 16/12/2026 | Pulso contínuo substitui o pulso curto enquanto toca; para em `Idle`, ao desligar a opção, ao esconder o ícone e quando "Efeitos de animação" do Windows são desligados | `IndicatorViewModel`, `FloatingIndicatorWindow` |
| 16/12/2026 | App ignorado só perde os toasts: o agregador marca `IsIgnored` e o uso continua no ícone, no painel ("(ignorado)") e na bandeja; mudança da marca gera um evento sem inícios/fins | `UsageStateAggregator`, `NotificationService`, ATV-21 |
| 16/12/2026 | Ignorar: `AppId` exato sem diferenciar maiúsculas; `pid:<n>` não pode; navegador pede confirmação (vale para todas as abas); apps da sessão só em memória | `IgnoredAppList`, `IgnoredAppsEditor`, `SessionApps` |
| 16/12/2026 | Toasts de início ligados por padrão de novo (`notifyOnStart` = `true`), com a opção mantida nas Configurações: apps confiáveis vão para a lista de ignorados (pedido do usuário) | `AppSettings`, análise 8.1 |
| 16/12/2026 | Ícones dos apps por `IAppIconResolver<TImage>` próprio (genérico, o Core não depende do WPF), e não dentro do `IAppInfoResolver`; o App usa `BitmapSource` congelado | `AppIconResolver`, ATV-23 |
| 16/12/2026 | Ícone do painel com 20 DIPs, pedido no tamanho exato em pixels físicos (20 px a 100 %, 40 px a 200 %); sem ícone legível (arquivo ausente, processo protegido) fica o genérico vetorial | `AppIconImage`, `AppIconResolver` |
| 16/12/2026 | Ícone do toast: PNG de 96 px por app em `%LOCALAPPDATA%\CamMicIndicator\toast-icons`, apagado na abertura e ao sair; sem ícone, o toast fica com o logo do próprio app | `ToastIconFiles`, `ToastPresenter` |
| 15/12/2026 | Textos no XAML por `{x:Static res:Strings...}`: a classe `Strings` é pública e o código do `.resx` é gerado antes do assembly temporário do WPF | `CamMicIndicator.App.csproj` |

## Pendências conhecidas

- **Rodada final de testes manuais** (fim do projeto): seções **Testes manuais** com itens ⏳ de todas as atividades, a começar pela ATV-18 (relatório `docs/testes/relatorio-mvp.md`, critérios da seção 13, tag `v0.1.0-mvp`), que já reúne os adiados da ATV-06 (W5), 15 (B3), 16 (S2–S4) e 17 (N1, N4, N6).

- `tools/PocDetection.Tests`: o `ConsentStoreLocationTests` ainda espera 2 capacidades (a PoC passou a ter 4). A PoC é descartável e fica fora do CI; corrigir só se ela voltar a ser usada.
- `SingleInstanceGuardTests.Given_ClientClosesWithoutWriting_When_Received_Then_EmptyCommandIsIgnored` estourou o *timeout* de 5 s uma vez (máquina carregada, logo depois do build); possível teste instável.
- `SingleInstanceGuard`: o `catch (AggregateException)` do `WaitForListener` não é coberto por testes (sem forma determinística de provocar).
- `HKCU\Software\CamMicIndicatorTests\PocDetection` é deixada pelos testes da `tools/PocDetection.Tests`; os testes do produto limpam as próprias subchaves.
- ATV-15: o B4 foi aprovado nos testes da ATV-16 (15/12/2026); o B3 (marca de pausa junto do círculo, com os toasts) vai para os testes reais da ATV-18.
- ATV-17: N1, N4 e N6 (toasts reais e Não perturbe) adiados para a ATV-18 (pedido do usuário, 15/12/2026: testes reais no fim do projeto).
- O teste de integração do C7 termina sem verificar nada quando o Media Foundation não está disponível (ex.: Windows Server do CI); na máquina de desenvolvimento ele roda os 100 ciclos.
- Com o app aberto, o `dotnet build` em Debug falha ao copiar o `CamMicIndicator.Core.dll` para o `bin` do App (arquivo em uso); feche o app antes de compilar.
- `Stop()`/`Dispose()` do provedor propagam a exceção de um *handler* do `UsageChanged` (o *callback* do Media Foundation registra e segue); o `Dispose()` libera a fonte mesmo assim.
- Primeira gravação do Gravador de Som depois de abri-lo: o ícone aparece ~4 s depois do clique em gravar (as seguintes são instantâneas). O log mostra que a sessão WASAPI só fica ativa nesse momento e o app reage em ~400 ms; provável demora do Gravador/headset sem fio (G435) ao abrir o microfone. Revisar no fim do MVP (ATV-18), por exemplo comparando com um microfone com fio e com o indicador do próprio Windows (pedido do usuário, 15/12/2026).
- ATV-16: testes manuais com reinício (passos 3, 4 e o reinício do 5: S2, S3, S4) adiados pelo usuário (15/12/2026); fazer quando puder reiniciar o PC, no máximo na ATV-18.
- ATV-06, W5 (conectar e desconectar o microfone USB durante o uso) adiado pelo usuário; dá para fazer com o receptor USB do G435.
- Nome do produto "CamMic Indicator" é provisório (centralizado em `AppConstants`).
- ATV-18: memória privada de ~73 MB logo depois de abrir (meta da seção 13: ~50 MB). Confirmar no T13; se continuar acima, criar uma atividade de otimização antes da Fase 2.
