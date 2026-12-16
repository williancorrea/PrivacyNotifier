# Projeto

- Indicador de uso de câmera e microfone para Windows (nome provisório **CamMic Indicator**). Compartilhamento de tela e borda saíram do escopo (análise, seção 4.7).
- Análise: `docs/Analise.md`. Atividades de implementação: `docs/atividades/` (índice em `docs/atividades/README.md`).
- Progresso: `docs/PROGRESSO.md` — ler no início de cada sessão para saber a atividade em andamento, a etapa e o próximo passo; atualizar ao concluir cada etapa e antes de cada commit (situação das atividades, decisões tomadas e pendências).
- Ao implementar uma atividade (`ATV-xx`), seguir o escopo do arquivo dela e validar contra a sua **Fase de teste** (DEVE / NÃO DEVE / Resultado esperado). Ao concluir, marcar os itens da "Definição de pronto".
- Não implementar o que estiver em "Fora" do escopo da atividade; se for necessário, perguntar antes.

# Ambiente e estrutura

- Windows 10 1903+ / Windows 11. .NET 10 (LTS) + WPF. Confirmar o SDK com `dotnet --version` antes de compilar; se houver `global.json`, respeitar a versão declarada.
- Estrutura prevista (ATV-03):
  - `src/CamMicIndicator.Core` — domínio, detecção, agregador e serviços sem UI (não pode depender de WPF).
  - `src/CamMicIndicator.App` — WPF, janelas, bandeja, toasts.
  - `tests/CamMicIndicator.Core.Tests` — xUnit.
  - `tools/` — provas de conceito (ex.: `tools/PocDetection`).
  - `installer/` — empacotamento MSIX (`build-msix.ps1`, manifesto e logos em `installer/msix/`).
- Executar os comandos `dotnet` a partir da raiz do repositório, apontando para a solução ou para o projeto alvo (`dotnet build <projeto>.csproj`).
- Foi instalado o Python no PowerShell; para utilizar, use `py`.

# IMPORTANTE

- **SEMPRE** interaja comigo utilizando o idioma português do Brasil.
- **SEMPRE** que tiver dúvidas, me pergunte um tópico por vez e aguarde a resposta; se for uma escolha entre opções, use `AskUserQuestion`.
- Todo o código e os comentários gerados devem utilizar o idioma inglês.
  - A regra vale também para mensagens de erro, logs, mensagens de asserção, nomes de teste e demais strings do código.
  - Documentação (`README.md`, `docs/`) permanece em português do Brasil.
  - Textos da interface ficam em pt-BR **somente** nos arquivos de recursos (`Strings.resx`), nunca fixos no código ou no XAML (RNF09). Ao citá-los em comentários, use aspas e acrescente a tradução (ex.: `"Sair"` (Exit)).
  - Código preexistente fora do padrão deve ser traduzido ao ser revisado; em alterações pontuais, traduzir ao menos o que foi escrito ou modificado.

# Regras do produto (nunca violar)

- O app **nunca** abre câmera, microfone ou captura de tela.
- **Nenhuma** conexão de rede e nenhuma telemetria (RNF03).
- Roda **sem administrador**: escrever apenas em HKCU e em `%APPDATA%`/`%LOCALAPPDATA%` (RNF02).
- Somente leitura em `CapabilityAccessManager\ConsentStore` e em `Explorer\StartupApproved\Run`.
- A janela de sobreposição (ícone flutuante) nunca rouba o foco (RNF04).
- Sem injeção de código, sem *hooks* de teclado de baixo nível (`WH_KEYBOARD_LL`); usar `RegisterHotKey` e `SetWinEventHook` com `WINEVENT_OUTOFCONTEXT`.
- Testes que mexem no registro usam somente `HKCU\Software\CamMicIndicatorTests`.

# Commits

- **NUNCA** adicione co-author.
- **NUNCA** faça push.

# Escopo e segurança

- Preserve alterações preexistentes do utilizador.
- Limite as mudanças ao projeto e aos arquivos necessários para a solicitação.
- Não edite arquivos gerados (`bin/`, `obj/`, `*.g.cs`), pacotes restaurados ou artefatos de build, salvo solicitação explícita.

# Execução e validação no sandbox

- Execute inicialmente comandos de inspeção, build e testes no sandbox.
- Quando um comando necessário falhar por bloqueio de rede, permissão ou limitação do sandbox, repita-o com escalonamento de permissão, informando de forma objetiva o motivo e a ação que será executada.
- Isso também se aplica ao `dotnet restore` (acesso ao NuGet) e à instalação de ferramentas (`dotnet tool restore`). Não forçar modo offline nem trocar fontes de pacotes apenas para evitar o bloqueio.
- Não contorne bloqueios do sandbox com meios alternativos; solicite a permissão apropriada.
- Testes manuais que dependem de hardware ou de apps reais (câmera, microfone, Teams, Zoom, reinício do Windows) não podem ser feitos pelo agente: liste-os para o utilizador executar.

# Encerramento da tarefa

- Informe os arquivos alterados.
- Registre os comandos de validação executados, os seus resultados e qualquer validação que não tenha sido possível concluir (incluindo os testes manuais da atividade que ficaram pendentes).

# Qualidade de código

- Adicione LOG quando necessário (log local de depuração, desligado por padrão — seção 9 da análise).
- Remova `using` não utilizados.
- Siga o `.editorconfig`, `Nullable` habilitado e `TreatWarningsAsErrors` configurados na solução; o build não pode ter *warnings*.
- Inclua ou atualize testes para mudanças de comportamento, na Etapa 2 (ver "Fluxo de trabalho em duas etapas").

# Subagentes

- Use subagentes apenas para subtarefas independentes e paralelizáveis.
- A geração de testes deverá utilizar o modelo sonnet; é feita na própria sessão, se possível.
- Antes de concluir, reveja e integre os resultados, verificando conflitos e validações.
- Encerre os subagentes quando não forem mais necessários.

# Fluxo de trabalho em duas etapas

> "Etapa" para não confundir com as Fases 0–3 do roadmap.

## Etapa 1 — Implementação

- Implemente a solicitação e valide apenas com compilação (`dotnet build`), sem criar nem executar testes.
- Não gere testes de forma proativa durante a implementação.

## Etapa 2 — Testes (somente após confirmação)

- Testes manuais ficam **todos adiados para o fim do projeto**, de todas as atividades (pedido do utilizador, 15/12/2026). Ao terminar a Etapa 1, não peça a execução: mantenha a seção **Testes manuais** da atividade com os itens ⏳ (para a rodada final) e siga para a pergunta abaixo. Quando o utilizador fizer a rodada final, atualize os status (✅/❌/➖) e corrija o que reprovar.
- Ao terminar a Etapa 1, pergunte ao utilizador, uma única vez por tarefa (usando `AskUserQuestion`):
  "A implementação está concluída? Posso gerar os testes?"
  Opções: "Sim, gerar testes" / "Ainda não, vou pedir ajustes" / "Não gerar testes".
- Só inicie a Etapa 2 com resposta afirmativa. Se o utilizador pedir ajustes, volte à Etapa 1 e repita a pergunta ao concluir.
- Se o pedido original já pedir testes explicitamente (ex.: "com testes", "e gere os testes"), a confirmação é dispensada.
- Após os testes, execute-os, gere o relatório de cobertura e valide-o.
- Ao final da Etapa 2, pergunte ao utilizador, uma única vez por tarefa (usando `AskUserQuestion`):
  "Os testes foram finalizados? Posso realizar o commit?"
  Opções: "Sim" / "Ainda não, vou pedir ajustes".

# Testes e cobertura (C#)

- A geração dos testes ocorre na Etapa 2.
- Não gere arquivos de testes para scripts (PowerShell, Python, manifesto MSIX), exceto se solicitado.
- Framework: xUnit. Nomeie os métodos de teste no padrão `Given_When_Then`, por exemplo `Given_StopTimeIsZero_When_ReadActive_Then_ReturnsUsage`.
- Busque 100% de cobertura (classes, métodos, linhas e branches) do código novo ou alterado na tarefa, e de todas as classes explicitamente solicitadas. Cubra todos os fluxos condicionais.
- O código de `Core` deve ser testável sem registro, processos, COM (Media Foundation, WASAPI) ou relógio reais: usar as abstrações `IRegistryReader` e `IProcessInspector` (ATV-04), o `TimeProvider` do .NET para hora e temporizadores (falso nos testes) e as fontes falsas dos provedores (ATV-05, ATV-06). Sem `Thread.Sleep` nos testes.
- Wrappers finos de P/Invoke e código de janela WPF que não podem ser testados unitariamente devem ficar isolados e marcados com `[ExcludeFromCodeCoverage(Justification = "...")]`; a lógica deles deve ficar em classes testáveis.
- Caso não consiga atingir a cobertura, explique o porquê.

## Relatórios de cobertura

- Coleta com `coverlet.collector` (referenciado no projeto de testes). Cada projeto de testes aponta para o `coverage.runsettings` da raiz (`<RunSettingsFilePath>`), que exclui o código gerado (`obj/`):
  `dotnet test <projeto de testes> --collect:"XPlat Code Coverage" --results-directory TestResults`
- Relatório legível com ReportGenerator (ferramenta local em `dotnet-tools.json`; restaurar com `dotnet tool restore`):
  `dotnet tool run reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:TestResults/coverage" "-reporttypes:Html;TextSummary"`
- Resumo em `TestResults/coverage/Summary.txt`. Apagar `TestResults/` antes de cada medição, para não somar execuções antigas.

## Code smells

- Valide o código e garanta que não tenha code smells. Exemplos:
  - Métodos longos ou com complexidade cognitiva alta.
  - `async void` fora de *event handlers*.
  - Exceções genéricas capturadas sem registro ou sem nova lançada.
  - Recursos não liberados (`IDisposable`, *handles* Win32, objetos COM, `HICON`).
