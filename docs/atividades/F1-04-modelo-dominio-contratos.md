# ATV-04 — Modelo de domínio e contrato `IDeviceUsageProvider`

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 0,5 dia |
| Requisitos | RF01, RF02, RF03, RF05 |
| Seções da análise | 4.6, 7.2, 7.3 |
| Depende de | ATV-03 |

## Objetivo
Definir os tipos e interfaces que desacoplam a detecção da UI, permitindo trocar ou somar provedores (Media Foundation, WASAPI, heurísticas) e testar tudo com provedores falsos.

## Escopo
**Dentro**
- `enum DeviceKind { Camera, Microphone, Screen }` — `Screen` já previsto para a Fase 2.
- `record DeviceUsage(DeviceKind Kind, string AppId, string DisplayName, DateTime SinceUtc, string Source, int? ProcessId)`.
- `[Flags] enum UsageState { Idle = 0, Microphone = 1, Camera = 2, Screen = 4 }` — `Both` = `Camera | Microphone`.
- `interface IDeviceUsageProvider { event UsageChanged; IReadOnlyList<DeviceUsage> GetActive(); void Start(); void Stop(); }`.
- Abstrações para teste: `IRegistryReader` (abrir chave, listar subchaves, ler valor; usado pelo `StartupService`), `IClock`, `IProcessInspector` (PID → caminho, pacote, processo vivo; implementado na ATV-07).
- `FakeDeviceUsageProvider` no projeto de testes.

**Fora**
- Implementações reais (ATV-05 em diante).

## Tarefas
- [ ] Criar os tipos acima em `Core/Domain`.
- [ ] Documentar o contrato do evento `UsageChanged` (thread em que é disparado, se traz o estado completo ou o *diff* — recomendação: estado completo).
- [ ] Criar `IRegistryReader` com implementação real (`Microsoft.Win32.Registry`) e uma em memória para testes.
- [ ] Criar o provedor falso para testes.

## Notas técnicas
- A máquina de estados da seção 7.3 cobre só câmera/microfone. Com a tela entrando na Fase 2, modelar o estado como **flags** evita multiplicar estados (`Idle`, `MicOnly`, `CamOnly`, `Both` continuam existindo como combinações).
- `AppId` deve ser normalizado (caminho do executável em minúsculas), para servir de chave de deduplicação e de lista de ignorados. Processos auxiliares do mesmo app (ex.: Chrome) têm PIDs diferentes, mas o mesmo `AppId`.
- `ProcessId` vem sempre preenchido pelos provedores de câmera e microfone; continua opcional para fontes sem PID (ex.: modo manual da borda).

## Fase de teste

### DEVE
- Permitir montar um cenário completo de teste só com `FakeDeviceUsageProvider`, sem COM, registro ou processos reais.
- Representar câmera, microfone e tela ao mesmo tempo (flags).
- Ter `AppId` normalizado e estável (mesmo app → mesmo `AppId` em leituras diferentes).

### NÃO DEVE
- Ter dependência de WPF, WinForms ou de qualquer tipo de UI.
- Expor `RegistryKey` ou tipos do Win32 na interface pública do provedor.
- Disparar `UsageChanged` quando nada mudou (contrato documentado).

### Resultado esperado
Contratos estáveis e testáveis; testes unitários de exemplo (ex.: `UsageState` calculado a partir de uma lista de `DeviceUsage`) passando com o provedor falso.

## Definição de pronto
- [ ] Tipos e interfaces revisados.
- [ ] Testes de exemplo com o provedor falso passando.
