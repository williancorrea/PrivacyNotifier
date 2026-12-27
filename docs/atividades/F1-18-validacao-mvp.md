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
  - **Decisão (15/12/2026): self-contained**, arquivo único, sem compressão, pelo perfil `src/CamMicIndicator.App/Properties/PublishProfiles/win-x64.pubxml` (saída em `publish\win-x64\`). O destino final é a Microsoft Store, e o MSIX não tem o runtime do .NET 10 como dependência instalável. A compressão foi desligada porque dobrava a memória privada (~72 → ~137 MB). O formato da Store fica para a ATV-29.
- Relatório em `docs/testes/relatorio-mvp.md`.

**Fora**
- Instalador (ATV-29).

## Tarefas
- [x] Composição e ordem de inicialização.
- [x] Tratadores globais de exceção (`UnhandledExceptionPolicy`: registra; na thread da UI mantém o app vivo, salvo mais de 5 exceções em 1 min).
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

## Testes manuais

> **Adiados para o fim do projeto** (pedido do usuário, 15/12/2026), junto com os testes manuais de todas as outras atividades; não bloqueiam a Etapa 2 nem o commit desta atividade. Os critérios da seção 13, o relatório e a tag `v0.1.0-mvp` ficam para essa rodada final.
>
> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Gere o executável publicado e use-o em todos os testes: `dotnet publish src/CamMicIndicator.App/CamMicIndicator.App.csproj -p:PublishProfile=win-x64` → `publish\win-x64\CamMicIndicator.exe`. Feche qualquer outra cópia do app antes.
- Abra o app com `--debug-log` para ter evidência de cada cenário; anote os resultados em `docs/testes/relatorio-mvp.md`, com "OK / Falhou / N.A." e evidência.
- Os cenários são os da matriz da seção 11.1 da análise.
- Os toasts vêm desligados por padrão (ATV-17): com o app fechado, ponha `"notifyOnStart": true` em `%APPDATA%\CamMicIndicator\settings.json` antes do bloco 1.

### Sequência
1. **Detecção (T01–T09)** ☑️
   1. T01: abra o app Câmera → ícone vermelho e toast "Câmera em uso: Câmera".
   2. T02: grave no Gravador de Som → ícone laranja.
   3. T03: chamada no Teams ou Zoom com câmera e microfone → ícone dos dois; tooltip lista o app.
   4. T04: pré-visualização do Meet no Chrome e depois no Edge → um único item por navegador.
   5. T05: Discord só com áudio → só microfone.
   6. T06: OBS com a webcam como fonte → câmera em uso pelo OBS.
   7. T07: durante um uso, encerre o app pelo Gerenciador de Tarefas → ícone some em até ~5 s.
   8. T08: dois apps no microfone; feche um → continua em uso, com a lista atualizada.
   9. T09: abra a Câmera, depois abra o indicador → detecta na inicialização.
2. **Ícone (T10 e T11)** ☑️
   1. T10: arraste o ícone para o segundo monitor (DPI diferente) e reinicie o app → mesma posição, tamanho certo.
   2. T11: vídeo ou jogo em *borderless fullscreen* → ícone visível.
3. **Inicialização com o Windows (T15–T20)** ☑️ (reinicia o PC)
   1. T15 ✅ (16/12/2026): ligue "Iniciar com o Windows" e reinicie → app só na bandeja, sem janela nem toast.
   2. T16: reinicie com uma chamada que abre sozinha no logon → uso detectado na leitura inicial.
   3. T17: desative no Gerenciador de Tarefas → Inicialização → Configurações mostram "Desativado pelo Windows"; o app não reativa sozinho.
   4. T18: mova a pasta do app e abra-o à mão → valor de `Run` atualizado.
   5. T19: desligue a opção pela bandeja → valor removido de `Run`.
   6. T20: só depois do instalador (ATV-29); até lá ➖.
4. **Toasts (adiados da ATV-17)** ☑️
   1. N1: abra o app Câmera → toast "Câmera em uso: Câmera do Windows"; o clique abre a página de privacidade da câmera.
   2. N4: com `"notifyOnStop": true` (app fechado ao editar), espere 15 s depois do uso anterior, abra e feche a Câmera → toast "Câmera liberada: Câmera do Windows". Volte para `false`.
   3. N6: com **Não perturbe** ligado, abra a Câmera → nenhum toast na tela, só na central. Desligue ao final.
   4. B3 (ATV-15): ligue **Pausar notificações** na bandeja e use o microfone → nenhum toast; a marca de pausa fica junto do círculo do ícone flutuante. Desligue ao final.
5. **Versões do Windows (T14)** ☑️: repita os blocos 1 e 2 no Windows 10 22H2, se houver máquina ou VM; senão ➖.
6. **Longa duração (T13)** ☑️ (deixe por último)
   1. No Process Explorer, anote CPU, *Handles* e *Private Bytes* do app.
   2. Use o PC normalmente por 8 h, com alguns usos de câmera e microfone.
   3. Esperado: CPU média < 0,5%, RAM < ~50 MB e sem crescimento contínuo de memória ou *handles*.
7. **Sem rede** (inclui o N8 da ATV-17): durante os blocos acima, mantenha o `resmon` → **Rede** filtrado no app → nenhuma conexão.
