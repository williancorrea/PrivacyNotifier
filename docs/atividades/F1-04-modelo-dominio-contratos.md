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
- `enum DeviceKind { Camera, Microphone }`.
- `record DeviceUsage(DeviceKind Kind, string AppId, string DisplayName, DateTime SinceUtc, string Source, int? ProcessId)`.
- `[Flags] enum UsageState { Idle = 0, Microphone = 1, Camera = 2 }` — `Both` = `Camera | Microphone`.
- `interface IDeviceUsageProvider { event UsageChanged; IReadOnlyList<DeviceUsage> GetActive(); void Start(); void Stop(); }`.
- Abstrações para teste: `IRegistryReader` (abrir chave, listar subchaves, ler valor; usado pelo `StartupService`), `IProcessInspector` (PID → caminho, pacote, processo vivo; implementado na ATV-07).
- `FakeDeviceUsageProvider` no projeto de testes.
- Relógio e temporizadores: o `TimeProvider` do .NET (decisão de 14/12/2026, no lugar de um `IClock` próprio); nos testes, um `TimeProvider` falso.

**Fora**
- Implementações reais (ATV-05 em diante).

## Tarefas
- [x] Criar os tipos acima em `Core/Domain`.
- [x] Documentar o contrato do evento `UsageChanged` (thread em que é disparado, se traz o estado completo ou o *diff* — recomendação: estado completo).
- [x] Criar `IRegistryReader` com implementação real (`Microsoft.Win32.Registry`) e uma em memória para testes.
- [x] Criar o provedor falso para testes.

## Notas técnicas
- A máquina de estados da seção 7.3 cobre câmera e microfone. Modelar o estado como **flags** evita multiplicar estados se outro sensor entrar no futuro (ex.: localização, ATV-33) (`Idle`, `MicOnly`, `CamOnly`, `Both` continuam existindo como combinações).
- `AppId` deve ser normalizado (caminho do executável em minúsculas), para servir de chave de deduplicação e de lista de ignorados. Processos auxiliares do mesmo app (ex.: Chrome) têm PIDs diferentes, mas o mesmo `AppId`.
- `ProcessId` vem sempre preenchido pelos provedores de câmera e microfone; continua opcional para fontes futuras sem PID.

## Fase de teste

### DEVE
- Permitir montar um cenário completo de teste só com `FakeDeviceUsageProvider`, sem COM, registro ou processos reais.
- Representar câmera e microfone ao mesmo tempo (flags).
- Ter `AppId` normalizado e estável (mesmo app → mesmo `AppId` em leituras diferentes).

### NÃO DEVE
- Ter dependência de WPF, WinForms ou de qualquer tipo de UI.
- Expor `RegistryKey` ou tipos do Win32 na interface pública do provedor.
- Disparar `UsageChanged` quando nada mudou (contrato documentado).

### Resultado esperado
Contratos estáveis e testáveis; testes unitários de exemplo (ex.: `UsageState` calculado a partir de uma lista de `DeviceUsage`) passando com o provedor falso.

## Definição de pronto
- [x] Tipos e interfaces revisados.
- [x] Testes de exemplo com o provedor falso passando.
