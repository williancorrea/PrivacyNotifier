# Relatório de validação do MVP (ATV-18)

Status: ⏳ em execução. Preencha cada linha com **OK / Falhou / N.A.** e a evidência (trecho do `debug.log`, captura, medição).

## Ambiente

| Item | Valor |
|---|---|
| Windows | Windows 11 Pro 10.0.26300 (máquina de desenvolvimento) |
| Windows 10 22H2 (T14) | ⏳ |
| Executável | `publish\win-x64\CamMicIndicator.exe` (self-contained, arquivo único, sem compressão, ~151 MB) |
| Como gerar | `dotnet publish src/CamMicIndicator.App/CamMicIndicator.App.csproj -p:PublishProfile=win-x64` |
| Log | aberto com `--debug-log` → `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log` |

## Publicação

- Decisão (15/12/2026): **self-contained**, arquivo único `win-x64`. O destino final é a Microsoft Store, e o pacote MSIX não tem o runtime do .NET 10 como dependência instalável, então o app leva o runtime de qualquer jeito. O formato da Store (MSIX ou instalador EXE) fica para a ATV-29.
- Compressão do arquivo único desligada: reduzia o arquivo de 151 para 69 MB, mas dobrava a memória privada (~72 → ~137 MB), porque o pacote é descompactado na memória.

## Medições rápidas do agente (15/12/2026)

Executável publicado, aberto sem uso de câmera ou microfone, lido 8 s depois de abrir:

| Build | Working set | Private bytes | Threads | Handles |
|---|---|---|---|---|
| Debug (framework-dependent) | 105 MB | 71 MB | — | — |
| Publicado com compressão | 215 MB | 136 MB | — | — |
| Publicado sem compressão (escolhido) | 108 MB | 73 MB | 22 | 774 |

> Os ~73 MB privados logo depois de abrir já passam da meta de ~50 MB da seção 13. A medição que vale é a do T13 (Process Explorer, em repouso e ao longo de 8 h); se continuar acima, vira uma atividade de otimização antes da Fase 2.

## Matriz (seção 11.1)

| # | Cenário | Resultado | Evidência |
|---|---|---|---|
| T01 | App Câmera do Windows → ícone vermelho e toast | ⏳ | |
| T02 | Gravador de Som → ícone laranja | ⏳ | |
| T03 | Teams/Zoom com câmera e microfone → ícone dos dois; tooltip lista o app | ⏳ | |
| T04 | Meet no Chrome / Edge → um único item por navegador | ⏳ | |
| T05 | Discord só com áudio → só microfone | ⏳ | |
| T06 | OBS com a webcam → câmera em uso pelo OBS | ⏳ | |
| T07 | App encerrado à força → ícone some em até ~5 s | ⏳ | |
| T08 | Dois apps no microfone; fechar um → continua, lista atualizada | ⏳ | |
| T09 | Indicador aberto com a câmera já em uso → detecta na inicialização | ⏳ | |
| T10 | Segundo monitor (DPI diferente) e reinício → mesma posição e tamanho | ⏳ | |
| T11 | *Borderless fullscreen* → ícone visível | ⏳ | |
| T12 | Ocultar da captura | N.A. (Fase 2, ATV-23) | |
| T13 | 8 h → CPU < 0,5%, sem vazamento | ⏳ | |
| T14 | Windows 10 22H2 e Windows 11 | ⏳ | |
| T15 | "Iniciar com o Windows" e reinício → só bandeja, sem janela nem toast | ✅ | Reinício real em 16/12/2026: app abriu com o Windows, sem janela nem toast (também aprova o S2 da ATV-16) |
| T16 | Chamada que abre no logon → uso detectado na leitura inicial | ⏳ | |
| T17 | Desativado no Gerenciador de Tarefas → "Desativado pelo Windows"; não reativa | ⏳ | |
| T18 | Pasta movida, app aberto à mão → `Run` atualizado | ⏳ | |
| T19 | Opção desligada pela bandeja → valor removido de `Run` | ⏳ | |
| T20 | Desinstalação | N.A. até o instalador (ATV-29) | |

### Adiados de outras atividades

| # | Cenário | Resultado | Evidência |
|---|---|---|---|
| N1 (ATV-17) | Toast "Câmera em uso: Câmera do Windows"; clique abre a privacidade da câmera | ⏳ | |
| N4 (ATV-17) | Toast "Câmera liberada" com `notifyOnStop` | ⏳ | |
| N6 (ATV-17) | Não perturbe: toast só na central | ⏳ | |
| B3 (ATV-15) | Pausa: nenhum toast; marca de pausa junto do círculo | ⏳ | |
| S2–S4 (ATV-16) | Testes de inicialização com reinício (cobertos por T15–T18) | ⏳ | S2 ✅ em 16/12/2026 (junto com o T15); S3 e S4 pendentes |
| W5 (ATV-06) | Microfone USB conectado/desconectado durante o uso | ⏳ | |
| — | Atraso de ~4 s na 1ª gravação do Gravador com o G435 (comparar com microfone com fio e com o indicador do Windows) | ⏳ | |

## Sem rede (RNF03)

| Verificação | Resultado | Evidência |
|---|---|---|
| Nenhuma API de rede nos assemblies (`Security/NoNetworkAccessTests`, automatizado) | OK | 982 testes aprovados na ATV-17 |
| `resmon` → Rede filtrado no app durante os blocos | ⏳ | |

## Critérios de aceite (seção 13)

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

## Bugs e pendências encontrados

| Item | Encaminhamento |
|---|---|
| Memória privada ~73 MB logo depois de abrir (meta ~50 MB) | Confirmar no T13; se mantiver, atividade de otimização |
