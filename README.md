# CamMic Indicator

> **English:** CamMic Indicator is a lightweight Windows app that shows a floating icon while any app is using your camera or microphone, and tells you **which** app it is. It never opens the devices, has no network access or telemetry, and runs without administrator rights. The interface is available in 27 languages, including English, Spanish, Portuguese, French, German, Russian, Arabic, Chinese, Japanese and Korean (machine translated, except the original Portuguese; corrections are welcome); the documentation is in Brazilian Portuguese.

Indicador de uso de câmera e microfone para Windows. Mostra um ícone flutuante, sempre visível, enquanto algum app estiver usando a câmera ou o microfone, e diz **qual** app é.

- O app **nunca** abre a câmera ou o microfone: só consulta o estado mantido pelo Windows.
- Não faz nenhuma conexão de rede e não tem telemetria.
- Roda sem administrador.

[Análise](docs/Analise.md) · [Decisões e pendências](docs/Decisoes.md) · [Atividades](docs/atividades/README.md) · [Política de privacidade](docs/loja/politica-de-privacidade.md)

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
| `docs/` | Análise, decisões, atividades, resultados das provas de conceito e material da Microsoft Store (`docs/loja/`) |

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

O pacote sai em `publish\msix\`, sem assinatura. A primeira parte da versão precisa ser 1 ou maior, exigência da Microsoft Store.

Para instalá-lo localmente, assine-o com um certificado de teste:

1. Crie o certificado com `./installer/New-DevCertificate.ps1`. O script mostra a impressão digital e um comando `Import-Certificate`.
2. Rode esse comando uma vez, em um PowerShell **como administrador**, para o Windows confiar no certificado. Remova-o de `LocalMachine\TrustedPeople` quando terminar os testes.
3. Gere o pacote assinado e instale-o, sem administrador:

```powershell
./installer/build-msix.ps1 -CertificateThumbprint <impressão digital>
```

```powershell
Add-AppxPackage -Path publish\msix\CamMicIndicator_<versão>_x64.msix
```

## Publicar um release no GitHub

O workflow [`release.yml`](.github/workflows/release.yml) roda os testes, gera a versão portátil (zip com o executável único), o MSIX da Store e o `SHA256SUMS.txt`, cria a tag e **publica** o *release*:

1. Ajuste o `<Version>` do [`Directory.Build.props`](Directory.Build.props), escreva as notas em `docs/releases/v<versão>.md` e envie tudo para a `main`.
2. No GitHub, abra **Actions → Release → Run workflow**, na `main`.

A tag sai do `<Version>` (`1.0.0` → `v1.0.0`) e só é criada no fim, se tudo der certo. Se ela já existir, o workflow para logo no começo.

## Idiomas

A interface está em 27 idiomas: português (Brasil e Portugal), inglês, espanhol, alemão, árabe, chinês (simplificado e tradicional), coreano, dinamarquês, finlandês, francês, hebraico, holandês, húngaro, indonésio, italiano, japonês, norueguês, polonês, romeno, russo, sueco, tcheco, turco, ucraniano e vietnamita. Por padrão, o app usa o idioma do Windows (inglês, se não houver tradução); a escolha fica em **Configurações → Geral → Idioma**.

As traduções dos 24 idiomas acrescentados em 26/12/2026 foram feitas por IA e ainda não passaram por falantes nativos. Correções são bem-vindas: edite o `Strings.<idioma>.resx` em [`src/CamMicIndicator.App/Resources`](src/CamMicIndicator.App/Resources), mantendo as chaves e os marcadores `{0}`. Para acrescentar um idioma, veja a [ATV-35](docs/atividades/F3-35-internacionalizacao.md#como-acrescentar-um-idioma).

## Publicar na Microsoft Store

- [Passo a passo do envio e notas de certificação](docs/loja/certificacao.md)
- [Ficha da loja nos 27 idiomas do pacote](docs/loja/ficha.md)
- [Política de privacidade](docs/loja/politica-de-privacidade.md)

## Licença

Distribuído sob a [licença MIT](LICENSE). As licenças das bibliotecas distribuídas estão em [`installer/msix/THIRD-PARTY-NOTICES.txt`](installer/msix/THIRD-PARTY-NOTICES.txt) e vão na pasta `Licenses` do pacote.
