# ATV-30 — Integração e validação da Fase 2

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento (encerramento) |
| Prioridade | Alta |
| Estimativa | 1–2 dias |
| Requisitos | RF11–RF14, RNF01–RNF09 |
| Seções da análise | 11.1 (T12, T21–T23), 10 |
| Depende de | ATV-19, ATV-20, ATV-21, ATV-23, ATV-29 |

## Objetivo
Validar em conjunto todos os recursos da Fase 2, repetir a regressão do MVP e confirmar que os requisitos não funcionais continuam atendidos com as novas janelas.

## Escopo
**Dentro**
- Regressão completa T01–T20.
- Matriz da Fase 2: T12, T21–T23.
- Teste de longa duração (8 h) com câmera e microfone sendo usados algumas vezes.
- Revisão de textos (todos em `Strings.resx`) e acessibilidade básica.
- Relatório em `docs/testes/relatorio-fase2.md`.

**Fora**
- Recursos da Fase 3.

## Tarefas
- [ ] Executar as matrizes em Windows 11 e Windows 10 22H2.
- [ ] Medir CPU/RAM em repouso e com o ícone visível.
- [ ] Verificar ausência de rede.
- [x] Verificar que nenhum *hook* fica ativo sem necessidade (Process Explorer / `SetWinEventHook` liberado). O código não usa nenhum *hook* (a ATV-28 foi cancelada).
- [x] Revisar textos (`Strings.resx`) e acessibilidade básica (17/12/2026): um texto ajustado; ícone flutuante com a tooltip no `HelpText`; painel de apps navegável por Tab, com nome por app e menu por Shift+F10.
- [ ] Revisar e publicar o relatório (modelo em [`docs/testes/relatorio-fase2.md`](../testes/relatorio-fase2.md), preenchido na rodada final).

## Fase de teste

### DEVE
- Passar em toda a matriz T01–T23 aplicável à versão do Windows.
- Manter CPU < 0,5% em repouso e RAM < ~50 MB com todos os recursos ligados (ou registrar o desvio e a justificativa).
- Esconder o ícone de capturas quando configurado.
- Instalar, atualizar e desinstalar de forma limpa.

### NÃO DEVE
- Apresentar regressão em nenhum critério de aceite do MVP (seção 13).
- Fazer conexões de rede.
- Deixar *hooks*, *handles* ou objetos COM vazando ao longo de 8 h.
- Abrir câmera, microfone ou iniciar captura de tela.

### Resultado esperado
Relatório `docs/testes/relatorio-fase2.md` aprovado e a versão `v1.0.0` pronta para distribuição.

## Definição de pronto
- [ ] Relatório publicado e pendências registradas.
- [ ] Tag `v1.0.0` criada.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Use o instalador da ATV-29 em Windows 11 e, se houver, em Windows 10 22H2 (VM). Anote os resultados em `docs/testes/relatorio-fase2.md`.

### Sequência
1. **Regressão do MVP (T01–T20)** ☑️: repita a sequência de testes manuais da [ATV-18](F1-18-validacao-mvp.md), agora com o app instalado.
2. **Matriz da Fase 2** ☑️
   1. T12: ligue **Ocultar da captura** e compartilhe a tela numa chamada → o ícone não aparece para quem assiste.
   2. T21: silencie o microfone dentro do Meet → continua "microfone em uso".
   3. T22: Discord aberto, sem chamada, por 6 min → nenhum uso.
   4. T23: ligue uma chamada no Meet → o ícone acende uma vez, sem piscar.
3. **Testes manuais das atividades da Fase 2** ☑️: confira que as seções de testes manuais das ATV-19, 20, 21, 23 e 29 estão todas ✅ ou ➖.
4. **Desempenho** ☑️: no Process Explorer, meça CPU e RAM em repouso e com o ícone visível, com todos os recursos ligados. Esperado: CPU < 0,5% e RAM < ~50 MB.
5. **Longa duração (8 h)** ☑️ (deixe por último): use o PC normalmente com alguns usos de câmera e microfone. Esperado: sem crescimento de memória, *handles* ou objetos GDI.
6. **Sem rede** ☑️: mantenha o `resmon` → **Rede** filtrado no app durante os passos acima. Esperado: nenhuma conexão.
7. **Teclado e leitor de tela** ☑️: com o Narrador ligado, passe o mouse no ícone flutuante → ele lê os apps em uso; abra o painel, use Tab → cada app recebe foco (contorno) e é lido; Shift+F10 → abre "Não notificar para este app".
