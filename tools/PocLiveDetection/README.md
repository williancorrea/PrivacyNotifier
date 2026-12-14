# PocLiveDetection

Prova de conceito descartável que mostra em tempo real quais processos estão usando a câmera e o microfone, **sem administrador**. Ela substitui a leitura do registro da [PocDetection](../PocDetection/README.md), que parou de funcionar nas builds recentes do Windows ([resultado](../../docs/poc/resultado-deteccao.md)).

- **Câmera:** Media Foundation `IMFSensorActivityMonitor`. O Windows envia um relatório a cada mudança; conta como uso só o processo com `streaming=True`.
- **Microfone:** WASAPI. A cada intervalo, lista as sessões de áudio ativas nos microfones ativos, sem os "Sons do sistema".

O programa **só consulta** o estado mantido pelo Windows. Ele nunca abre câmera nem microfone e não acessa a rede. As interfaces COM são geradas pelo [CsWin32](https://github.com/microsoft/CsWin32) a partir de `NativeMethods.txt`.

Resultado dos testes: [docs/poc/resultado-deteccao-tempo-real.md](../../docs/poc/resultado-deteccao-tempo-real.md).

## Compilar

```powershell
dotnet build tools/PocLiveDetection/PocLiveDetection.csproj
```

## Executar

```powershell
dotnet run --project tools/PocLiveDetection -- --log docs/poc/poc-live.log
```

Pressione `Ctrl+C` para sair.

| Opção | Descrição |
|---|---|
| `--poll <ms>` | Intervalo de leitura do microfone, de 50 a 5000 ms (padrão: 250) |
| `--log <arquivo>` | Grava também cada linha no arquivo |

## Saída

| Linha | Significado |
|---|---|
| `Camera report #N` | Relatório bruto da câmera, com cada processo, `streaming`, modo e atraso do relatório |
| `+ Camera` / `+ Microphone` | Um processo começou a usar o dispositivo |
| `- Camera` / `- Microphone` | Um processo parou de usar o dispositivo |
| `Active ...` | Resumo dos apps em uso após cada mudança |
