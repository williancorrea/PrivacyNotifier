# ATV-18 — Integração e validação do MVP

| Campo | Valor |
|---|---|
| Fase | 1 — MVP (encerramento) |
| Prioridade | Alta |
| Estimativa | 1–2 dias |
| Requisitos | Todos os RF/RNF de prioridade Alta |
| Seções da análise | 7.4, 11, 13 |
| Depende de | ATV-03 a ATV-17 |

## Objetivo
Montar o fluxo completo (7.4), executar a matriz de testes da seção 11.1 aplicável ao MVP, medir desempenho e marcar os critérios de aceite da seção 13.

## Escopo
**Dentro**
- Composição final em `App.xaml.cs` (ordem: instância única → configurações → `Reconcile` da inicialização → provedores → agregador → UI → leitura inicial).
- Tratamento global de exceções (`DispatcherUnhandledException`, `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`): registrar e manter o app vivo quando possível.
- Execução da matriz T01–T20 (exceto T12, que é da Fase 2).
- Teste de longa duração T13 (8 h).
- Publicação `dotnet publish -r win-x64 -p:PublishSingleFile=true` (decidir *framework-dependent* × *self-contained* e registrar a decisão).
- Relatório em `docs/testes/relatorio-mvp.md`.

**Fora**
- Instalador (ATV-29).

## Tarefas
- [ ] Composição e ordem de inicialização.
- [ ] Tratadores globais de exceção.
- [ ] Rodar a matriz em Windows 11 (e Windows 10 22H2, se disponível — T14).
- [ ] Medir CPU/RAM em repouso e com uso ativo (Process Explorer / `dotnet-counters`).
- [ ] Verificar que não há conexões de rede (Resource Monitor / `netstat -b`).
- [ ] Registrar bugs encontrados como novas atividades ou correções.

## Fase de teste

### Matriz (seção 11.1)
T01–T11, T13–T20, conforme a análise. Os resultados vão para o relatório com "OK / Falhou / N.A." e evidência.

### DEVE (critérios de aceite da seção 13)
- Mostrar o ícone em menos de 1 s ao abrir qualquer app que use a câmera.
- Mostrar o ícone em menos de 1 s ao abrir qualquer app que use o microfone.
- Indicar corretamente câmera, microfone ou os dois.
- Ficar por cima das janelas normais sem roubar o foco.
- Ser arrastável e manter a posição após reiniciar.
- Mostrar no tooltip o nome dos apps em uso.
- Sumir quando todo uso terminar, inclusive com o app encerrado à força.
- Rodar sem administrador, sem rede, com CPU < 0,5% em repouso e RAM < ~50 MB.
- Com "Iniciar com o Windows" ligado (padrão), abrir em silêncio a cada logon e detectar usos já em andamento.
- Refletir imediatamente no registro as mudanças de inicialização feitas pela bandeja e respeitar a desativação feita pelo Windows.

### NÃO DEVE
- Abrir câmera ou microfone em nenhum momento (o app não pode aparecer na lista de "Atividade recente" do Windows).
- Escrever em `ConsentStore` ou em `StartupApproved`.
- Fazer conexões de rede.
- Crescer em memória ao longo das 8 h (vazamento).
- Travar ou fechar sozinho durante a matriz.

### Resultado esperado
Relatório `docs/testes/relatorio-mvp.md` com todos os critérios de aceite marcados, medições de CPU/RAM anexadas e o executável publicado pronto para uso interno. Pendências viram atividades novas antes de iniciar a Fase 2.

## Definição de pronto
- [ ] Todos os itens da seção 13 marcados.
- [ ] Relatório publicado.
- [ ] Tag `v0.1.0-mvp` criada.
