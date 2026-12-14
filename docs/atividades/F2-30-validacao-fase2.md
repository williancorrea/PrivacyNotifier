# ATV-30 — Integração e validação da Fase 2

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento (encerramento) |
| Prioridade | Alta |
| Estimativa | 1–2 dias |
| Requisitos | RF11–RF18, RNF01–RNF09 |
| Seções da análise | 11.1 (T12, T21–T28), 5.6.4, 10 |
| Depende de | ATV-19 a ATV-29 |

## Objetivo
Validar em conjunto todos os recursos da Fase 2, repetir a regressão do MVP e confirmar que os requisitos não funcionais continuam atendidos com a borda e as novas janelas.

## Escopo
**Dentro**
- Regressão completa T01–T20.
- Matriz da Fase 2: T12, T21–T28.
- Teste de longa duração (8 h) com a borda (automática, se disponível, ou manual) acionada algumas vezes.
- Revisão de textos (todos em `Strings.resx`) e acessibilidade básica.
- Atualização da tabela de compatibilidade de compartilhamento (apps × detecção) exibida no "Sobre".
- Relatório em `docs/testes/relatorio-fase2.md`.

**Fora**
- Recursos da Fase 3.

## Tarefas
- [ ] Executar as matrizes em Windows 11 e Windows 10 22H2.
- [ ] Medir CPU/RAM em repouso, com ícone visível e com borda visível.
- [ ] Verificar ausência de rede.
- [ ] Verificar que nenhum *hook* fica ativo sem necessidade (Process Explorer / `SetWinEventHook` liberado).
- [ ] Revisar e publicar o relatório.

## Fase de teste

### DEVE
- Passar em toda a matriz T01–T28 aplicável à versão do Windows.
- Manter CPU < 0,5% em repouso e RAM < ~50 MB com todos os recursos ligados (ou registrar o desvio e a justificativa).
- Deixar cliques e teclado passarem pela borda em todos os cenários.
- Esconder ícone e borda de capturas quando configurado.
- Instalar, atualizar e desinstalar de forma limpa.

### NÃO DEVE
- Apresentar regressão em nenhum critério de aceite do MVP (seção 13).
- Fazer conexões de rede.
- Deixar *hooks*, *handles* ou objetos COM vazando ao longo de 8 h.
- Abrir câmera, microfone ou iniciar captura de tela.

### Resultado esperado
Relatório `docs/testes/relatorio-fase2.md` aprovado, com a tabela de compatibilidade atualizada e a versão `v0.2.0` pronta para distribuição.

## Definição de pronto
- [ ] Relatório publicado e pendências registradas.
- [ ] Tag `v0.2.0` criada.
