# Projeto

- Indicador de uso de câmera, microfone e compartilhamento de tela para Windows (nome provisório **CamMic Indicator**).
- Análise: `docs/Analise.md`. Atividades de implementação: `docs/atividades/` (índice em `docs/atividades/README.md`).
- Ao implementar uma atividade (`ATV-xx`), seguir o escopo do arquivo dela e validar contra a sua **Fase de teste** (DEVE / NÃO DEVE / Resultado esperado). Ao concluir, marcar os itens da "Definição de pronto".
- Não implementar o que estiver em "Fora" do escopo da atividade; se for necessário, perguntar antes.

# Ambiente e estrutura

- Windows 10 1903+ / Windows 11. .NET 8 (LTS) + WPF. Confirmar o SDK com `dotnet --version` antes de compilar; se houver `global.json`, respeitar a versão declarada.
- Estrutura prevista (ATV-03):
  - `src/CamMicIndicator.Core` — domínio, detecção, agregador e serviços sem UI (não pode depender de WPF).
  - `src/CamMicIndicator.App` — WPF, janelas, bandeja, toasts.
  - `tests/CamMicIndicator.Core.Tests` — xUnit.
  - `tools/` — provas de conceito (ex.: `tools/PocDetection`).
  - `installer/` — script do Inno Setup.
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
- Janelas de sobreposição (ícone e borda) nunca roubam o foco (RNF04).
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

- Ao terminar a Etapa 1, pergunte ao utilizador, uma única vez por tarefa (usando `AskUserQuestion`):
  "A implementação está concluída? Posso gerar os testes?"
  Opções: "Sim, gerar testes" / "Ainda não, vou pedir ajustes" / "Não gerar testes".
- Só inicie a Etapa 2 com resposta afirmativa. Se o utilizador pedir ajustes, volte à Etapa 1 e repita a pergunta ao concluir.
- Se o pedido original já pedir testes explicitamente (ex.: "com testes", "e gere os testes"), a confirmação é dispensada.
- Após os testes, execute-os, gere o relatório de cobertura e valide-o.
- Em seguida, revise com o SonarQube cada arquivo (produção e teste) criado ou alterado na tarefa:
  execute a skill `sonarqube:sonar-analyze` em cada um, corrija os apontamentos
  (com `sonarqube:sonar-fix-issue` quando aplicável) e repita até não restar nenhum.
  Se a skill falhar (CLI/MCP ausente ou sem autenticação), informe o utilizador antes de seguir.
- Ao final da Etapa 2, pergunte ao utilizador, uma única vez por tarefa (usando `AskUserQuestion`):
  "Os testes foram finalizados? Posso realizar o commit?"
  Opções: "Sim" / "Ainda não, vou pedir ajustes".

# Testes e cobertura (C#)

- A geração dos testes ocorre na Etapa 2.
- Não gere arquivos de testes para scripts (PowerShell, Inno Setup), exceto se solicitado.
- Framework: xUnit. Nomeie os métodos de teste no padrão `Given_When_Then`, por exemplo `Given_StopTimeIsZero_When_ReadActive_Then_ReturnsUsage`.
- Busque 100% de cobertura (classes, métodos, linhas e branches) do código novo ou alterado na tarefa, e de todas as classes explicitamente solicitadas. Cubra todos os fluxos condicionais.
- O código de `Core` deve ser testável sem registro, processos ou relógio reais: usar as abstrações `IRegistryReader`, `IProcessInspector` e `IClock` (ATV-04). Sem `Thread.Sleep` nos testes.
- Wrappers finos de P/Invoke e código de janela WPF que não podem ser testados unitariamente devem ficar isolados e marcados com `[ExcludeFromCodeCoverage(Justification = "...")]`; a lógica deles deve ficar em classes testáveis.
- Caso não consiga atingir a cobertura, explique o porquê.
- A revisão SonarQube ocorre na Etapa 2, após a validação da cobertura.

## Relatórios de cobertura

- Coleta com `coverlet.collector` (referenciado no projeto de testes):
  `dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults`
- Relatório legível com ReportGenerator (ferramenta local em `.config/dotnet-tools.json`):
  `dotnet tool run reportgenerator -reports:TestResults/**/coverage.cobertura.xml -targetdir:TestResults/coverage -reporttypes:"Html;TextSummary"`
- Resumo em `TestResults/coverage/Summary.txt`.

## Code smells

- Valide o código e garanta que não tenha code smells. Exemplos:
  - Métodos longos ou com complexidade cognitiva alta.
  - `async void` fora de *event handlers*.
  - Exceções genéricas capturadas sem registro ou sem nova lançada.
  - Recursos não liberados (`IDisposable`, *handles* Win32, objetos COM, `HICON`).

## Quality Gate do SonarQube para código novo

- Security Hotspots Reviewed: 100% (revisão feita no servidor SonarQube; o agente não consegue validar, apenas evitar introduzir hotspots).
- Coverage: mínimo de 100% (exceto o código marcado com `[ExcludeFromCodeCoverage]` conforme a regra acima).
- Maintainability, Reliability e Security: classificação A.
- Code Smells: 0.
