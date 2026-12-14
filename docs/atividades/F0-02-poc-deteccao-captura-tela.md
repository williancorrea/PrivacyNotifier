# ATV-02 — PoC: detecção de compartilhamento de tela pelo registro

| Campo | Valor |
|---|---|
| Fase | 0 — Prova de conceito |
| Prioridade | Média (define o alcance da borda automática) |
| Estimativa | 0,5–1 dia |
| Requisitos | RF15 |
| Seções da análise | 4.7, 10 (risco das chaves `graphicsCapture*`), 12 (Fase 0) |
| Depende de | ATV-01 (reaproveita o console) |
| Resultado | **No-go** — sem fonte automática sem administrador ([resultado](../poc/resultado-captura-tela.md)). Compartilhamento de tela e borda saíram do escopo em 14/12/2026 |

> ⚠️ **Atenção (resultado da ATV-01):** nesta build do Windows o `ConsentStore` parou de ser atualizado para câmera e microfone, e o banco protegido que o substituiu tem a capacidade `graphicsCaptureWithoutBorder`, gravada só quando o uso termina. É provável que as chaves de captura também estejam paradas. Se o roteiro confirmar, procurar outra fonte que funcione **sem administrador** e em tempo real; se não houver, registrar que a borda automática fica indisponível e só o modo manual vale (análise 4.7).

## Objetivo
Descobrir em quais versões do Windows as chaves `graphicsCaptureProgrammatic` e `graphicsCaptureWithoutBorder` existem e quais apps de reunião e captura aparecem nelas durante o compartilhamento de tela.

## Escopo
**Dentro**
- Estender a PoC da ATV-01 para listar **todas** as subchaves de `ConsentStore` (para descobrir nomes novos) e monitorar as de captura.
- Testar os principais apps de compartilhamento.
- Tabela de compatibilidade.

**Fora**
- Desenhar a borda.
- Heurísticas por janela (Fase 3).

## Tarefas
- [x] Adicionar à PoC o modo `--list-capabilities`, que imprime todas as subchaves de `ConsentStore` em HKCU e HKLM.
- [x] Monitorar `graphicsCaptureProgrammatic` e `graphicsCaptureWithoutBorder` com a mesma regra (`Stop == 0`).
- [x] Executar o roteiro abaixo (só o S1, por decisão do usuário: o `ConsentStore` está congelado para todas as capacidades).
- [x] Registrar a tabela de compatibilidade em `docs/poc/resultado-captura-tela.md`.
- [x] Anotar a build do Windows (`winver`) de cada teste.

## Fase de teste

### Roteiro
| # | Ação | Observar |
|---|---|---|
| S1 | Google Meet (Chrome) — compartilhar tela inteira | Aparece em alguma chave? Qual? |
| S2 | Google Meet (Edge) — compartilhar uma janela | Idem |
| S3 | Teams (novo) — compartilhar tela | Idem |
| S4 | Zoom — compartilhar tela | Idem |
| S5 | Discord — compartilhar tela | Idem |
| S6 | OBS — captura de monitor (Desktop Duplication) | Esperado: **não** aparece |
| S7 | OBS — captura de janela (WGC) | Idem |
| S8 | Ferramenta de Captura — gravar tela | Idem |
| S9 | Parar o compartilhamento | `Stop` preenchido |
| S10 | Repetir S1 no Windows 10 22H2 | Esperado: chaves inexistentes |

### DEVE
- Listar todas as capacidades existentes no `ConsentStore` da máquina de teste.
- Indicar, para cada app do roteiro, se a captura foi detectada e em qual chave.
- Indicar se a entrada é encerrada (`Stop` preenchido) ao parar o compartilhamento.
- Registrar a build exata do Windows.

### NÃO DEVE
- Iniciar nenhuma captura de tela pela própria PoC.
- Escrever no registro.
- Concluir que "não funciona" sem testar ao menos Meet, Teams e Zoom.

### Resultado esperado
Tabela "app × técnica × detectado? × chave × build do Windows" publicada em `docs/poc/resultado-captura-tela.md`, com a conclusão: quais apps terão borda automática e quais dependerão só do modo manual. Essa conclusão alimenta a ATV-24 e a tabela de limitações exibida ao usuário.

## Definição de pronto
- [ ] Roteiro S1–S10 executado (S10 se houver Windows 10 disponível). Só o S1 foi executado (ver o resultado).
- [x] Tabela de compatibilidade publicada.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

| # | Teste | Status |
|---|---|---|
| S1 | Google Meet (Chrome): compartilhar a tela inteira | ✅ Executado em 14/12/2026: não detectado (o `ConsentStore` está congelado) |
| S2–S9 | Edge, Teams, Zoom, Discord, OBS, Ferramenta de Captura e parar o compartilhamento | ➖ Dispensados por decisão do usuário: o resultado não depende do app |
| S10 | Windows 10 22H2 | ➖ Sem máquina com Windows 10 |

### Sequência
Nenhum teste pendente: a atividade foi concluída com no-go e o compartilhamento de tela saiu do escopo.
