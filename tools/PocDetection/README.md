# PocDetection — ATV-01 e ATV-02

Prova de conceito descartável da [ATV-01](../../docs/atividades/F0-01-poc-deteccao-camera-microfone.md): lê `CapabilityAccessManager\ConsentStore\webcam` e `...\microphone` (HKCU e HKLM) e mostra em tempo real quais apps começam e param de usar a câmera e o microfone.

Na [ATV-02](../../docs/atividades/F0-02-poc-deteccao-captura-tela.md), passou a vigiar também as chaves de captura de tela (`graphicsCaptureProgrammatic` e `graphicsCaptureWithoutBorder`) e ganhou a opção `--list-capabilities`.

> Nesta build do Windows o `ConsentStore` parou de ser atualizado: os resultados estão em [`resultado-deteccao.md`](../../docs/poc/resultado-deteccao.md) e [`resultado-captura-tela.md`](../../docs/poc/resultado-captura-tela.md).

O programa **só lê** o registro. Ele nunca abre câmera nem microfone e não acessa a rede.

## Compilar

```powershell
dotnet build tools/PocDetection/PocDetection.csproj
```

## Testes

```powershell
dotnet test tools/PocDetection.Tests/PocDetection.Tests.csproj
```

Os testes de registro usam chaves temporárias em `HKCU\Software\CamMicIndicatorTests\PocDetection` e as apagam ao final. Eles nunca tocam no `ConsentStore` real.

## Executar

```powershell
dotnet run --project tools/PocDetection -- --log docs/poc/poc-deteccao.log
```

| Opção | Efeito |
|---|---|
| `--once` | Lê uma vez, mostra os usos ativos e sai (útil para o cenário P8) |
| `--list-capabilities` | Lista todas as capacidades do `ConsentStore` (HKCU e HKLM), com o número de entradas, as ativas e o último uso gravado, e sai |
| `--poll <s>` | Intervalo do polling de segurança, em segundos (padrão 2) |
| `--log <arquivo>` | Grava também as linhas num arquivo (os `.log` são ignorados pelo Git) |
| `--help` | Ajuda |

`Ctrl+C` encerra.

## Como ler a saída

```
14:32:05.180 Change detected by notification on HKCU\webcam, read in 3 ms
14:32:05.181   + Camera     chrome.exe [HKCU, Win32: C:\Program Files\Google\Chrome\Application\chrome.exe] start=14:32:05.112 latency=68 ms
14:32:05.181   Active Camera: chrome.exe
14:32:05.181   Active Microphone: none
```

| Símbolo | Significado |
|---|---|
| `+` | O app começou a usar o dispositivo |
| `-` | O app parou de usar |
| `~` | Parou e voltou a usar entre duas leituras |
| `!` | Usou e parou entre duas leituras (uso muito curto) |
| `x` | A entrada sumiu do registro (histórico apagado) |

- **latency**: tempo entre o horário que o Windows gravou no registro e o momento em que a PoC percebeu a mudança. É o número que vai na tabela do resultado.
- **Change detected by notification**: o `RegNotifyChangeKeyValue` funcionou.
- **Change detected by POLL** (em vermelho): a mudança só foi vista pelo polling, o que indica uma notificação perdida. Anote quando acontecer.
- Num app encerrado à força (cenário P7), se a câmera continuar como `Active`, a entrada ficou "presa".

Os resultados vão em [`docs/poc/resultado-deteccao.md`](../../docs/poc/resultado-deteccao.md).
