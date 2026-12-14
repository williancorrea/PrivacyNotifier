# ATV-01 — PoC: detecção de câmera e microfone pelo registro

| Campo | Valor |
|---|---|
| Fase | 0 — Prova de conceito |
| Prioridade | Alta (bloqueia todo o projeto) |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02, RF03, RNF02, RNF05 |
| Seções da análise | 4.3 (antiga 4.1), 12 (Fase 0) |
| Depende de | — |
| Resultado | **No-go** — o registro parou de ser atualizado ([resultado](../poc/resultado-deteccao.md)). Fontes substitutas validadas em `tools/PocLiveDetection` ([resultado](../poc/resultado-deteccao-tempo-real.md)) |

## Objetivo
Provar, com um app de console descartável, que as chaves do `CapabilityAccessManager\ConsentStore` informam em tempo real **quem** está usando a câmera e o microfone, e medir a latência entre o início do uso e a mudança no registro.

## Escopo
**Dentro**
- Console .NET 10 (`tools/PocDetection`) que lê `webcam` e `microphone` em HKCU e HKLM.
- Monitoramento com `RegNotifyChangeKeyValue` (subárvore) + polling de 2 s.
- Impressão de cada mudança: hora, dispositivo, app, `LastUsedTimeStart`, `LastUsedTimeStop`.
- Planilha/tabela de resultados por app testado.

**Fora**
- Interface gráfica, configurações, toasts.
- Validação de processo "preso" (só registrar se acontece).

## Tarefas
- [ ] Criar o projeto de console em `tools/PocDetection`.
- [ ] Implementar a leitura conforme o pseudocódigo da seção 4.6 (apps empacotados + `NonPackaged`).
- [ ] Implementar o loop de `RegNotifyChangeKeyValue` com `REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_CHANGE_NAME`.
- [ ] Imprimir o *diff* entre leituras ("+ Câmera: chrome.exe", "- Microfone: Teams").
- [ ] Medir o tempo entre o evento do registro e a impressão (log com milissegundos).
- [ ] Rodar o roteiro de testes abaixo e registrar o resultado em `docs/poc/resultado-deteccao.md`.
- [ ] Anotar diferenças entre Windows 10 22H2 e Windows 11 (se houver máquina/VM disponível).

## Notas técnicas
- `LastUsedTimeStart`/`LastUsedTimeStop` são `QWORD` (FILETIME UTC). Usar `Convert.ToInt64`, pois o .NET devolve `long`.
- Em `NonPackaged`, o nome da subchave é o caminho com `\` trocado por `#`.
- Registrar se aparecem entradas de serviços em HKLM (ex.: `svchost`) e como elas se comportam.

## Fase de teste

### Roteiro
| # | Ação | Observar |
|---|---|---|
| P1 | Abrir o app Câmera do Windows | Entrada empacotada com `Stop = 0` |
| P2 | Gravar no Gravador de Voz | Entrada em `microphone` |
| P3 | Google Meet no Chrome e no Edge | Entrada `NonPackaged` com o caminho do navegador |
| P4 | Teams / Zoom com câmera e microfone | Entradas nas duas chaves |
| P5 | Discord só com áudio | Só `microphone` |
| P6 | OBS capturando a webcam | Entrada do OBS em `webcam` |
| P7 | Matar o app (Gerenciador de Tarefas) durante o uso | `Stop` continua 0? (entrada presa) |
| P8 | Iniciar a PoC com a câmera já em uso | Detectado na primeira leitura |

### DEVE
- Detectar o início de uso de câmera e microfone em todos os apps do roteiro que passam pelo sistema de privacidade.
- Mostrar o caminho do executável (Win32) ou o nome do pacote (Store).
- Reagir à mudança do registro em menos de 1 s (medido no log).
- Rodar como usuário comum, sem elevação.
- Detectar uso já em andamento na primeira leitura (P8).

### NÃO DEVE
- Abrir câmera ou microfone em nenhum momento (não pode aparecer como "usuário" na tela de privacidade do Windows).
- Escrever em nenhuma chave do registro.
- Consumir CPU de forma contínua (sem *busy loop*; o processo deve ficar parado esperando o evento).
- Fazer qualquer conexão de rede.

### Resultado esperado
Documento `docs/poc/resultado-deteccao.md` com uma tabela "app × detectou câmera × detectou microfone × latência × observações", confirmando (ou refutando) a Opção A como fonte principal. Decisão registrada: **seguir com a Opção A** ou **rever a arquitetura**. O comportamento de entradas presas (P7) fica documentado para orientar a ATV-07.

## Definição de pronto
- [ ] Roteiro P1–P8 executado e documentado.
- [ ] Decisão "go / no-go" registrada no resultado.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

| # | Teste | Status |
|---|---|---|
| P1 | App Câmera do Windows | ❌ Executado em 14/12/2026: o registro não foi atualizado |
| P2–P8 | Demais apps, app encerrado à força e uso já em andamento | ➖ Dispensados: o P1 deu no-go (o registro parou de ser atualizado) |

### Sequência
Nenhum teste pendente. As fontes que substituíram o registro foram testadas com `tools/PocLiveDetection` (testes T1–T4 em [resultado-deteccao-tempo-real.md](../poc/resultado-deteccao-tempo-real.md)).
