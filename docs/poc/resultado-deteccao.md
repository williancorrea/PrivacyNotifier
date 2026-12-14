# Resultado — PoC de detecção de câmera e microfone (ATV-01)

> Atividade: [ATV-01](../atividades/F0-01-poc-deteccao-camera-microfone.md) · Ferramenta: [`tools/PocDetection`](../../tools/PocDetection/README.md)
> Status: **interrompido no P1 — a Opção A não funciona nesta build do Windows; o banco que a substituiu só registra o uso depois que ele termina**

## Ambiente

| Item | Valor |
|---|---|
| Data do teste | 14/12/2026 |
| Windows | Windows 11 26H2, build 26300.10253 (o registro ainda informa "Windows 10 Pro" em `ProductName`, falha conhecida do Windows) |
| Sessão | Usuário comum, **sem** administrador |
| Câmera | USB Camera |
| Microfone | G435 Wireless Gaming Headset |
| Comando usado | `PocDetection.exe --log docs/poc/poc-deteccao.log` |

## Roteiro

| # | Ação | Câmera | Microfone | Entrada no registro | Latência | Observações |
|---|---|---|---|---|---|---|
| P1 | Abrir o app Câmera do Windows (15:59) | ❌ | — | Nenhuma alteração. A última entrada de `Microsoft.WindowsCamera` é de 06/08/2026 | — | O Windows registrou o uso (Configurações → Câmera → Atividade recente: "Câmera — 14/12/2026 15:59:17") |
| P2–P8 | — | — | — | — | — | Não executados: a fonte de dados não é mais atualizada (ver abaixo) |

## O que foi encontrado

1. **O registro parou de ser atualizado em 23/09/2026.** Em `HKCU\...\CapabilityAccessManager\ConsentStore`, o uso mais recente gravado é de 23/09/2026 09:00:44 (câmera) e 09:00:35 (microfone). Em HKLM, o mais recente é de 01/08/2026.
2. **O Windows continua registrando o uso, mas em outro lugar.** Nas Configurações, a "Atividade recente" mostra o Chrome em 14/12/2026 às 09:00, 11:01 e 11:50, e o app Câmera às 15:59. Nada disso aparece no registro.
3. **A mudança aconteceu em 23/09/2026.** As Configurações mostram o Edge em 23/09/2026 às 16:04:15, mas o registro guarda só até as 09:00 desse dia. Provavelmente uma atualização do Windows instalada nesse dia.
4. **Nova fonte: um banco de dados protegido.** A chave `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\CapabilityUsageHistory` tem `DatabaseRoot = C:\ProgramData\Microsoft\Windows\CapabilityAccessManager` e políticas de expiração (`ExpirationPolicyInDays = 30`). Para um usuário comum, a pasta dá **acesso negado**.
5. Nenhum outro valor com a data de hoje foi encontrado nas árvores `CapabilityAccessManager` de HKCU e HKLM.

### Investigação do banco de dados (com administrador)

6. **Só o SYSTEM acessa a pasta.** A ACL de `C:\ProgramData\Microsoft\Windows\CapabilityAccessManager` tem uma única regra: `AUTORIDADE NT\SISTEMA — FullControl`. Nem o grupo Administradores consegue listar. O dono dos dados é o serviço `camsvc` (Serviço do Gerenciador de Acesso de Recurso). Para inspecionar, a pasta foi copiada com o `robocopy` por uma tarefa agendada temporária rodando como SYSTEM.
7. **São bancos SQLite em modo WAL:** `CapabilityAccessManager.db` (histórico de uso) e `CapabilityConsentStorage.db` (permissões concedidas).
8. **Estrutura do histórico** (`CapabilityAccessManager.db`):
   - `PackagedUsageHistory` e `NonPackagedUsageHistory`: `LastUsedTimeStart`, `LastUsedTimeStop` (FILETIME), `AccessBlocked`, `Capability`, `UserSid`, `AppName` e, nos Win32, `BinaryFullPath`. Os campos de texto são IDs para tabelas de nomes (`Capabilities`, `PackageFamilyNames`, `BinaryFullPaths`, `AppNames`, `Users`).
   - Capacidades registradas: `location`, `microphone`, `webcam`, `graphicsCaptureWithoutBorder`, `passkeysEnumeration`, `passkeys`.
   - Cada uso é uma **linha nova**. Antes, cada app tinha uma única entrada no registro, sobrescrita a cada uso.
   - O uso de hoje está lá: Câmera de 15:59:17 a 15:59:29; Chrome com câmera e microfone várias vezes no dia.
9. **A linha só é gravada quando o uso termina.** Duas evidências:
   - Na cópia das 16:57, o Chrome estava usando o microfone (uso das 16:46:44 às 17:03:12) e a linha não existia. Ela aparece na cópia das 17:12, e o `-wal` foi gravado às 17:03:12, o segundo exato do fim do uso.
   - Com o app Câmera **aberto** às 17:12, não havia nenhuma linha dele em uso nem nenhuma com `LastUsedTimeStop = 0`.

   Conclusão: o banco serve como **histórico** (quem usou e quando), mas **não** serve para avisar em tempo real que o dispositivo está em uso agora.

## Verificações da Fase de teste

### DEVE
- [ ] Detectou o início de uso de câmera e microfone nos apps do roteiro. **Não**: o uso não chega ao registro.
- [ ] Mostrou o caminho do executável ou o nome do pacote. Só para usos anteriores a 23/09/2026.
- [ ] Reagiu em menos de 1 s. Não medido: não houve mudanças.
- [x] Rodou como usuário comum, sem elevação.
- [ ] Detectou o uso já em andamento na primeira leitura (P8). Não executado.

### NÃO DEVE
- [ ] A PoC não aparece em *Atividade recente*. Não conferido (a lista vista não mostrava a PoC).
- [x] Nenhuma chave do registro foi alterada pela PoC (o código só abre chaves para leitura).
- [x] CPU parada enquanto nada muda (0,3 s de CPU em ~5 min, só da inicialização).
- [ ] Nenhuma conexão de rede da PoC. Não conferido (o código não usa rede).

## Consequências para o projeto

- A **Opção A** (seção 4.1 da análise), escolhida como fonte principal, **não funciona** a partir desta build.
- Ler o banco de dados novo exige um componente rodando **como SYSTEM** (um serviço instalado com administrador). Mesmo assim, o banco só traz o uso **depois** que ele termina. Isso não atende o RF01/RF02 (avisar enquanto está em uso) nem o RNF05 (aviso em menos de 1 s). Serviria apenas para o histórico (ATV-31).
- As chaves de captura de tela da ATV-02 (`graphicsCapture*`) ficam no mesmo `ConsentStore` e provavelmente também pararam de ser atualizadas.
- Em builds mais antigas (Windows 10, Windows 11 24H2/25H2 sem a atualização), o registro ainda pode funcionar. Não foi testado.

## Decisão

- [ ] **Go** — seguir com a Opção A (registro) como fonte principal.
- [x] **No-go** (proposto, aguardando confirmação) — rever a seção 4 da análise e escolher novas fontes de detecção que não exijam administrador.

> Continuação: a PoC [`tools/PocLiveDetection`](../../tools/PocLiveDetection/README.md) testou WASAPI (microfone) e Media Foundation (câmera) sem administrador. Resultado em [resultado-deteccao-tempo-real.md](resultado-deteccao-tempo-real.md).
