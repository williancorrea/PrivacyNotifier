# ATV-29 — Instalador (Inno Setup) e assinatura de código

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Alta (para distribuição) |
| Estimativa | 1,5–2 dias |
| Requisitos | RF10, RNF02, RNF03 |
| Seções da análise | 6.1 (publicação, instalador), 8.2.2, 8.2.5, 8.2.6, 9, 10 (antivírus/SmartScreen), 11.1 (T20) |
| Depende de | ATV-16, ATV-18 |

## Objetivo
Distribuir o app com um instalador por usuário, sem administrador, com a opção "Iniciar junto com o Windows", desinstalação limpa e executáveis assinados.

## Escopo
**Dentro**
- Script Inno Setup (`installer/CamMicIndicator.iss`):
  - `PrivilegesRequired=lowest`, instalação em `{localappdata}\Programs\CamMicIndicator`.
  - Atalho no Menu Iniciar (necessário também para o AUMID dos toasts).
  - Caixa **"Iniciar junto com o Windows"**, marcada por padrão → grava a chave `Run` com `--autostart` (ou chama o executável com `--enable-startup`, para manter uma só implementação).
  - "Abrir o CamMic Indicator ao concluir".
  - Fechar a instância em execução antes de atualizar (mutex `AppMutex`).
- Desinstalador:
  - Remover o valor da chave `Run` e da `StartupApproved\Run`, se existir (8.2.5).
  - Remover o registro de notificações (`--uninstall-cleanup` → `ToastNotificationManagerCompat.Uninstall()`).
  - Perguntar se remove as configurações em `%APPDATA%\CamMicIndicator`.
- Assinatura Authenticode do `.exe` e do instalador (`signtool` com *timestamp*).
- Pipeline de *release* que publica, assina e gera o instalador.

**Fora**
- Distribuição MSIX (futuro; exigiria `StartupTask`, ver 8.2.1).

## Tarefas
- [x] Decidir *framework-dependent* × *self-contained*: **self-contained** (ATV-18, 15/12/2026), por causa da Microsoft Store.
- [ ] Decidir o caminho da Microsoft Store: MSIX (assinatura gratuita pela Store; exige trocar a chave `Run` pelo `StartupTask` e rever toasts e escrita em HKCU/`%APPDATA%`, que são virtualizados) × instalador EXE/MSI (mantém o desenho atual; exige certificado de assinatura pago). Registrar a decisão.
- [ ] Escrever o script Inno Setup.
- [ ] Argumentos de linha de comando de suporte (`--enable-startup`, `--disable-startup`, `--uninstall-cleanup`).
- [ ] Obter certificado de assinatura (ou documentar o uso temporário sem assinatura e o impacto no SmartScreen).
- [ ] Workflow de *release*.
- [ ] Enviar o binário para análise de falso positivo nos principais antivírus, se houver alerta.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| Q1 | Instalar como usuário comum | Sem UAC; instalado em `%LOCALAPPDATA%\Programs` |
| Q2 | Instalar com a caixa marcada e reiniciar | App abre em silêncio (T15) |
| Q3 | Instalar com a caixa desmarcada | Nenhum valor na chave `Run` |
| Q4 | Atualizar com o app rodando | Instância fechada, atualização concluída, app reaberto |
| Q5 | Desinstalar | Nenhuma entrada em `Run`/`StartupApproved` (T20); toasts removidos |
| Q6 | Desinstalar escolhendo manter configurações | `settings.json` preservado |
| Q7 | Verificar assinatura (`signtool verify /pa`, propriedades do arquivo) | Assinatura válida com *timestamp* |
| Q8 | Baixar e executar o instalador num Windows limpo | Sem bloqueio do SmartScreen (com certificado com reputação) |
| Q9 | Windows Defender e VirusTotal | Sem detecção |

### DEVE
- Instalar e desinstalar sem administrador.
- Oferecer "Iniciar junto com o Windows" marcado por padrão.
- Remover todas as entradas de inicialização na desinstalação.
- Entregar executável e instalador assinados.

### NÃO DEVE
- Escrever em HKLM ou em `Program Files`.
- Deixar processo, chave `Run` ou registro de notificações após desinstalar.
- Instalar componentes extras, *toolbars* ou serviços.
- Embutir qualquer telemetria no instalador.

### Resultado esperado
Instalador por usuário, assinado, que deixa o app pronto para iniciar com o Windows e é removido sem deixar rastros.

## Definição de pronto
- [ ] Q1–Q9 aprovados.
- [ ] *Release* `v0.2.0` publicada com o instalador.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Gere o instalador assinado. Use uma conta de usuário **comum** (sem administrador) e, para o Q8, um Windows limpo (VM).

### Sequência
1. **Q1 — Instalar** ⏳: execute o instalador. Esperado: nenhum UAC; arquivos em `%LOCALAPPDATA%\Programs`.
2. **Q3 — Caixa desmarcada** ⏳: desinstale, instale de novo **desmarcando** "Iniciar junto com o Windows". Esperado: nenhum valor em `HKCU\...\Run`.
3. **Q2 — Caixa marcada e reiniciar** ⏳: reinstale com a caixa marcada e reinicie. Esperado: o app abre em silêncio, só na bandeja.
4. **Q4 — Atualizar com o app rodando** ⏳: com o app aberto, execute o instalador de uma versão mais nova. Esperado: a instância é fechada, a atualização conclui e o app reabre.
5. **Q6 — Desinstalar mantendo configurações** ⏳: desinstale escolhendo manter as configurações. Esperado: `%APPDATA%\CamMicIndicator\settings.json` preservado.
6. **Q5 — Desinstalar** ⏳: reinstale e desinstale sem manter. Esperado: nada em `Run` nem em `StartupApproved`; toasts do app removidos; nenhum processo restante.
7. **Q7 — Assinatura** ⏳: rode `signtool verify /pa <arquivo>` no executável e no instalador e veja **Propriedades → Assinaturas Digitais**. Esperado: assinatura válida, com *timestamp*.
8. **Q8 — SmartScreen** ⏳: na VM limpa, baixe o instalador e execute. Esperado: sem bloqueio do SmartScreen (depende da reputação do certificado).
9. **Q9 — Antivírus** ⏳: analise o instalador e o executável com o Windows Defender e envie ao VirusTotal. Esperado: nenhuma detecção.
