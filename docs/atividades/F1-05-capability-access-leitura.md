# ATV-05 — `CapabilityAccessProvider`: leitura e interpretação do registro

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02, RF03 |
| Seções da análise | 4.1, 4.5, 4.6 |
| Depende de | ATV-04 |

## Objetivo
Implementar o *parser* que lê `ConsentStore\webcam` e `ConsentStore\microphone` (HKCU e HKLM) e devolve a lista de usos ativos, já preparado para receber `Screen` na Fase 2.

## Escopo
**Dentro**
- Leitura de apps empacotados (subchaves diretas, exceto `NonPackaged`).
- Leitura de apps Win32 (`NonPackaged`, `#` → `\`).
- Regra: ativo quando `LastUsedTimeStart > 0` e `LastUsedTimeStop == 0`.
- Junção HKCU + HKLM, sem duplicar o mesmo app.
- Mapeamento `DeviceKind → nome da subchave` configurável (para adicionar `graphicsCapture*` depois).
- Tolerância a chaves inexistentes, valores ausentes ou de tipo errado.

**Fora**
- Monitoramento de mudanças (ATV-06).
- Validação de processos presos (ATV-07) — o *parser* só chama `IProcessValidator`.
- Nome amigável (ATV-08) — o *parser* usa o `AppId` como `DisplayName` provisório.

## Tarefas
- [ ] Implementar `ConsentStoreReader.ReadActive(DeviceKind)` sobre `IRegistryReader`.
- [ ] Converter FILETIME → `DateTime` UTC.
- [ ] Normalizar `AppId`.
- [ ] Tratar exceções de acesso (`SecurityException`, `UnauthorizedAccessException`) por subchave, sem abortar a leitura inteira.
- [ ] Testes unitários com o registro em memória.
- [ ] Teste de integração com chave de teste real em `HKCU\Software\CamMicIndicatorTests` (seção 11.2).

## Fase de teste

### Casos unitários
| # | Dados | Esperado |
|---|---|---|
| U1 | Pacote com `Start>0`, `Stop=0` | 1 uso ativo |
| U2 | Pacote com `Start>0`, `Stop>0` | Nenhum uso |
| U3 | `Start=0`, `Stop=0` (nunca usado) | Nenhum uso |
| U4 | `NonPackaged\C:#Program Files#App#app.exe` ativo | `AppId = c:\program files\app\app.exe` |
| U5 | Mesmo app em HKCU e HKLM | 1 uso (sem duplicata) |
| U6 | Chave `webcam` inexistente | Lista vazia, sem exceção |
| U7 | Valor `LastUsedTimeStop` como `REG_SZ` ou corrompido | Entrada ignorada, sem exceção |
| U8 | Subchave sem permissão de leitura | Entrada ignorada, demais lidas |
| U9 | Vários apps ativos na câmera e no microfone | Todos listados por dispositivo |

### DEVE
- Retornar exatamente os apps com `Start > 0` e `Stop == 0`.
- Ler HKCU e HKLM e deduplicar.
- Funcionar sem administrador.
- Ser tolerante a dados inesperados (nunca derrubar o app).
- Ter cobertura de testes ≥ 90% nesta classe.

### NÃO DEVE
- Abrir qualquer chave com permissão de escrita.
- Escrever ou apagar qualquer valor em `ConsentStore`.
- Lançar exceção para o chamador por causa de uma entrada malformada.
- Depender da ordem das subchaves.

### Resultado esperado
Componente puro e bem testado que, dado o estado do registro, devolve a lista correta de usos ativos por dispositivo. Com a câmera aberta no app Câmera do Windows, o teste de integração manual retorna `Microsoft.WindowsCamera_8wekyb3d8bbwe` como ativo.

## Definição de pronto
- [ ] U1–U9 passando.
- [ ] Teste manual com a câmera real conferido.
