# ATV-16 — `StartupService` e inicialização silenciosa (`--autostart`)

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF10, RNF02, RNF08 |
| Seções da análise | 8.2 (inteira), 11.1 (T15–T20) |
| Depende de | ATV-03, ATV-10 |

## Objetivo
Garantir que o indicador esteja rodando desde o logon, usando a chave `Run` do HKCU, respeitando a desativação feita pelo usuário no Windows e corrigindo o caminho do executável quando ele muda.

## Escopo
**Dentro**
- `StartupService` conforme o esboço 8.2.7: `IsRegistered`, `IsDisabledByWindows`, `Enable`, `Disable`, `Reconcile`.
- Valor `CamMicIndicator` = `"<caminho>" --autostart` (com aspas).
- Leitura (nunca escrita) de `Explorer\StartupApproved\Run` (primeiro byte `03` = desativado).
- `Reconcile` a cada inicialização, usando a preferência salva.
- Comportamento `--autostart`: sem janela, sem toast de "iniciado", leitura inicial imediata (8.2.3).
- Primeira execução: preferência padrão **ligada** (registrar a chave).
- Interface `IStartupService` para permitir trocar por `StartupTask` (MSIX) no futuro.

**Fora**
- Instalador e desinstalador (ATV-29), além do aviso visual na janela de Configurações (ATV-19).

## Tarefas
- [ ] Implementar o serviço sobre `IRegistryReader`/escritor injetável (testes em `HKCU\Software\CamMicIndicatorTests`).
- [ ] Interpretar `StartupApproved` com tolerância (formato não documentado; falha → considerar só a chave `Run`).
- [ ] Chamar `Reconcile` no início do app.
- [ ] Expor `GetEffectiveState() → Enabled | Disabled | DisabledByWindows`.
- [ ] Ligar ao menu da bandeja (ATV-15).

## Notas técnicas
- Atenção ao `Reconcile` do esboço: se o usuário desativou pelo Windows, o app pode reescrever o valor `Run` (caminho novo), mas **não** deve mexer em `StartupApproved` — o Windows continuará respeitando a desativação.
- `Environment.ProcessPath` pode apontar para um caminho temporário em publicações *single-file* antigas; conferir no .NET 10 que aponta para o `.exe` real.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| S1 | Primeira execução | Valor criado na chave `Run`, com aspas e `--autostart` |
| S2 | Reiniciar o PC com a opção ligada | App abre só na bandeja, sem janela nem toast (T15) |
| S3 | Reiniciar com o Teams abrindo câmera no logon | Uso detectado na leitura inicial (T16) |
| S4 | Desativar no Gerenciador de Tarefas → Inicialização | Estado `DisabledByWindows`; app não reativa sozinho (T17) |
| S5 | Mover a pasta do app e abri-lo manualmente | Valor `Run` atualizado para o novo caminho (T18) |
| S6 | Desligar pela bandeja | Valor removido; estado desligado (T19) |
| S7 | Valor `StartupApproved` com formato inesperado | Considera só a chave `Run`, sem erro |
| S8 | Caminho com espaços e acentos | Valor gravado corretamente entre aspas |

### DEVE
- Ler sempre o estado real do registro, não só a preferência do JSON.
- Corrigir o caminho quando o executável mudar de lugar.
- Iniciar em silêncio com `--autostart`.
- Funcionar sem administrador (só HKCU).

### NÃO DEVE
- Escrever em `StartupApproved\Run` em nenhuma hipótese.
- Reativar a inicialização que o usuário desativou pelo Windows.
- Escrever em HKLM.
- Mostrar janela ou toast quando aberto pelo Windows.

### Resultado esperado
O app passa a abrir em silêncio em todo logon (padrão ligado), o usuário controla a opção pela bandeja, e a escolha feita no Windows é sempre respeitada.

## Definição de pronto
- [ ] S1–S8 aprovados (S2/S3 com reinício real).
- [ ] Testes unitários do `Reconcile` e do `IsDisabledByWindows`.
