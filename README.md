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
| `installer/` | Empacotamento MSIX, manifesto, logos e avisos de terceiros |
| `docs/` | Análise, atividades, resultados das provas de conceito e material da Microsoft Store (`docs/loja/`) |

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

O app abre **sem janela**, só com o ícone na bandeja. O menu desse ícone dá acesso às Configurações, à pausa das notificações e a "Sair". O ícone flutuante aparece quando um app usa a câmera ou o microfone.

| Argumento | Efeito |
|---|---|
| `--autostart` | Indica que o Windows abriu o app no logon: se outra instância já estiver rodando, sai em silêncio |
| `--debug-log` | Liga o log de depuração local em `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log` (desligado por padrão) |

Só roda uma instância por sessão de usuário. Abrir o app de novo à mão abre as Configurações da instância que já está rodando.

## Gerar o pacote (MSIX)

```powershell
./installer/build-msix.ps1
```

O pacote sai em `publish\msix\`, sem assinatura. Para instalá-lo localmente, assine-o com um certificado de teste ([ATV-29](docs/atividades/F2-29-instalador-assinatura.md#testes-manuais)). A primeira parte da versão precisa ser 1 ou maior, exigência da Microsoft Store.

## Publicar na Microsoft Store

- [Passo a passo do envio e notas de certificação](docs/loja/certificacao.md)
- [Ficha da loja em português, inglês e espanhol](docs/loja/ficha.md)
- [Política de privacidade](docs/loja/politica-de-privacidade.md)

As licenças das bibliotecas distribuídas estão em [`installer/msix/THIRD-PARTY-NOTICES.txt`](installer/msix/THIRD-PARTY-NOTICES.txt) e vão na pasta `Licenses` do pacote.
