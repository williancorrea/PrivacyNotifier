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
- [x] Implementar o serviço sobre `IRegistryReader`/escritor injetável (testes em `HKCU\Software\CamMicIndicatorTests`).
- [x] Interpretar `StartupApproved` com tolerância (formato não documentado; falha → considerar só a chave `Run`).
- [x] Chamar `Reconcile` no início do app.
- [x] Expor `GetEffectiveState() → Enabled | Disabled | DisabledByWindows`.
- [x] Ligar ao menu da bandeja (ATV-15).

## Notas técnicas
- Atenção ao `Reconcile` do esboço: se o usuário desativou pelo Windows, o app pode reescrever o valor `Run` (caminho novo), mas **não** deve mexer em `StartupApproved` — o Windows continuará respeitando a desativação.
- `Environment.ProcessPath` pode apontar para um caminho temporário em publicações *single-file* antigas; conferir no .NET 10 que aponta para o `.exe` real.

- Decisão (15/12/2026): com o estado `DisabledByWindows`, o item "Iniciar com o Windows" da bandeja aparece **desmarcado** e o clique abre `ms-settings:startupapps` (o app não pode reativar sozinho); a preferência do `settings.json` não muda.
- Quando o processo não é o próprio `.exe` do app (ex.: `dotnet CamMicIndicator.dll`) o `StartupService` lê o estado, mas nunca grava o valor `Run`.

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
- [x] S1–S8 encerrados (S2/S3 com reinício real). Decisão do usuário em 27/12/2026.
- [x] Testes unitários do `Reconcile` e do `IsDisabledByWindows`.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile o app. Abra o `regedit` em `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
- Os passos 3 a 5 reiniciam o PC: salve o seu trabalho antes.
- Abrir o app de qualquer pasta grava nela o valor `Run` (a preferência vem ligada): ao fim, volte a abrir o app da pasta que deve ficar registrada.
- O S7 (`StartupApproved` com formato inesperado) é coberto por teste automatizado.

### Sequência

> Os passos 3, 4 e o reinício do passo 5 foram adiados pelo usuário (15/12/2026), para uma ocasião em que possa reiniciar o PC (no máximo na ATV-18). O passo 3 (S2) foi aprovado num reinício real em 16/12/2026. O passo 6 não precisa de reinício: basta desativar o app no Gerenciador de Tarefas antes.

1. **S1 — Primeira execução** ✅: apague o valor `CamMicIndicator` em `Run`, se existir, e abra o app. Esperado: o valor é criado com o caminho entre aspas e `--autostart`.
2. **S5 e S8 — Mover para um caminho com espaços e acentos** ✅ (S5 primeiro com `C:\Temp\net10.0-windows10.0.19041.0`, S8 com `C:\Temp\Pasta de Teste ção\`): encerre o app, copie a pasta `bin\Debug\net10.0-windows10.0.19041.0` para `C:\Temp\Pasta de Teste ção\` e abra o executável de lá. Esperado: o valor em `Run` aponta para o novo caminho, entre aspas.
3. **S2 — Reiniciar com a opção ligada** ✅ (16/12/2026): reinicie o PC e faça logon. Esperado: o app abre só na bandeja, sem janela e sem toast.
4. **S3 — Uso já em andamento no logon** ☑️: configure o Teams para abrir no logon e entrar numa reunião (ou deixe o app Câmera aberto ao reiniciar, com "reabrir apps" ligado no Windows) e reinicie. Esperado: o uso é detectado logo na leitura inicial.
5. **S4 — Desativado pelo Windows** ☑️: no Gerenciador de Tarefas → **Aplicativos de inicialização**, desative o app e reinicie. Esperado: o app não abre, o estado é `DisabledByWindows` e o app não se reativa sozinho.
6. **S4b — Clique na bandeja com o app desativado pelo Windows** ✅: com o app ainda desativado no Gerenciador de Tarefas, abra-o manualmente e clique em **Iniciar com o Windows** na bandeja. Esperado: o item aparece desmarcado, o clique abre *Configurações → Apps → Inicialização* e nada muda no `regedit`.
7. **S6 e B4 (ATV-15) — Desligar e religar pela bandeja** ✅: reative o app nas *Configurações → Apps → Inicialização*, abra o menu da bandeja de novo (o item deve aparecer marcado) e desmarque **Iniciar com o Windows**; atualize o `regedit` (`F5`); depois marque de novo. Esperado: o valor some de `Run` e volta; o item acompanha.
8. **Limpeza**: apague a pasta `C:\Temp\Pasta de Teste ção\` e, se quiser, religue a opção.
