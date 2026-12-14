# Resultado — PoC de detecção de compartilhamento de tela (ATV-02)

> Atividade: [ATV-02](../atividades/F0-02-poc-deteccao-captura-tela.md) · Ferramenta: [`tools/PocDetection`](../../tools/PocDetection/README.md) (`--list-capabilities` e vigia das chaves `graphicsCapture*`)
> Status: **no-go — não há fonte automática, sem administrador, para detectar a captura de tela nesta build do Windows**

## Ambiente

| Item | Valor |
|---|---|
| Data do teste | 14/12/2026 |
| Windows | Windows 11 26H2, build 26300.10253 |
| Sessão | Usuário comum, **sem** administrador |
| Comandos usados | `PocDetection.exe --list-capabilities` e `PocDetection.exe --log docs/poc/poc-captura-tela.log` |

## Capacidades do `ConsentStore`

O `--list-capabilities` encontrou 70 capacidades (35 em HKCU e 35 em HKLM). As que interessam ao projeto:

| Hive | Capacidade | Entradas | Último uso gravado |
|---|---|---|---|
| HKCU | `graphicsCaptureProgrammatic` | 19 | 17/08/2026 17:22:15 |
| HKCU | `graphicsCaptureWithoutBorder` | 58 | 22/09/2026 15:55:14 |
| HKCU | `webcam` | 21 | 23/09/2026 09:00:44 |
| HKCU | `microphone` | 106 | 23/09/2026 09:00:35 |
| HKCU | `location` | 73 | 23/09/2026 09:28:48 |
| HKLM | `graphicsCaptureProgrammatic` / `graphicsCaptureWithoutBorder` | 0 | — |

As chaves de captura **existem** nesta build e registravam o compartilhamento de tela até setembro. Todas as capacidades pararam de ser atualizadas na mesma época (22–23/09/2026), junto com a câmera e o microfone ([ATV-01](resultado-deteccao.md)).

## Roteiro

| # | Ação | Detectado? | Chave | Observações |
|---|---|---|---|---|
| S1 | Google Meet (Chrome): compartilhar a tela inteira (~18:00) | ❌ | — | Nenhuma mudança no registro durante a vigia (17:53–18:03). Câmera e microfone do Meet também não apareceram |
| S2–S8 | Edge, Teams, Zoom, Discord, OBS, Ferramenta de Captura | Não executados | — | O `ConsentStore` está congelado para **todas** as capacidades, independentemente do app. Repetir com outros apps só reconfirmaria o S1 |
| S9 | Parar o compartilhamento | — | — | Sem entrada aberta, não há o que encerrar |
| S10 | Windows 10 22H2 | Não executado | — | Sem máquina com Windows 10 disponível |

O roteiro mínimo da atividade (Meet, Teams e Zoom) não foi cumprido. A decisão de concluir só com o S1 foi tomada com o usuário, porque a causa é do Windows e não depende do app.

## Outras fontes avaliadas (sem teste prático)

| Fonte | Funciona sem administrador? | Por que não serve |
|---|---|---|
| Banco SQLite do CapabilityAccessManager | ❌ | Só o SYSTEM lê, e o uso só é gravado quando termina ([ATV-01](resultado-deteccao.md)) |
| ETW (eventos do DWM e do Windows Graphics Capture) | ❌ | Sessão de rastreamento em tempo real exige administrador ou o grupo "Usuários de log de desempenho", que também exige administrador para entrar (RNF02) |
| API documentada para saber quem captura a tela | — | Não existe: o Windows Graphics Capture e a Desktop Duplication não informam outros processos sobre capturas em andamento |
| Heurísticas por janela (barras "Você está compartilhando") | ✅ | Frágil (quebra com atualizações e idioma do app). Já prevista como opcional na Fase 3 (ATV-32) |
| APIs internas não documentadas do Windows | ? | Frágeis; o próprio registro, que era a fonte usada pelo Windows, mudou sem aviso |

## Verificações da Fase de teste

### DEVE
- [x] Listar todas as capacidades existentes no `ConsentStore` da máquina de teste.
- [x] Indicar, para cada app testado, se a captura foi detectada e em qual chave (S1: não detectada).
- [ ] Indicar se a entrada é encerrada ao parar o compartilhamento. Não se aplica: nenhuma entrada foi aberta.
- [x] Registrar a build exata do Windows.

### NÃO DEVE
- [x] Iniciar captura de tela pela própria PoC (a PoC só lê o registro).
- [x] Escrever no registro (todas as chaves são abertas só para leitura).
- [ ] Concluir que "não funciona" sem testar ao menos Meet, Teams e Zoom. **Não cumprido** por decisão do usuário (ver Roteiro).

## Decisão

- [ ] **Go** — detecção automática pelo registro.
- [x] **No-go** (confirmado em 14/12/2026) — não há fonte automática sem administrador.

Com esse resultado, o usuário decidiu **remover do escopo** a detecção de compartilhamento de tela (RF15) e a borda (RF16–RF18). As atividades ATV-24 a ATV-28 e ATV-32 foram canceladas, e o `HotkeyService` da ATV-28 passou para a ATV-34. Ver a análise, seção 4.7.
