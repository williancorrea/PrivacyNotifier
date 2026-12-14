# PrivacyNotifier

Indicador de uso de câmera e microfone para Windows (nome provisório **CamMic Indicator**). Mostra um ícone flutuante, sempre visível, enquanto algum app estiver usando a câmera ou o microfone, e diz **qual** app é.

- O app **nunca** abre a câmera ou o microfone: só consulta o estado mantido pelo Windows.
- Não faz nenhuma conexão de rede e não tem telemetria.
- Roda sem administrador.

Análise: [`docs/Analise.md`](docs/Analise.md) · Atividades: [`docs/atividades/`](docs/atividades/README.md)

## Requisitos

- Windows 10 1903 ou mais novo, ou Windows 11.
- [.NET SDK 10](https://dotnet.microsoft.com/download) (a versão está fixada em [`global.json`](global.json); confira com `dotnet --version`).

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/CamMicIndicator.Core` | Domínio, detecção e serviços sem interface (não depende de WPF) |
| `src/CamMicIndicator.App` | App WPF: ícone flutuante, bandeja e janelas. Gera `CamMicIndicator.exe` |
| `tests/CamMicIndicator.Core.Tests` | Testes xUnit do `Core` |
| `tools/` | Provas de conceito descartáveis da Fase 0 |
| `docs/` | Análise, atividades e resultados das provas de conceito |

## Compilar

Na raiz do repositório:

```powershell
dotnet build CamMicIndicator.slnx
```

O build trata *warnings* como erros (`Directory.Build.props`) e aplica as regras do `.editorconfig`, como a de `using` não utilizado.

## Testes e cobertura

```powershell
dotnet test tests/CamMicIndicator.Core.Tests/CamMicIndicator.Core.Tests.csproj --collect:"XPlat Code Coverage" --results-directory TestResults
```

Relatório legível (ReportGenerator, ferramenta local):

```powershell
dotnet tool restore
dotnet tool run reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:TestResults/coverage" "-reporttypes:Html;TextSummary"
```

O resumo fica em `TestResults/coverage/Summary.txt`. Apague `TestResults/` antes de cada medição.

## Executar

```powershell
dotnet run --project src/CamMicIndicator.App
```

O app abre **sem janela**. Por enquanto, sem o ícone da bandeja (ATV-15), ele só pode ser encerrado pelo Gerenciador de Tarefas.

| Argumento | Efeito |
|---|---|
| `--autostart` | Indica que o Windows abriu o app no logon: se outra instância já estiver rodando, sai em silêncio |
| `--debug-log` | Liga o log de depuração local em `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log` (desligado por padrão) |

Só roda uma instância por sessão de usuário. Abrir o app de novo à mão pede à instância que já está rodando para abrir as Configurações (a janela chega na ATV-19).
