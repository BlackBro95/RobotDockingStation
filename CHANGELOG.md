# 1.0.3 final — source prepared

Renamed FDS, new promotional material, native fleet menu availability. Promoted approved dev.3; build and publication pending.

# CHANGELOG — Flydo Docking Station

**Checkpoint documental: 25/12/2026.** Nome público Flydo Docking Station (FDS); versão pública 1.0.2; base validada 1.0.3-dev.3, promovida para fonte final 1.0.3 (build final pendente). Próxima publicação 1.0.3. Identificadores internos RobotDockingStation preservados.

## Estado vigente — 25/12/2026
- [JOGO] Douglas confirmou compilação e funcionamento da dev.3, incluindo botão bloqueado sem doca concluída ou Flydo vivo, desbloqueio, remoção, save/load e saves antigos. Confirmou apresentação visual das traduções e testes com seus mods ativos.
- [CÓDIGO] FleetMenu usa KToggle.interactable, ImageToggleState.SetDisabled/SetActiveState, tooltip dinâmico e condição de som; proteção em ToggleScreen; atualização por eventos de ciclo de vida e ManagementMenu.OnSpawn/Refresh. Escopo global entre asteroides. Nenhum timer novo.
- [ESTÁTICO] Cinco catálogos, 369 chaves cada; validador de localização aprovado em 25/12. Não equivale a revisão linguística por falantes nativos.
- [DECISÃO] Não repetir auditorias de desempenho/memória, logs e regressão geral de sistemas inalterados neste ciclo. Compatibilidade confirmada apenas para a configuração testada pelo autor.
- [PENDENTE] Gerar build real da fonte 1.0.3 final, conferir distribuição e publicar Steam/GitHub. Nenhuma publicação feita nesta etapa.
- Workshop ID 3860185723; GitHub https://github.com/BlackBro95/RobotDockingStation.git. DLC3_ID, minimumSupportedBuild 766861, APIVersion 2.

## Marcos publicados e desenvolvimento
- 1.0.0: primeira publicação.
- 1.0.1: melhorias de desempenho, pausa automática, câmera, ícones/ordenação, limpeza de memória e diagnósticos opcionais.
- 1.0.2: ajuste visual do repouso do braço; versão pública confirmada pelo autor.
- 1.0.3-dev.1: renomeação e mídia; tentativa de ocultar botão não funcionou.
- dev.2: CanvasGroup e bloqueio lógico; solução visual não funcionou.
- dev.3: mecanismo nativo de KToggle/ImageToggleState; aprovado em jogo.

## Registro histórico anterior — 19/12/2026 (não usar como estado vigente)

**Checkpoint documental: 19/12/2026.** Base primária: `RobotDockingStation_v0.0.8e_anim2_fix1_alpha112d.zip` (metadados `0.0.8-alpha.112d.fix1`). A ramificação `0.0.9-alpha.113a` é uma auditoria separada, anterior à linha de animação mais recente. Não mesclar automaticamente.

**Convenção de evidência:** [JOGO] confirmação ou relato do usuário/diagnóstico enviado por ele; [LOG] evidência limitada ao trecho registrado no README/contexto; [CÓDIGO] implementação inspecionada, não equivale a teste em ONI; [ESTÁTICO] checagem de fonte/pacote; [PENDENTE] validação ou proposta; [NÃO VERIFICADO] dado sem evidência suficiente. Os testes históricos não certificam a versão mais recente.

## Resumo dos marcos iniciais

5. EVOLUÇÃO DO PROJETO (RESUMO HISTÓRICO)

0.0.1: edifício básico, inicialmente inspirado na interação de uma doca
nativa. Testaram construção, desconstrução e registro no menu/pesquisa.
0.0.2: retorno automático após ociosidade, várias docas e Flydos, reserva de
vaga, saída para trabalho e retorno, save/load.
0.0.3/0.0.3a: suspensão do consumo em repouso, retorno do consumo ao sair,
liberação em desconstrução/load.
0.0.4: recarga ECO dinâmica, limite de carga, não recarregar descartáveis,
pausar/retomar por energia. Os antigos 15 W/Flydo e teto de 80% eram regras
experimentais iniciais, NÃO os defaults fixos atuais.
0.0.5: bancos físicos, filtros, reserva, novas baterias, capacidade ajustável.
0.0.6: resgate automático de robôs descarregados.
0.0.7a: capacidade e políticas de bateria.
0.0.7b: Central de Corvoadores, lista, seleção/ações, cartuchos físicos.
Na b10 foram relatados 28/28 testes; b7 19/19 e b9 14/14. Este é um marco
histórico de interface, não um total único de casos atualmente validados.
0.0.7c: permissões dos cartuchos (escavação, construção, operação, limpeza).
0.0.7d1: atividade, XP, níveis, energia, diferentes modelos de bateria,
telemetria e escape de células bloqueadas.
0.0.7d2 e seus numerosos subciclos: árvore funcional, atributos,
mobilidade, vedação, operações anfíbias, desmontagem, resgates hospitalar
e por sufocamento, ícones, interface, integridade e reparo inteligente.
Alpha.95–97: refinamento de resgates, ícones, manutenção, auditoria de
rota/reserva, pré-entrega de materiais e UI.
Alpha.98: 48/49 testes relatados inicialmente; retorno automático aprovado;
Flydo Enhanced pendente. Houve investigação comparativa com jogo puro e RDS
único, correções e limpeza de logs. Não afirmar que toda compatibilidade
externa está garantida. Consultar as referências/diagnósticos dessa fase.
Alpha.99a: sistema de 100 nomes.
Alpha.99b: renomeação pela Central.
Alpha.99c e fix1: redefinição na doca e ejeção de TODOS os cartuchos.
Alpha.100 (0.0.7): congelamento da base funcional, sem código novo em
relação à 99c_fix1, documentação e manifesto.
0.0.8: o usuário decidiu antecipar a reforma da doca e das animações,
mesmo que o roteiro antigo reservasse esse polimento para 0.0.9.

Alpha.101 (0.0.8a): arte original 4x3; base visual modular e interação de
trabalho, primeiro protótipo.
102: alinhamento, ícone e posição de trabalho.
103: indicador ECO real; diagnóstico de clipes/símbolos Flydo.
104: ícone de menu compacto; place separado.
105: corrigida pose de repouso para idle_loop pausado (não usar dead_battery
para um robô saudável).
106 (0.0.8c): desenho original 6x4 escolhido para permitir área ECO e área
de manutenção independente, com terminal à direita.
107: ordem das camadas corrigida; deslocamento da pose do robô/operador.
108: pequenos ajustes de alinhamento e timing do braço, alavanca e monitor.
109: alavanca duas células à esquerda e mais baixa; braço em camada
separada na frente do Flydo.
110a: investigação de visibilidade/representação temporária nativa.
110b: prova de conceito do proxy com Hidden na instalação de cartucho.
      Ponto histórico do contexto de 18/12, superado pelas versões abaixo.

## Evolução depois do contexto Alpha.110b
| Versão | Delta principal | Evidência |
|---|---|---|
| 110b.1 | Cancelar WorkChore inválido após blackout; vínculo de worker/chore | bug relatado; falha de compilação CS1061 |
| 110b.2 | Remove Chore.Ending; mantém isComplete e guardas | fix fonte; teste posterior necessário |
| 110b.3 | Grace 30s após chegada e staging completos; não durante trânsito | log: 15 remoções, 3 expirações |
| 111a | Sonda de células físicas, sem mudar rota | diagnóstico |
| 111b | Alvos físicos ECO e serviço | código |
| 111c | Lease exclusivo, transferência blackout | log 15 instalações, 49 chegadas |
| 111c.fix1 | Todos serviços somente duplicantes qualificados | código |
| 111d | ECO e manutenção com capacidade independente | código |
| 111e | Fila FIFO por mundo, staging e reserva comuns | log 15 remoções, 21 reservas, 30 admissões, 2 entregas |
| 111e.fix1 | Corrige invalidação por transição idle | log ainda local=False |
| 111e.fix2 | Amplia envelope local para linha inferior | log posterior 6 blackouts, 3 recuperações/3 expirações |
| 112a | Troca direta em 50 s, preservando item antigo até commit | audit registra 4/6 solicitações concluídas, 1/1 slot |
| 113a | Ramificação auditoria: snapshot estoque, diagnóstico e custos UI | não incorporada à 112b–d; sem profiling |
| 112b | Proxy nas cinco operações, pose procedural, camadas do arm | código |
| 112c | Viewer nativo temporário, 27 clipes | inventário local/log registrado |
| 112d | power_down_pre/pst, power_up, desligamento, retração antecipada | log 3 remoções, quarta em curso; silhueta branca e pst repetido |
| 112d.fix1 | máscara de símbolos e tint neutro, retração nativa, sem replay especulativo | estático; aprovação final não comprovada |

## Registro técnico integral incorporado do README da base primária
O README de desenvolvimento é um diário cumulativo, em PT/EN, com entradas fora da ordem cronológica. Mantido integralmente abaixo para não perder os detalhes de versões intermediárias, testes propostos, bugs, tentativas e justificativas. Textos antigos (incluindo status pendente, qualificações e limites) só valem para a versão descrita. Não são regras atuais. A síntese acima e o código atual têm precedência.

# v0.0.8c_bays1 — Alpha.111a — physical bay investigation

Alpha.110b.3 runtime report: 15 removal completions in the supplied excerpt; three independent reservations started at 22:08:42.618 and expired at 22:08:52.638 (about 10 wall-clock seconds, compatible with 30 simulated seconds at 3x speed). No critical error lines in the excerpt. This excerpt does not cover early power restoration or preservation of a physically staged installation cartridge.

Current dock.Target is one shared cell two rows above the building origin. ECO/service sprites use render offsets (-1.14,-1.17) and (+0.83,-1.00) relative to that target. Changing Target globally would also alter parking, local battery rescue, recovery and maintenance eligibility. Investigate two actual candidate cells before changing these systems.

Read-only diagnostic on existing alignment transitions, only with Verbose Diagnostics enabled. DockBayProbe records current physical cell, shared target, render origin/offset and native navigation type. Checks candidates ECO-low(-1,-1), service-low(+1,-1), ECO-high(-1,0), service-high(+1,0) from the current shared cell. Logs validity, same-world, solid/liquid, navigation cost and CanReach. The lower pair is a candidate, not a finalized choice. No new scheduler, no transform change, no actual navigation target change, no change to 30-second hold or logic, no new saved fields. Original artwork/animation unchanged.

Test with an existing powered 6x4 dock, one idle flydo and one service request. Prefer several docks in different positions/near walls or solid cells. Enable verbose diagnostics and send grep for DockBayProbe. Compile locally; the package has only static validation.

# v0.0.8c_proxy1_fix3 — Alpha.110b.3 — intelligent power-loss reservation

Approved behavior: before arrival / while material is unavailable or still being delivered, release the service and staged resources immediately on a power loss, as in the previous build. Only arm the grace while the dock is powered and the actual recipient is parked at the dock with complete material delivered (or a service requiring no material). Normal powered operator waiting is unlimited. An arrival after power loss cannot retroactively arm the grace.

- On eligible power loss immediately cancel the native WorkChore, clear the active worker identity, restore the real Flydo and stop any delivery. Do not consume/drop the staged material or release the recipient/reservation.
- Hold the existing live parking reservation/recipient for 30 simulated seconds, with the real Flydo visually moved to ECO. Do not permit another service/dock to claim the recipient during this time. Native navigation destinations are not changed: the two bays remain visual offsets.
- The existing ECO 200ms tick advances the grace; the 1000ms delivery tick reconciles without advancing it. No new scheduler. Countdown starts when power loss is observed, not when the robot arrives.
- If power returns, revalidate the recipient, parking, request and material. A fresh task uses full work time and the same staged items. If the outage reaches 30 seconds, release the service/material and preserve the saved robot request; normal parking, alternative-dock search and work rules resume. Existing special dismantle waiting behavior is retained.
- If the request is cancelled or changes, the robot dies/departs/is no longer parked or valid, or the staged material is lost, release on the next reconciliation instead of waiting 30 seconds. Native destruction handles storage drops; cleanup clears temporary references.
- Skill reset readiness has a power-independent check ONLY for hold validation. Normal completion still requires power; no reset/repair/installation/destruction is allowed without the usual gates.
- The reservation and timer are transient; save/load does not restore the remaining grace time. Existing saved requests and inventory use their existing reconstruction paths. No save schema, art, base work duration, battery, qualification, or dock dimension changes.
- Static review only; compile and test locally with the game assemblies. Existing 6x4 docks do not need rebuilding.

Tests: normal powered waiting >60s (no expiry); power cut during delivery (immediate release); power cut while Flydo is traveling (immediate release and alternate dock/work); power cut after arrival (no duplicate work, hold 30s); restore at 5/28s (same robot/material, fresh task); 30s+ blackout (release once); multiple docks (hold prevents early redirect, fallback after timeout); manual cancellation/destruction/missing recipient; removal/repair/reset/dismantle; save/load during hold; verify no item/robot duplication and no new error logs. Log prefix: Booster service power grace started/restored/expired/invalidated.

# v0.0.8c_proxy1_fix2 — Alpha.110b.2

Compilation fix: Alpha.110b.1 reported CS1061 twice because the base Chore API does not expose Ending. Remove both Ending checks; retain the supported isComplete guard, explicit reference invalidation before cancellation, worker/chore identity precondition, physical delivery and parking validation, and existing reconciliation tick. Cancellation is invoked from reconciliation or explicit reset/cleanup rather than the native on_end callback.

No other C# changes or changes to assets/gameplay/save schema. The user's build reported zero warnings and only those two compiler errors. Recompile locally and repeat Alpha.110b.1 tests; runtime behavior remains unvalidated.

# v0.0.8c_proxy1_fix1 — Alpha.110b.1

Blackout regression reported by Douglas. Alpha.110b log: at 19:24:55 work stopped and proxy was restored; at 19:24:56 staging was released. At 19:25:02 the old work resumed with 19.4 seconds before the recipient was aligned (19:25:03) and before the physical cartridge was redelivered (19:25:44). Repeated at 19:28:17. The likely lifecycle error is dropping the WorkChore reference in on_end on a worker interruption, even while the chore remains available natively.

- Retain the native chore reference through worker interruptions; explicitly cancel when invalid, and retire only after native completion / worker release.
- Native main-thread precondition checks exact chore identity, powered dock, actual parked recipient, valid request and complete physical delivery (no material required for removal/reset/dismantle).
- Check the worker's actual ChoreDriver before starting dock visuals; bind completion to that authorized worker and chore. The real Flydo remains visible when service is not valid.
- Reconcile invalid services on the existing ECO 200ms tick; stop stale workers only for this dock's own native service. On power loss release physical staged material and dock reservation without clearing the robot's persistent maintenance request. Reacquisition must create a fresh chore with full base work time, rather than resume an old invalid attempt. Ordinary worker interruption with all conditions still valid can retain progress.
- Applies to all technical services. No changes to sprites, proxy implementation, 6x4 geometry, save schema, qualifications, base times or item quantities. Physical parking still uses the existing shared dock navigation cell; separate physical bays are deferred.
- Static review and archive validation only. Native WorkChore lifecycle and exact callback ordering remain to be verified in ONI. Compile locally. Use backup save; no dock rebuild needed.

Validation: normal installation; cut power during loop for 5 seconds (repeat twice); restore power with material unavailable; return material and wait for robot; exactly one successful installation and no phantom animation; interrupt by worker leaving while power stays on; cancel request; repeat with removal/repair/reset/dismantle; save/load during work and deconstruction. Check proxy releases and no duplicates.

# v0.0.8c_proxy1 — Alpha.110b (experimental)
Source investigation Alpha.110a confirms RobotElectroBankMonitor uses a SymbolOverrideController override on meter_target (battery_full/low/dead). KAnimLink synchronizes tint to related visual layers; KBatchedAnimUpdater owns camera visibility. Native EntityPrefabs.ForegroundLayer provides a graphics-only animation prefab. Grid.Move=25, Front=26 (more negative Z is closer to the camera). KAnimLayering additionally supports native FG symbols but the Alpha.109 arm remains unchanged here.

Proof of concept only: on actual cartridge installation by a duplicant at a powered 6x4 dock, use the runtime native graphical prefab with the already-installed swoopy_bot_kanim idle_loop, matching visual position, pose, native symbol visibility and battery override. No copied game assets or extra robot/entity prefab. Verify no Storage, Pickupable, FetchDrone or SaveLoadRoot on proxy. Hide only the original controller tint alpha after preparing the proxy. Do not change entity active state, native camera visibility, animation playing mode, worker or battery state. Proxy stays paused at its own idle pose, not yet a custom Flydo movement sequence. Restore alpha and destroy proxy at work completion/stop, service cancellation, departure, dock cleanup or existing ECO tick invalidation. Failure falls back to actual Flydo; a controller that is already externally transparent is not modified.

Assumptions to validate in-game: native foreground prefab can initialize the Flydo graphics and symbol override controller; tint alpha actually hides the native renderer; the proxy is positioned at the same render origin; battery icon matches; overlay/selection behavior; save/load, cancel/blackout, departure and deconstruction restore the real robot. No new saved fields or scheduler. The Alpha.109 forearm was not independently validated and is carried unchanged. No changes to service work durations, materials, charge/XP/skills, reservations or navigation. Compile and test locally. If it does not work, keep the real Flydo or return to Alpha.109; no migration needed for 6x4 docks.

# v0.0.8c_fix3 — Alpha.109

User visual feedback: relocate lever two cells left and lower it, and render the arm in front of the Flydo.
- Lever pivot moves from (841,590) to (441,646) in the source sheet; housing follows. Rotate towards the operator's lowered hand (10–64 degrees). Exact contact needs runtime confirmation.
- Keep main dock and all its clips. Generate arm-only synchronized counterparts with the same frame counts and rates, including idle/pre/loop/post. Use native KAnimSynchronizedController and Grid.SceneLayer.Front on completed docks; hide only the four arm symbols on the main controller after child verification. Preserve original composite arm if initialization fails. Native child belongs to dock's transform; no new save fields or timer.
- Keep Alpha.108 parking positions, operator anchor, clip durations and maintenance behavior. Existing 6x4 docks can be tested with backup save.
- Static asset validation only; build locally and test foreground arm, lever contact, charge, completion, interruption, save/load and deconstruction. The foreground is experimental and may need its depth refined if it overlaps other entities.

# v0.0.8c_fix2 — Alpha.108

Alpha.107 runtime log confirms the full off/pre/loop/post/off cycle, native operator interaction, interrupted service releasing staged items on power loss or cancellation, and successful Dig1 installation with one committed physical slot. No exception/assert was present in the supplied filtered log.

- Keep approved 6×4 artwork, layer order, monitor and operator anchor.
- Adjust ECO render offset to (-1.14,-1.17) and service to (+0.83,-1.00) cells from the native baseline. These are small estimates from the video, not physical navigation changes.
- Delay lever motion to 0.50–1.00 s in the existing 1.50 s pre clip; activate monitor once pulled and begin deploying the arm later. Retract arm and release lever in the existing 1.00 s post clip. Adjust tool joint excursions for more visible work over the robot, retaining the existing 1.60 s loop.
- No changes to native work time, battery, delivery, qualification, save schema or service state machine. Independent physical ECO/service cells remain deferred.
- Clip timing is provisional and must be visually verified against the synchronized native operator; monitor and arm changes only apply to the service animation. No changes required to already-built 6×4 docks. Backup save advised. Compile and run locally; static KAnim validation is not an ONI rendering test.

# v0.0.8c_fix1 — Alpha.107
First visual corrections based on Alpha.106 screenshots: reverse serialized KAnim element order so the opaque background is behind the moving arm/lever/monitor; this is the leading diagnosis, not yet verified by runtime. Move both Flydo render positions +0.62 cells horizontally, without changing vertical alignment, and shift the operator interaction anchor +1 cell right. Log dock clip changes when verbose diagnostics is enabled. Same 6×4 footprint, no new saved fields, no navigation, work duration, power or consumable changes. Existing Alpha.106 docks may remain built; use a backup save. Test visible arm, lever and monitor in idle/service, operator contact, completion/cancellation, charging with service, and both Flydo positions.

# v0.0.8c — Alpha.106 — first 6×4 visual integration

EXPERIMENTAL visual test; deconstruct all previous docks and dock blueprints in the old version first, save a separate copy, then install this version and rebuild. Do not load old 4×3 docks as new 6×4 buildings.

- Approved original artwork; separate static body, lever, arm links, tool, monitor, charging lens and beacon. 6×4 footprint, separate compact menu icon.
- Duplicant uses the locally installed native Materials Study interaction clip if available; retains original technical qualification, native work timings and fallback. Flydo technicians retain previous work settings. Exact animation origin and movement are provisional.
- The technical recipient is displayed on the maintenance bench while other parked robots are displayed above the ECO pad. These are render offsets only, restored on exit; the physical destination/capacity and service routing remain unchanged in this build. Multiple parked robots can overlap visually. Independent physical landing/routing will be addressed after this visual validation.
- ECO tint follows actual battery transfer independently of the service clip. The pre/loop/post clips move the lever and tool; verify interruption and completion.
- No serialized fields added. No changes to consumables, skill effects, recharge rates, eligibility or material service.
- Static binary validation and preview only; compile and test via the user's local ONI install. No game assemblies or .NET SDK available here.

Suggested tests: placement/menu icon; single parked Flydo; two robots with one in service; duplicant reaches lever and panel; installation, removal, repair and reset; Flydo technician; charge indicator with service active; cancel/blackout; departure, save/load and deconstruction.

# v0.0.8b_fix2 — Alpha.105

Visual-only parked Flydo correction: use the first frame of native idle_loop in Paused mode when a powered robot has a live parking reservation. Preserve the native meter_target and its native battery state overrides. Do not use dead_battery (empty battery), power_down_loop (falling) or idle_dead (death) for powered parking. Restore the native idle loop when releasing a mod-owned paused pose, only if the clip is still paused and the robot remains eligible. Existing navigation, ECO/service, assets, footprint and saved fields are unchanged. Expanded once-per-process native animation diagnostic. Test parked visor and rotor, actual battery charge/low warning, landing alignment, departure, maintenance, blackout, destruction and save/load. The frozen rotor is a provisional visual pose; exact appearance requires in-game validation.

# v0.0.8b_fix1 — Alpha.104

Menu icon size correction only: native UI symbol now uses a centered thumbnail, maximum 208 px, while place/underconstruction keep a separate full-size world sprite. The completed building, animations, ECO integration, alignment, and all C# code are unchanged from Alpha.103. Validate menu icon and placement preview in game.

# v0.0.8b — Alpha.103

ECO visual indicator driven by actual successful battery charge transfers (including debug charge), with native service animation priority; no additional simulation timer or battery changes. Reuse the existing dock charging_loop asset. Read-only once-per-process native Flydo KAnim clip/symbol diagnostic to identify the red battery icon. Service diagnostics now identify Flydo vs duplicant. Preserve all Alpha.102 footprint/alignment changes. No new serialized fields. Test actual charging, full batteries, blackout, technical maintenance, and save/load.

# v0.0.8a_fix1 — Alpha.102

Correct native `ui` symbol, left console interaction cell, additive visual-only parked Flydo offset (+0.18 X, -0.45 Y). Offset is removed when leaving idle, changing destination or losing the dock; the physical cell, docking footprint, service and ECO logic remain unchanged. The native "dead_battery" parked pose is unchanged for now. Work diagnostics include remaining simulation seconds and active worker animation. Exact positioning is provisional and requires in-game validation; no new serialized fields. Existing 4×3 docks may be tested without rebuilding. Use a backup save.

# Robot Docking Station — v0.0.8a (Alpha.101)
**Experimental original 4×3 dock graphic.** Use a backup save; deconstruct previous 2×2 docks first (including any blueprints), then rebuild on a separate save. No migration of the old footprint is provided.

The gameplay baseline remains Alpha.100. This release adds an original modular texture, BILD v10 / ANIM v5, and visual-only start/stop callbacks for technical services. The docking target remains two cells above the dock origin, pending visual validation. The existing collective parking/ECO mechanism remains intact. Charging animation is authored but not yet linked to live ECO. Do not interpret the art as a final version.

To regenerate graphics (optional, not required to build/play): `python3 tools/generate_dock_kanim.py` with Pillow. `python3 tools/validate_dock_kanim.py` validates the binary structure against the format read by the game. Game compilation and rendering require the user's installation.

# Robot Docking Station — v0.0.7 Alpha.100

**Consolidação de desenvolvimento, 17/12/2026.** Base: Alpha.99c.fix1.

Esta versão congela as funcionalidades da v0.0.7. Todo o código-fonte, recursos visuais, instalador e configurações padrão são idênticos à base aprovada no escopo dos testes apresentados. Apenas o número de versão e a documentação são alterados.

- [Guia e relatório da versão](ALPHA100.md): funcionamento atual, evidências de teste, limitações, instalação e roteiro.
- [Manifesto SHA-256](ALPHA100_SHA256.txt): integridade dos arquivos de código, recursos e instalação preservados.
- As entradas abaixo constituem o histórico de desenvolvimento: descrições antigas, limites e testes pendentes são registros da versão indicada, não instruções vigentes. Em caso de divergência, consulte ALPHA100.md e o código atual.

---

## Alpha.99c.fix1 - Eject all cartridges on reset
- Remove the installed-cartridge count restriction. Reset still requires at least one learned upgrade, an eligible robot, and the existing powered dock technical service.
- On successful work and after the aquatic navigation handover (if applicable), eject every physical cartridge from the robot's RDS slot via native Storage.Drop. Confirm the slot is empty before clearing skills/refunding points; no spawned replacements or material consumption.
- If a drop fails, stop the request without refunding points, retain remaining items and leave already-ejected physical items available. Restore aquatic navigation if it was reverted for the interrupted reset. No changes to batteries or timing.
- Update the existing reset tooltip and diagnostic log (cartridgesBefore/cartridgesEjected). Compile and test 0, 1, 2, 3 installed cartridges, cancellation, physical conservation and save/load in-game.

## Alpha.99c - Skill reset at dock (experimental)
- Individual reset command is visible only with at least one learned upgrade (or a pending request). Saved request; cancellable; no new tick or chore type.
- Uses existing parked-recipient maintenance flow (as removal/dismantle), a dry powered reachable dock and qualified duplicant, 30 s base work, 120 W existing work demand; no material delivery.
- No reset with more than one cartridge installed; remove surplus through existing service first. No cartridge removal/creation during reset. Block learning and other maintenance while requested.
- Refund all spent points by clearing learnedSkills only after successful work; keep XP, fractional XP, name, health and batteries. Restore owned cargo/flight/sealing modifiers, base slot capacity, preserve cartridge-derived permissions and release pending rescue reservations.
- For RDS aquatic grid, reuse the async-manager lock and queue handover in reverse. Restore captured original grid (native fallback), revalidate dry powered parked dock before conversion and refund; fresh path result wakes task selection. Preserve external navigation if not owned. Cancel/reset safely if handover fails; after save/load an unfinished request restarts work.
- Static review only; full compilation/in-game regression needed, especially aquatic grid reversal, blackout, cancellation, save/load, repeated learn/reset and cartridge conservation.

## Alpha.99b - Rename in fleet menu (experimental)
- A compact edit control beside the selected Flydo name uses the native DetailsScreen edit sprite if available, or an Edit button otherwise.
- A temporary, independently parented editor uses PLib PTextField and game editing/input routing, with explicit confirmation, cancellation and Escape. No save or global setting stores the draft. Closing the screen or changing selection cancels it.
- Pause the fleet rebuild while the editor is open; revalidate the same live robot before committing. On confirm use native link/profanity sanitizers, reject whitespace and call UserNameable.SetName only. Rebuild fleet UI afterwards.
- Relative layout, no new gameplay components, Harmony patches or timers. Native names and the 100-name generator unchanged. Static validation only; compile and test modal focus, key routing, display/scaling, save/load and regression in game.

## Alpha.99a - Flydo identity (experimental)
- Add native UserNameable to FetchDrone only, using AddOrGet for compatibility.
- Assign one of 100 original names before native UserNameable.OnSpawn, only when its savedName is empty and the selectable has its default name.
- Prefer unused names among registered fleet robots, including across worlds; after exhaustion, use a numeric suffix. Existing custom names are not intentionally renamed. Manual duplicate names remain allowed by Vanilla. During migration of a mixed save, names restored after a new assignment cannot be reserved in advance.
- Native UserNameable owns persistence and the DetailsScreen rename button. FleetMenu already reads GetProperName; direct fleet-panel editing is deferred to Alpha.99b.
- No new custom serialized fields, timers, navigation changes, skills, battery, balance or assets. Adds one native serialized component and one restricted spawn patch. Static validation only; compile and test old saves, new robots, manual renames, reloads and regression in game.

## Alpha.98b - Diagnostic cleanup
- Remove the temporary native skill prefab/live hierarchy dump and its strong screen references. Keep native style acquisition and fallback warnings intact.
- Remove the experimental ChoreConsumer.ChooseChore rescue candidate snapshot patch and its per-consumer string history. Keep the shared logging flag and operational rescue Begin/End reservation release hooks.
- Install the three read-only structural-health trace patches only when VerboseDiagnostics is enabled at startup (settings require restart). Keep repair logic and repair completion logs unchanged.
- Skip the diagnostic-only battery monitor lookup in parked idle animation when verbose logging is disabled. Keep suspension, charging and activity calculations unchanged.
- No changes to save fields, configuration schema, balance, DLC restrictions, navigation, native utility networks, translation or external compatibility. No warning filters. Build and regression tests required; no performance measurements.

## Alpha.98a.fix2 - DLC migration
- Legacy explicit IEntityConfig.GetDlcIds returns null so the native entity loader uses IHasDlcRestrictions; DLC3 remains required for custom batteries.

## Alpha.98a.fix1 - Legacy interface and building category
- Implement IEntityConfig.GetDlcIds explicitly for net48; retain DLC3 restrictions. Runtime warning behavior must be verified against the entity loader.
- Register docking station in Utilities / sanitation using the native SweepBotStation subcategory and PLANSUBCATEGORYSORTING.
- Preserve invalid cartridge tag fix. No warning filters or save changes.

## Alpha.98a - Runtime warning cleanup (first pass)
- Remove obsolete GetDlcIds from the battery config base; retain IHasDlcRestrictions and DLC3 requirement.
- During repair, use installed cartridge status in FleetMenu instead of resolving an invalid desired cartridge tag; repair status remains in Status().
- Building subcategory, external warnings and Flydo Enhanced compatibility remain under investigation. No warning suppression or serialized changes. Local compilation and runtime validation required.

## Alpha.98 - Final consolidation candidate
- Fleet UI: check active hierarchy before periodic refresh; avoid duplicate Electrobank component lookup and LINQ predicate in powered status.
- Dock service: explicitly limit parked-recipient selection to removal/dismantling; remove obsolete staging preference for those services. Prepared repair/installation unchanged.
- Static review only; no game assemblies or .NET compiler available in audit environment. No measured performance claims. Regression, compatibility and profiling checks remain required.
- No new serialized fields, patches, timers, dependencies or balance changes. See accompanying final audit report.

## Alpha.97b - Parking reservation audit
- Count only current live idle instances whose parking entry matches the dock; reject dead robots and stale reservations.
- Reacquire missing prepared-service parking membership; ordinary parking validates existing membership before retaining it.
- Reuse the dock cached service component and one Navigator lookup per prepared-service candidate scan.
- Keep both native navigation checks, power requirements, slot capacity and service priority unchanged. No new timer or save field. Compile and test locally.

## Alpha.97a - Maintenance audit
- Remove unreachable parked-recipient repair branch; pre-staging is the sole reservation path.
- Resolve unique construction recipe mass without temporary LINQ arrays; preserve ambiguity rejection and live recipe lookup.
- Avoid duplicate Health lookup in repair plan; allocate storage snapshot only when foreign items need dropping.
- Report awaiting Flydo after materials arrive, before the robot parks.
- No changes to repair cost, routing, scheduling, serialized fields, skills or UI layout. Local compile and regression tests required.

## Alpha.96e - Repair material pre-staging (experimental)
- Reserve one reachable powered dock per requested robot, stage full material before filtering normal chores, revalidate route and repair plan on existing simulation tick.
- Reserve a parking slot, route to exact service dock, release on invalid request or power loss. Reservations are transient; saved requests rebuild.
- Installation and dismantling remain on the existing parked-recipient workflow.

## Alpha.96d - Repair cancellation and reload validation

- Preserve the existing serialized repair request; dock work and fetch chores are rebuilt by existing simulation updates, not serialized by RDS.
- Prefer staged repair material when selecting a parked recipient, just as staged cartridges were preferred before.
- Log restored requests, service binding and staging release in verbose diagnostics. Display power wait when applicable.
- No changes to skill UI, repair cost, health recovery, power demand or save schema. No additional timer.
- Work progress is not guaranteed to survive reload or blackout; staged material may be released if no eligible parked recipient is available. Material is consumed only on successful completion.
- Validate cancellation before delivery, after delivery and during work; reload in each phase; power loss and dock destruction; concurrent requests. Check material conservation and HP/XP/skills/batteries before and after.

## Alpha.96c4d1 - Compile fixes

Qualifies System.Action to avoid the ONI Action enum; references the game FMODUnity assembly without copying it. Build preflight checks FMODUnity. No changes to rendering or gameplay. Local compilation required.

## Alpha.96c4d - Native prerequisite lines and sounds

Uses native UILineRenderer segments (2/4 thickness), prefab line colors, prerequisite-only hover, non-raycast lines and borders, native hover/click feedback. Preserves the existing progression, elastic scroll, vertical bands and compact fallback. Compile and validate locally; renderer clipping and sounds require in-game tests.

## Alpha.96c4c2 - Vertical tier bands

Restores alternating full-height tier backgrounds across all four columns. Preserves elastic scrolling, native node geometry and all gameplay. Compile and validate locally.

## Alpha.96c4c1 - Elastic skill tree and horizontal category bands

Native Unity ScrollRect elastic movement on the skill tree only; alternating full-width category backgrounds. Native node dimensions and gameplay unchanged.

## Alpha.96c4c - Native skill presentation

Reads native header geometry, sprites, colors, text and materials from the inactive SkillsScreen prefab. No SkillWidget instance is created. Keeps RDS progression and scrollable responsive viewport; existing compact tree is fallback. Connection rendering remains unchanged for the next stage.

## Alpha.96c4b - Native skill UI diagnostics

VerboseDiagnostics only: read-only native skill prefab and live widget snapshots when opening fleet. No native UI instantiation, no tree changes, no timers. Open vanilla Skills first for live sample.

## Alpha.96c3 - Collapsible command sections

Independent individual and collective headers, open on screen show. UI-only state; selection and active maintenance preserved. Collapsing clears unconfirmed destructive actions only. Fixed compact individual button rows; list viewport expands into freed space. No gameplay changes.

## Alpha.96c1 - Compact fleet cards

Each visible Flydo row displays total installed battery charge and structural HP with thin bars; compact independent selection box. Reuses screen refresh; no gameplay changes.

## Alpha.96c - Fleet repair and Locate

Batch repair requests eligible selected Flydos only via SetRepair(true); reports requested, pending and skipped. Individual Locate reuses existing portrait focus. Skills tree remains visible. No changes to repair service, costs or icons.

## Alpha.96b — Structural repair (experimental)

Individual repair uses the existing powered dock service, original recipe material proportional to missing HP, and 60 s proportional technical work. Material is consumed on completion only. Health moves into the profile; existing skill tree remains visible. Batch repair is deferred.

# Alpha.96a - Structural health diagnostics

Read-only HP diagnostics with VerboseDiagnostics enabled. Native Health spawn, HP setter and notifications observed for FetchDrone only. No repair or resource consumption implemented.

## Alpha.95c
- Replaced all 23 PNG and embedded RGBA skill icons using the exact user-uploaded approved sheet.

## Alpha.95b

Replaced all 23 skill icons with the approved tier-colored artwork. No gameplay changes.

# Alpha.95a - Approved skill icon artwork

Replaced all 23 skill PNG and embedded RGBA assets; no gameplay code changed.

## Alpha.95 — Skill audit and evacuation placement

- Align the carried patient to the validated carrier anchor immediately before a normal native Storage.Drop; retain the native drop offset and verify actual safety afterward. Cancellation and emergency cleanup retain their original drop behavior. Log expected, tracked and actual cells. This addresses a plausible cause of Alpha.94 delivery failures, not yet a confirmed runtime fix.
- Count learned skill bits without repeated LINQ enumeration; derive the active mask from SkillCount. Preserve XP thresholds, IDs, prerequisites, migration and balance. No new patch, timer or serialization field.
- Static audit of 23 skill definitions, icon resources, tree topology and rescue estimate call sites. Local build and regression tests required.

## Alpha.94 — Emergency response branch

- Enables skills 19–22: suffocation evacuation eligibility, 2x and 3x dry rescue flight (9 B/s cap), and 5% estimated energy reserve for critical evacuation. Basic response uses normal speed and no acceleration effort surcharge; accelerated response retains 25% effort surcharge. Hospital reserve remains 20%; aquatic priority, safe destination, reservations and human resuscitation remain unchanged.
- Checks eligibility both in candidate selection and chore readiness; reuses native countdown and chore-search notification. Existing rescue begin log reports configured emergency speed and reserve factors. No new patches, timers, save fields, icons or XP changes. Critical rescue does not override physical reachability, energy sufficiency or existing chore priorities. Local compilation and runtime validation required.

## Alpha.93 — Hospital support branch (experimental)

- Four learnable hospital skills IDs 15–18; emergency IDs 19–22 reserved, not learnable. Existing suffocation rescue unchanged.
- Hospital eligibility requires Medical Assistance, including air bed selection and native chore gate. Human eligibility unchanged. Hospital speeds 1/1.5/2x; advanced support removes 25% acceleration effort surcharge. Energy estimation uses corresponding effort with existing 20% reserve and aquatic conservative budget.
- 23 levels, original thresholds 1–20 unchanged, new thresholds 1.25M/1.41M/1.58M. One-time serialized migration refunds retired preview bits 15–19 without changing XP or IDs 0–14. New icons and four-column support tree. No new scheduler or dependency. Compilation and in-game tests required.

## Alpha.90 — Aquatic and fleet audit

- Reuse resolved robot components in wet transition and technical work guards. Keep all movement, productivity, energy, skill and rescue factors unchanged.
- Only scan reachable wet cells for the first-probe diagnostic when VerboseDiagnostics is enabled; always wake chore selection regardless of diagnostic setting.
- Revalidate the complete frozen dismantle selection at confirmation time, before issuing any request. If identity, world or selection changes, cancel the batch; individual ineligibility still skips the robot. Use the existing live registry for selection pruning.
- No new Harmony patches, timer, dependency or save field. Conservative rescue route estimate, external navigation compatibility and future protection/logistics skill effects remain unchanged. Static review only; local compilation and runtime regression tests required.

## Alpha.89d — Red dismantle buttons

- Restore normal Vanilla style for Wake and Hibernate. Apply the existing independent red PLib style to dismantle requests and confirmations, individual and batch. Cancellation keeps normal style. UI only; local build required.

## Alpha.89c — Red wake buttons

- Use a cached independent red PLib color style for individual and batch Wake commands. Preserve native hover, pressed, disabled states and callbacks. Local compilation and visual validation required.

## Alpha.89b — Vanilla-style fleet action buttons

- Use the existing All asteroids PLib PButton skin for batch and individual fleet action commands, preserving the current layout, selection state, eligibility and confirmation callbacks. Disabled actions retain their guard. Destructive action slots retain their red background and warning tooltips. Skill nodes, row selection and cartridge cards retain their existing visual identity.
- UI-only change; no new dependencies, simulation changes, timers or save fields. Local build and visual hover/click validation required.

## Alpha.89a — Fleet multi-selection and batch dismantling

- Separate profile focus from explicit batch checkboxes. Select an asteroid to mark its current live Flydos; deselect individual rows or clear the selection. All asteroids view permits manual selection across worlds but never automatically selects the entire colony.
- Hibernate, wake and dismantle selected Flydos. Dismantling requires a second click, freezes the selected identities and worlds, and calls the existing per-Flydo SetDismantle(true) eligibility and maintenance workflow. Pending requests are not toggled or duplicated. Cancel individual requests through the existing profile action.
- No simulation, save schema, skill or timing changes. New robots are never silently added to the current batch. Selection changes invalidate confirmation. UI-only state.

## Alpha.89 — Aquatic integration and telemetry

- Preserve native movement, power, rescue, work multipliers and skill IDs. Fleet speed displays up to three decimals (0.625 B/s) and tooltip reports learned aquatic mobility separately from active transition speed.
- Share the existing technical work eligibility checks between the work tick and read-only Fleet telemetry. Base value is explicitly marked not applied during ineligible work. No new patch, timer or serialized field.
- Clarify sealing and amphibious operation descriptions in PT/EN. Keep original icons and existing protection/logistics preview behavior; those skills can currently be learned but their effects are not implemented. No changes to their point costs or save bits.
- Static review only; compile and validate locally. Rescue route estimate remains conservative; no path or energy changes.

## Alpha.88b — Aquatic Propulsion II (ID 13)

- Enable ID 13 after Propulsion I, one point; all aquatic skills are now available. Runtime factor requires IDs 10 and 12 before ID 13 can restore configured speed (1.00). Earlier tiers remain 0.25 and 0.60.
- Keep wet transition branch even at factor 1.00, preventing emergency air acceleration in liquids. Existing conservative rescue estimate automatically uses the new factor; no changes to power, work, cargo, grid, or persistent fields.
- Separate diagnostic bits for all nine aquatic/air propulsion combinations. Existing UI shows normal speed at factor 1.00; no new timer or patch. Build and runtime validation required.

## Alpha.88a — Aquatic Propulsion I (ID 12)

- Enable ID 12 after Sealing I, one point. ID 13 remains paused. Wet movement factor is 0.60 with both IDs 10 and 12, otherwise 0.25 for sealed robots. Existing native transition hook and wet detection unchanged; dry flight, work productivity and energy per second unchanged. New factor takes effect on the next transition, not retroactively during an active transition.
- Rescue flight still prioritizes wet movement over emergency acceleration. Conservative rescue energy estimate uses the same learned wet factor, budgeting the whole route at the worse of wet and emergency energy per distance. No path cost or navigation grid changes.
- Fleet reads native active transition speed as before; no UI mutation necessary. Aquatic movement diagnostic reports nativeSpeed and passedSpeed once per aquatic/flight skill combination per spawn. No new patches, timers or serialized fields. Build and in-game validation required.

## Alpha.87c — Aquatic Stabilization (ID 11)

- Enable ID 11 after Amphibious Operation (ID 14), one point. Require Sealing I and Amphibious Operation for the runtime effect, including older saves with ID 11 already learned.
- Shared work factor restores full industrial productivity underwater; dry work and mobility unchanged. Fleet telemetry and accepted work tick diagnostics use the same factor. Separate diagnostic tiers for dry, penalized and stabilized work; no new persistent fields, patches or timers. IDs 12–13 remain paused. Compile and validate in game.

## Alpha.87b_fix1 — Work telemetry

Read-only work telemetry uses the same aquatic predicate and multiplier as the native work hook. Shows base while idle and the expected environmental multiplier during compatible tasks. Actual work tick math is unchanged; verify Industrial work realDt/workDt in game. No new timers, patches or persistent fields.

## Alpha.87b — Amphibious Operation (ID 14)

- Unlock ID 14 for one skill point after Sealing I. IDs 11–13 remain paused. Existing skill bits and prerequisite checks preserved.
- Sealed robots with ID 14 bypass only the RDS dry technical selection, destination and work guards. Native chore, cartridge, navigation and reach rules remain intact.
- Existing StandardWorker work prefix applies industrial multiplier times 0.5 only to supported technical work when the worker cell contains substantial liquid. Dry work, logistics, medical rescue, real-time XP and energy hooks unchanged.
- Diagnostic Industrial work now records submerged=True/False and effective multiplier, once per industrial tier and environment per spawn. Wake native chore search on learning ID 14. No new scheduler or serialized field.
- Fleet work statistic remains the configured industrial multiplier, not live underwater productivity. Compile and validate locally, including floods, cartridge restrictions and save/load.

## Alpha.87a — Aquatic Operations skill tree (layout and prerequisites)

- Rename Environmental Protection to Aquatic Operations (PT: Operações Aquáticas). Keep all 20 serialized skill IDs. ID 11 changes from the paused Sealing II to Aquatic Stabilization; ID 14 remains Amphibious Operation.
- Independent branches: 10 -> 14 -> 11 (work, planned 50% then 100%); 10 -> 12 -> 13 (movement, planned 60% then 100%). No level or research gate added; one point per skill and existing prerequisite checks remain.
- IDs 11–14 remain paused until their effects are implemented. Existing learned bits are preserved; historical learned ID 11 is displayed under its new name, with effect still suspended. Existing custom icons are retained for now, including the old ID 11 artwork.
- Only presentation and prerequisites changed; no runtime work, movement, energy, rescue, or serialization changes. Build and in-game UI validation required.

## Alpha.86b2 — Native reach and dry technical destinations (experimental)

- Preserve live Workable offsets and native obstacle/building filters. LongReach changes the native inverted tables; Diggable, Constructable and Deconstructable consume them on spawn. No dependency, fixed reach, or table mutation added by RDS.
- Technical selection accepts reachable dry approaches even for wet targets. Scope the Navigator.GoTo destination-offset filter to the active technical Flydo chore and matching target cell. The original supplied offsets are filtered, not expanded. The native navigator copies the filtered list. Work guard checks the worker cell, not the target cell. Flooding can still cancel work; native selection is re-evaluated. No timers or save fields added.
- Diagnostic: Environmental dry work route, nativeOffsets/dryOffsets. The supplied WorkChore reference delegates approach to ApproachSubState; exact approach implementation was not supplied. Validate that the native GoTo target matches the work cell, that empty destination lists fail safely, and that no retry loop returns. Compile/test with and without LongReach. No changes to rescue, power or movement.

## Alpha.86b_fix1 — Prevent mixed wet approach retry loops

- Technical chore selection now requires at least one reachable dry approach and rejects any reachable wet approach (including the robot's current cell if it is an approach). Previously the first dry approach allowed native navigation to choose a wet one, causing repeated work cancellation.
- Conservative restriction: mixed reachable dry/wet work sites may be temporarily unavailable to Flydos even if a dry approach exists. Re-evaluated by native chore selection; no permanent blacklist or timer. Native workers and medical/logistics chores unchanged. Keep the existing work guard for floods after selection. No change to movement or energy.
- Compile and test locally; native approach-specific routing remains a potential later refinement.

## Alpha.86b — Aquatic technical work restriction

- Fleet speed units: B/s (PT), T/s (EN); no numeric or telemetry changes.
- Native ChooseChore filters known technical workables with submerged targets or no dry reachable approach. Native StandardWorker.Work guard stops active technical work if the worker or target becomes submerged; no work tick or XP on failed result. Logistics, evacuation and hospital rescue unchanged.
- Substantial liquid threshold matches aquatic movement. Amphibious Operation remains disabled until its planned implementation, including old learned IDs. A mixed dry/wet approach can still be chosen by native navigation and subsequently aborted; approach-specific routing is not changed in this revision.
- No new timers or save fields. Research unlock remains next stage. Compile and validate locally.

## Alpha.85f2c2 - Evacuation safety preview (diagnostic only)

- Based on c1. Native ScaldingMonitor individual damage thresholds in Kelvin; both feet/head destination cells must be within bounds. Missing or invalid thermal profile fails closed. Conservative instantaneous check, not a simulation of thermal averaging or future exposure.
- Living same-world ground rescuers must have a non-defeated Health component and a SuffocationMonitor not currently suffocating or out of breath, in addition to existing tag and reachability checks. This does not guarantee native chore eligibility or path atmosphere safety.
- Same validation for alreadySafe and candidate destinations. New preview fields feetK/headK/minK/maxK, thermalRejected (query rejection count, may include repeated cells across robot profiles), rejectedMedics (additional health/breath/navigation exclusions). Log only changes in status/origin/destination, no scheduler added.
- No transport or reservation, no medical animation patches, no reanimation by Flydo. Delivery-time revalidation and ownership/handoff will be integrated with actual transport. Hospital code unchanged. No new save fields. Compile/test locally.

## Alpha.85f2c1 - Evacuation destination preview (diagnostic only)

- Based on Alpha.85f2a_fix2, no suffocation rescue permission or animation overrides.
- Native SuffocationMonitor.UpdateTimeUntilDeath postfix samples every five native countdown seconds only in diagnostic mode; logs changes, no new scheduler.
- Native SafeResuscitateCellQuery for atmosphere, clearance, floor, and liquid checks; same-world ground reachability from another living non-incapacitated duplicant, native aerial PathFinder from patient, actual Flydo pickup/delivery reachability.
- Already-safe patients report alreadySafe instead of a new destination. No task, transport, reservation or persistent fields added; no medical animation or breath restoration. Temperature and full rescuer qualification, dynamic delivery checks, ownership and handoff remain later work. Source-only; compile and test locally.

## Alpha.85f2a_fix2 - Native hospital auto-assignment fallback (experimental)

- Keep native terrestrial AutoAssignSlot first; only its call within FindAvailableMedicalBed receives an aerial fallback.
- Native PathFinder starts at the patient's cell with Hover, using a live local Flydo navigation profile. Compare first reachable compatible cot per grid; choose minimum native cost. No teleport, timer, save field or global assignment patch.
- Same-world, unassigned, CanAutoAssignTo checks; native Assign commits. No assignment when no route or no usable flight profile. Existing patient-side reach checks and executor preconditions unchanged.
- Diagnostic records: hospital auto assignment hook ready, air assignment result=assigned/noAirRoute/noEligibleBeds/noFlightProfileOrInvalidOrigin, cost, clinic, profiles. Requires in-game compile/test; flight ability profiles are sampled from existing robots, one per grid.

## Alpha.85f2a_fix1 - Hospital diagnostics

Reports native bed assignment and separate pickup/delivery reachability, only with diagnostics enabled and on changes. No intentional change to rescue eligibility. Compile and validate locally.

## d2f_dismantle1e (alpha.85e) — Fleet health telemetry

- Sixth selected-Flydo telemetry card reads native Health, shows current/max HP and a green (>75%), amber (>25%), or red bar. PT/EN labels and tooltip. Missing/invalid health shows unavailable, never synthetic HP.
- Tooltip estimates material recovery and loss using the same unambiguous recipe lookup as final dismantling; recipe is cached for the current panel rebuild, HP follows existing UI refresh. Actual dismantling still checks the recipe again at completion.
- New embedded stat_05 PNG/RGBA medical icon. Existing five cards, skills, navigation and save fields preserved. No new timers, patches or periodic logs. Six-column layout and compilation need local validation.

## d2c_fix1 (alpha.74) — Industrial work telemetry

- Fifth fleet telemetry card shows the configured RDS work multiplier, not a measured task throughput. Existing four cards and 24 icons retained. New stat_04 icon is a processor variant with a small speed arrow.
- Existing native work hook records the original and scaled tick durations after an InProgress/Success result, at most once per robot per tier per spawn. No additional scheduler or serialized fields. This confirms the RDS patch passed scaled time into the native hook, not end-to-end throughput or later third-party patch modifications.
- No change to work multipliers, XP, cargo, batteries, or cartridge logic. Compilation and five-column layout need local validation.

## d2c (alpha.73) — Industrial effects, experimental

- Processing I/II: native StandardWorker work tick scaled to 1.10/1.25 for the existing XP-eligible work types, including at max level. XP uses original simulation seconds. Higher tier replaces lower tier. No new patch target or scheduler. Scaling the native tick may affect other work callbacks; validate task completion and XP in game.
- Hardware I/II: one native CarryAmount multiplier modifier (+50%/+100%), removed before replacement and on cleanup/death; restored on spawn. Other modifiers retained. Actual cargo hauling and interaction with external modifiers require validation; no direct changes to storage capacity.
- Multiprocessing deferred: physical one-slot service and UI unchanged. Other branches remain previews. No new serialized fields or dependencies. Source-only; SDK and game DLLs unavailable here.

## d2b (alpha.72) — Skill acquisition, experimental

- Individual serialized 20-bit skill mask; old saves default to no learned skills. Existing XP and level thresholds untouched. One point per learned skill, including the existing level-one point. Final nodes require both prerequisites. No duplicate purchases, no refund/reset in this release.
- Click available cards to learn; learned cards use the existing learned color, locked cards remain dimmed. Tooltips explain missing points/prerequisites and explicitly state that effects are not implemented. Existing icons and layout unchanged.
- No attribute, power, cargo, navigation, cartridge, rescue or ECO changes. No new timers or dependencies. Skill effects intentionally deferred.
- Source-only package: old binaries and obj/dist removed to prevent accidental installation. Run build.sh locally. No SDK or ONI assemblies available here; compile and runtime/save validation pending.

## d2a_fix2 (alpha.71) — Compact skill tree

- Responsive three-column skill cards, four localized branch headings, tinted prerequisite lines with existing yellow hover, 40-unit cards and 46-unit row pitch. More vertical space for skills; cartridge panel retains independent scrolling. All 24 icons, skills, XP, saves and gameplay unchanged. Small displays retain scrolling. Runtime layout and compilation not verified here.

## d2a_fix1 (alpha.70) — Custom skill and telemetry icons

- 20 unique skill sprites and four independent telemetry sprites, cropped from the approved artwork sheets. 256px PNG masters, 64px bottom-up RGBA resources, transparent outside the frame.
- Skill IDs 00–19 follow UpgradePreview order; stat IDs 00–03 follow battery/cargo/speed/consumption order. No changes to skills, XP, effects, layout, refresh timing or saves. Native fallback retained.
- Red master artwork has paired diagonal stripes at opposite corners; no additional edits to approved designs. Compile and visual validation in-game pending.

## d2a (alpha.69) — 20 levels and 20 preview skills

- Preserves levels 1–15, serialized XP and remainder, and existing XP rates. Adds thresholds 600000, 710000, 830000, 960000, 1100000. Debug max grants level 20 only when native instant build is active.
- Four groups of five preview nodes, with eight scrollable rows and the existing two prerequisites for each final skill. No skill purchase or effects yet. New protection/logistics icons temporarily reuse environmental icons. Environmental preview replaces thermal insulation with aquatic propulsion; cargo insulation is in the fourth branch.
- No new timers, save fields, assets or battery changes. Compilation and gameplay not verified here.

## d1d5c (alpha.68) — Charger visual override (experimental)

- Based on alpha.66, not the diagnostic package. Adds native symbol override controller to the charger prefab; queue/dequeue postfixes apply/remove RDS overrides for electrobank_l and electrobank_s. Uses the depleted model sprite. No energy or timer changes.
- Native small symbol has two frames while RDS source has one; visual fit, frame mapping, restoration and save/load need in-game validation. Compilation not verified here.

## d1d5b_fix2 (alpha.66) — Battery materials

- Model I: copper 10 kg, iron 5 kg, water 5 kg; copper physical element.
- Model II: existing steel/plastic/sulfur recipe; steel physical element.
- Model III: Thermium (TempConductorSolid) 10 kg, niobium 5 kg, super coolant 5 kg; Thermium physical element.
- Both charged and depleted prefabs share their model material. Native Replace preserves source element. No forced migration of existing saved batteries; legacy lead may remain after conversion. Test newly manufactured batteries separately.
- Recipe IDs change for I and III; old queued recipes may be removed. Expected three variants. Energy tree, IDs, capacity, fabrication time, charge, sprites and water behavior unchanged.
- Build and runtime not verified here.

## d1d5b_fix1 (alpha.65) — Energy research unlocks

- Shared research mapping: Acoustics, PrettyGoodConductors, RenewableEnergy.
- Native TechItems.Init postfix adds charged prefab IDs to existing technologies and registers native TechItems with deferred prefab sprites and battery search terms. DLC3 restrictions preserved.
- Recipes retain IDs, materials, timing and energy. No new technologies, timers or save fields. Research unlocks change for models II and III; old saves may need the new technology.
- References: RDS_Research_References (TechItem, Database.TechItems), RDS_Recipe_References (Tech, Database.Techs).
- Build and gameplay not verified in this environment.

## d1d5b (alpha.64) — Native active-battery meter

- Native FetchDroneBaseTrait sets InternalElectroBank.maxAttribute to 120000 J; RobotElectroBankMonitor writes the active battery charge, not the sum of stored batteries.
- Postfix on ElectroBankStorageChange applies one instance-local additive maximum modifier (+60000 / +120000 J) for advanced RDS active batteries. Removes its own modifier on switch to a native battery or no battery. Other modifiers are preserved; with external maximum modifiers the displayed maximum may differ from the nominal model capacity.
- The FleetMenu tooltip remains the total installed energy indicator. Physical Electrobank.Charge, drain, ECO, recipes, save schema and battery IDs are unchanged.
- No new timers or global attribute patches. Existing verbose option logs maximum changes. Runtime ordering of native trait initialization, storage events and optional mod interactions must be verified in game.
- References: RDS_FinalBattery_References (RobotElectroBankMonitor, Klei.AI.AmountInstance, Database.Amounts); RDS_Rescue_References_2 (FetchDroneConfig). KAnim.cs in the new reference archive contains only an ILSpy error; charger artwork deferred.
- Build and gameplay not verified here (no game assemblies or SDK).

## d1d2_fix2 — Native battery Codex

Uses native ELECTROBANKS category. Names contain native Codex links with stable uppercase prefab IDs. Charged entry is generated by Vanilla; empty entry is added once by postfix, using native title, image, description and made/used containers. No energy, recipe, save or sprite changes. Runtime validation pending.

## v0.0.7d1d2_fix1 (alpha.56)

Renames model I to Bateria Portátil Recarregável / Rechargeable Power Bank, including depleted variant and recipe. Internal IDs unchanged. Temporarily disables the misplaced creatures Codex patch pending native Codex references. Capacity logic, sprites and recipes unchanged. Not compiled in the development container.

# d1d1_fix1 — Native recipe material expansion

The original RefinedMetal category was discarded by ComplexRecipeManager.DeriveRecipiesFromSource because it requires concrete prefabs. Provide explicit metal options; native processing removes unavailable DLC materials. Lead remains a separate 5 kg ingredient and is excluded from the alternatives to avoid duplicate ingredient tags. Keep the original station, tech, recipe category and 30 s duration. Startup audit reports generated variants. No changes to sprites or battery mechanics. Compilation and in-game testing pending.

# d1d1 — RDS I experimental

- Dois prefabs: RDSElectrobank1 e RDSElectrobank1Empty; 20 kg, 120 kJ, recarregável, dano de água nativo.
- Receita vazia na Advanced Crafting Table: 10 kg metal refinado + 5 kg chumbo + 5 kg água, 30 s, mesma tecnologia da bateria nativa. A recarga inicial usa o carregador Vanilla.
- Identificação RDS preservada em Electrobank.Replace; filtro nativo BionicIncompatibleBatteries e exclusão nos descarregadores.
- A reserva, resgate, filtros e ECO existentes usam as tags nativas; precisam de validação no jogo, especialmente saves antigos com filtro manual.
- Arte RDS aprovada pelo usuário, KAnim experimental com estrutura idle1/ui baseada na referência Flydo Enhanced. O instalador agora copia anim/.
- Sem mudança da capacidade global; II e III ainda não registradas.
- Compilação e importação KAnim não verificadas neste ambiente (sem DLLs/SDK).

# v0.0.7d1c_fix2 — Activity-specific XP

- Loaded logistics navigation: 1.8 XP/s with up to 20% extra based on actual cargo occupancy, using the same cached cargo source as energy consumption. Empty travel earns zero. Only the existing logistics chore types qualify; native work and navigation awards remain mutually exclusive.
- Mopping/plumbing 2 XP/s; construction/deconstruction/demolition 2.4; ordinary digging 3; hard digging (same hardness >=50 rule as power) 3.6; dock cartridge service 3.6. Future duplicant rescue not implemented.
- Existing level thresholds, serialized XP and remainder, cap, power balance and UI unchanged. No new timers or save fields. Build and gameplay validation required.

## v0.0.7d1c_fix1 — Logistics experience

- Native Navigator.SimEveryTick grants 0.6 XP per simulation second during active FetchAreaChore, FetchChore or MovePickupableChore navigation, including approach to pickup and delivery.
- No XP for idle navigation, dock returns, parked or powerless robots. Excludes native WorkerBase.State.Working to avoid double counting with WorkExperience.
- No new timer, serialized state or changes to energy balance. Existing XP and fractional remainder are retained.
- Native references: Navigator.cs (RDS_Escape_References), FetchChore.cs (RobotDockingStation_Battery_References), MovePickupableChore.cs (RDS_Rescue_References). The complete FetchAreaChore implementation is not available; runtime validation is required. Counts native moving ticks, not stationary handling time. Build and gameplay not verified here.

# v0.0.7d1c — Activity power

Native active-bank drain uses task multipliers (tidy 1.2, construction/demolition 1.3, service 1.4, digging 1.5 or 1.8 for hardness >=50) and up to 20% extra based on cargo occupancy. Parked drain remains zero. The existing RemovePower guard applies the multiplier once, capped at remaining charge; native battery replacement remains intact. The fleet consumption card uses the same calculation, not a measured historical average. No new timer or save fields. Cargo is read from cached native storage; capacity is read from CarryAmount. Hardness threshold and runtime behavior require testing. External mods that also alter drain may interact with this multiplier. No skills or rescue surcharge implemented yet.

## v0.0.7d1b — Read-only individual telemetry

Four cards above the skill tree: active battery, cargo mass / effective CarryAmount, configured Navigator speed, native requested drain rate. Uses the existing visible FleetScreen refresh (0.75 s), no new scheduler, no gameplay or save changes. Speed is configured, not instantaneous. No task-specific debuffs or work efficiency measurement yet. Native vitals panel integration deferred to avoid duplicate rows with Flydo Enhanced. Build/game validation required.

## v0.0.7d1a — Tile escape

One-shot recovery from solid cells using native entombment, construction completion and idle transitions. Adjacent same-world dry exits only, no doors or neutronium; bounded search up to 100 cells per candidate. Existing Flydo Enhanced escape component takes precedence. No periodic timer or save fields. Prevention before construction is deferred; compile and in-game validation required.

# v0.0.7d1 — Active work experience (experimental)

- Award 0.6 XP per simulation second via native StandardWorker.Work for digging, construction, deconstruction, demolition, mopping, conduit emptying and dock cartridge service. No passive XP, no new timer. Exclude failed work, idle/parked, stored and powerless drones; an existing job may finish before hibernation. Transport/fetch travel and future duplicant rescue are not covered by this hook. Rescue rate remains planned for its own implementation.
- Preserve the c0 serialized integer XP field; serialize fractional remainder to avoid losing sub-XP on save/load. Level thresholds and debug max command unchanged. Cap at 500,000; no skills or additional slots yet. UI updates XP text on existing refresh instead of rebuilding the whole screen on every XP change. Level changes still rebuild as required.
- Native references confirm WorkerBase.Work(float), WorkerBase state/result enums and StandardWorker on FetchDroneConfig; concrete StandardWorker implementation was not supplied. Compile/runtime validation required, especially tick semantics and XP timing. No actual benchmark yet.

# v0.0.7c4_fix2 — Maintenance fallback during outages

- Maintenance gate requires a reachable powered dock with a free or own reserved slot. No available service slot: normal chores remain eligible, and normal idle parking (including unpowered docks) is allowed after the usual delay. An existing valid parking reservation can be retained. Powered service is preferred when a slot becomes available.
- Power loss releases the local service chore and staged physical cartridges, but preserves the saved robot request and installed items. The existing one-second simulation callback retries routing. Work restarts after interruption; no progress persistence. Hibernation unchanged. No new timers, components or save fields.
- Static checks only. Actual power-state transitions, native idle navigation, competition for slots and chore wake-up require in-game testing. A moving robot is re-routed at native idle transitions, not forcibly stopped mid-path.

# v0.0.7c4_fix1 — Powered maintenance routing

- Cartridge service selects only reachable, dry, same-world powered docks using the existing native service power predicate. Normal parking and hibernation are unchanged. Requests remain pending if no powered dock is reachable; ordinary chores remain available then. Existing parked robots can relocate to another powered dock when available; an existing unpowered reservation may be retained while already parked if no alternative has capacity. No new service or cartridge delivery begins without power. Existing interrupted service can resume at the same dock; moving to another dock restarts work and releases staged items via existing cleanup.
- No new timers or save fields. Static validation only; compile and in-game power/network navigation tests pending. A dock can lose power while en route; routing is re-evaluated at existing idle transitions, not by a new continuous navigation cancellation loop.

# v0.0.7c4 — Cartridge capability integration (experimental)

- Derive a runtime flags mask from all physically installed supported cartridges. Immutable snapshots separate digging, building and plumbing perk domains. Advanced cartridges include basic permissions; duplicate cartridges do not stack the +5 attribute bonus. Downgrading an advanced cartridge interrupts matching current work so native preconditions can re-evaluate.
- No new timers, persistent fields, components or slot capacity changes. Existing physical single-slot maintenance, inventory, UI, animation fallbacks, hibernation and debug XP unchanged. Multi-slot maintenance/UI and item selection remain for d3; this is only capability groundwork.
- Existing animation fallback reviewed; no new unverified contexts added. BuildingTuning warning investigated: native BuildingTuning/ModUtil source is absent from supplied references, so registration remains unchanged pending exact API confirmation.
- Static checks only; compile, runtime and large-scale performance validation pending.

# v0.0.7c3 — Tidying cartridge (experimental)

- Booster_Tidy1 enables native Moppable and EmptyConduitWorkable tasks only. Native CanDoPlumbing perk is read from cartridge data; no missile permission, general machine operation, disinfection or toilet work. No Strength/Athletics bonus to avoid overlap with progression.
- Reuses immutable slot snapshot, native precondition wrappers and storage events; no new timers, components or save fields. Slot removal stops these tasks. Existing external slot delegation preserved.
- Mopping animation uses native build multitool with BuildSplashId for this mod's qualified drones, based on supplied Flydo Enhanced source. EmptyConduitWorkable animation not verified.
- Native Moppable and EmptyConduitWorkable sources unavailable; compile and runtime verification pending. Test standalone before combining capability mods.

# v0.0.7c2_fix1 — Demolition animation fallback

- Fix missing drone multitool context 0xEB43A9F5 (demolish) by extending the existing dig fallback to use the native build animation only when the requested context is missing. Matches the supplied Flydo Enhanced reference. No new timers, permissions or save fields. Compile and runtime validation pending.

# v0.0.7c2 — Construction and mechatronics (experimental)

- Construction and Op2 enable native Constructable, Deconstructable and Demolishable tasks; +5 Construction, no Athletics. Op2 includes Construction perks plus native advanced power/conveyor perks. Native preconditions are adapted only for these workables.
- Op2 may perform this mod's dock cartridge service, never on itself. Same 30/20 seconds, dock power and 120 W demand; no general machine operation permission. Qualification is checked at acceptance and completion. Existing normal/bionic qualification unchanged.
- Reuses immutable slot snapshot and storage change events; no new timers/components/save fields. ECO verbose samples respect VerboseDiagnostics now.
- Experimental: native Constructable/Deconstructable/Demolishable/WorkChore sources unavailable; types and permission adapters corroborated by supplied Flydo Enhanced source. Actual construction, demolition, animation, service scheduling and power require in-game verification. No compile available here. No compatibility guarantee with other mods granting these abilities.

# v0.0.7c1 — Digging cartridges (experimental)

- Installed Dig1 enables native Dig group and grants its native material perks; Dig2 includes Dig1 plus native Dig2 perks (DLC-aware). No unobtanium grant unless native cartridge data provides it.
- +5 Digging attribute for either cartridge; no Athletics bonus in this stage (flight speed is reserved for progression). Native material permissions are read from UpgradesData. No level prerequisite, extra slots or automatic learning.
- Slot change, spawn and completion update permissions; no new simulation timer. Worker-thread skill precondition reads cached perk array only. Existing maintenance and hibernation gates remain. No dock required after installation.
- External Flydo Enhanced slot is left to its owner. Other mod combinations and actual Diggable runtime behavior require testing. Native animations fallback to build if absent; no ore bin or automatic collection.
- Build and game validation pending. Native Diggable and MultitoolController source not available; fallback signature based on supplied Flydo Enhanced reference.

# v0.0.7c0 — Debug progression preparation

- Existing and new Flydos start at level 1, zero XP and one unspent point. XP is serialized in the existing BoosterInstallation component; no new simulation callbacks.
- Enable actual Debug instant-build (Ctrl+F4); a Level 15 (Debug) button appears in the selected Flydo XP row. Grants 500,000 XP and 15 unspent points. Action rechecks debug at click time. No automatic grant, no sandbox-only detection, no dependency on DebugInstant charging setting.
- Disabling instant-build hides the command; XP remains saved. Use a separate test save. No XP accrual, learning, effects, extra slots or cartridge abilities yet. Existing tree remains a preview. Compile and runtime tests pending.

# v0.0.7b14b_fix2 — Asteroid list controls

- Independent expand/collapse button per asteroid group; UI-only state retained while the screen instance exists. Counts and collective command scope still include collapsed robots.
- Selected asteroid uses a distinct blue background and explicit Selected label; clicking its selection area again clears the filter. Selection and collapse use separate hit areas.
- No gameplay, save fields or simulation changes. Compile and in-game layout pending.

# v0.0.7b14b_fix1 — Fleet command layout

- Move collective hibernation commands into a fixed panel below the asteroid filter in the left column. Reserve space above the scroll viewport; separate asteroid name and counters from buttons. No gameplay, save or simulation changes. Runtime layout and compile remain unverified.

# v0.0.7b14b — Asteroid fleet hibernation commands

- Select an asteroid by clicking its group header in the fleet list. Hibernate all / Wake all apply only to that explicit filter; the all-asteroids view has no batch action.
- One-shot batch uses the existing individual hibernation rules; skips ineligible robots, leaves matching requests unchanged, and wakes pending requests even without a dock. No global command, no automatic retries for skipped robots, no off-dock hibernation.
- Header distinguishes active (no sleep request), parked hibernating, and pending requests. Last batch counts are logged and shown in command tooltips. No new simulation timers, components, save fields or persistent events.
- Compile and in-game tests pending; no SDK/game DLLs here.

# v0.0.7b14a — Dock hibernation

- Individual Hibernate/Wake command in fleet profile. Serialized request; finish current work, reuse existing native idle return and chore selection gate. No new component or timer.
- Hibernating robots retain the existing parked battery suspension and ECO charging; no new battery logic. If no reachable dock remains, the request stays pending and normal chores are allowed until a dock is reachable again. Full docks may delay parking. Emergency exclusions are unchanged.
- Maintenance and hibernation requests are mutually exclusive via the command paths. Wake before requesting cartridge installation/removal. Existing equipment is preserved. Wake notifies native chore search immediately and once on the existing simulation tick.
- No XP system exists yet. Runtime compile, save/load, emergency handling, and performance require testing. No manual off-dock hibernation or collective commands yet.

# v0.0.7b13d — Maintenance performance audit, first pass

- Idle docks select from their existing parking reservations instead of scanning and sorting the entire robot fleet. Existing staged-item preference and instance-ID ordering retained.
- Robots without pending maintenance skip maintenance storage, navigation and dock checks; the existing completion wake still runs. Pending requests and all battery/rescue tick rates are unchanged.
- Stock checks build the installed-item exclusion set once per query rather than once per inventory item. Native Fabricate is accessed directly; skill qualification avoids a captured LINQ predicate.
- Frequent maintenance retry/filter and ECO demand log messages are disabled by default. Set `VerboseDiagnostics` to `true` in config.json while the game is closed to restore them. Important service commits and warnings remain logged.
- Completion callback logging now happens after the existing transaction guard. This does not fix or identify the source of duplicate native callbacks; no additional item mutation is introduced.
- No new simulation callbacks, permanent event handlers, save fields, or gameplay features. Timings, power, storage identifiers and qualification policy remain unchanged.
- See AUDIT_b13d.md for reviewed paths and outstanding work. No SDK/game DLLs available here; compile, runtime regression, save/load progress, and comparative profiling remain unverified.

# v0.0.7b13c — Technical cartridge removal

- Reuses the existing dock service, Fabricate chore, native skill/perk qualification and 120 W demand. Removal takes 20 seconds; installation remains 30 seconds.
- Removal does not request delivery. The original physical cartridge stays installed until qualified completion, then native Storage.Drop releases it. Cancellation preserves the installed item. One operation per dock.
- No additional periodic callbacks. Pending removal is already serialized; work progress across save/load is not guaranteed. Runtime compilation, outage/resume, cancellation and destruction behavior require testing.

# v0.0.7b13b2_fix6 — Native booster perk qualification

- Accept existing mastered technical skills OR native technical perks granted by Booster_Op1 and Booster_Op2, using MinionResume.HasPerk for eligibility and completion.
- Keep native Fabricate restrictions, power, timing and delivery unchanged. Runtime compatibility remains to be tested.

# v0.0.7b13b2_fix5 — Independent technical qualifications

- Based on fix4, preserving its completion UI refresh and chore wake-up changes (not yet validated in game).
- Accept any mastered skill independently: Technicals1 OR Technicals2 OR Engineering1. Validate each ID against the live database, without tier or prerequisite checks. Missing IDs do not qualify; no valid IDs blocks work safely.
- Use the same OR predicate for chore eligibility and completion, and update the precondition description and log.
- Bionic compatibility is expected for skills exposed by MinionResume.HasMasteredSkill. Booster-only perks and native Fabricate restrictions are not yet verified; no speculative bypass of native preconditions.
- No changes to delivery, work duration, power, storage, parking, or ECO. Compilation and runtime checks pending.

# v0.0.7b13b2_fix4 — Completion feedback polish

- Based on player-approved fix3 (18/18 checks); reported delay of 5–10 seconds when idle after installation.
- On successful physical transfer, request fleet UI refresh on the next UI update instead of waiting for the regular 0.75-second polling interval. Keep scroll/selection handling unchanged.
- Keep the immediate native chore notification and issue one follow-up on the next robot simulation tick, only if no new maintenance request is pending. Do not force movement or release idle parking reservations.
- Log the Workable completion callback and committed slot state to distinguish native work completion latency from UI or chore wake-up latency.
- No change to delivery, qualifications, power, work duration, removal, ECO or storage. Actual cause of reported delay is not yet confirmed. Compile and runtime validation pending.

# v0.0.7b13b2_fix3 — Correct live skill IDs

- Corrects Technical1/Technical2 to Technicals1/Technicals2, confirmed by the player log. Retains the minimum tier and prerequisite checks, Fabricate chore and fail-closed behavior.
- Engineering1 remains eligible through the minimum learned skill in the native progression.
- No changes to delivery, power, work duration, or cancellation. Compilation and installation runtime tests pending.

# v0.0.7b13b2_fix2 — Explicit technical qualification

- Improved Tinkering (Technical1) is the minimum learned skill; Electrical Engineering (Technical2) is also accepted when the live database confirms its prerequisite. No CraftingTable perk discovery is required. Runtime skill IDs are validated; fail closed if missing.
- Native Fabricate chore with custom learned-skill precondition and completion validation. Fabrication animation/settings remain optional.
- Retains powered installation (120 W, 30 s), physical delivery, ECO, and previous cancellation behavior. Adds one diagnostic on waiting for power per continuous wait.
- Removal not implemented yet. Compilation and runtime tests pending; skill ID and tier validation must be confirmed in game.

# v0.0.7b13b2_fix1 — Powered technical installation

- Installation requires a connected, wired, powered and operational dock. Physical delivery remains independent of power.
- Native operational WorkChore and completion guard; loss of power releases the job without explicitly resetting Workable progress. Native interruption behavior must be tested.
- Shared ECO power controller adds 120 W while an installation chore has a driver (including approach if native driver is assigned before work). No separate EnergyConsumer; debug battery charging does not bypass service power.
- Removal is not implemented yet; apply the same power requirement to its future 20-second work chore.
- No SDK/game assemblies here; compilation and blackout behavior pending.

# v0.0.7b13b2 — Experimental technical installation

- Based on b13b1_fix2 (physical delivery confirmed by player, including Flydo).
- Adds one native WorkChore per dock after physical delivery. 30 seconds base Workable, native qualification resolved from CraftingTable prefab; fail closed if unavailable. Duplicants only until functional engineering boosters exist.
- Uses native Storage.Transfer on successful completion with recipient/parked/qualification checks. Cancellation releases staged material as before; installed item stays independent of dock.
- Cartridge supply uses Fetch instead of PowerFetch; this change requires regression testing. Battery delivery unchanged.
- Native work animation/attribute converter are best-effort copied from fabrication Workable. Work progress across reload not implemented; native interruption behavior requires testing.
- Removal, hibernation, transport and functional skill effects not implemented in this release.
- Roadmap: b13c technical removal (20s); b13d safety/persistence; b14a dock hibernation with remote wake; b14b optional off-dock technician-only shutdown/reactivation; b14c group controls; c functional cartridges; d XP and abilities independent of dock; j packing/reactivation; k rocket logistics. No direct duplicant teleporter integration.
- No SDK/game DLLs available here; compilation and in-game behavior unverified.

# v0.0.7b13b1_fix2 — Temporary maintenance delivery

- No permanent cartridge stock or global capacity option. One physical staging request per dock, using the existing storage ID for migration.
- Native ManualDeliveryKG uses Building fetch category, minimum 1 kg and actual cartridge unit mass as target; PowerFetch retained for comparison.
- Cancellation or invalid recipient releases staged items onto the floor on next simulation tick. No installation yet. Native Storage handles destruction.
- Runtime compilation and delivery validation pending.

# v0.0.7b11_fix2 — Compact cartridge layout

- Group slots beside the localized title and assigned count; size in canvas units and shrink to fit narrow panels.
- Limit cartridge cards to 180 canvas units wide and 150–220 high, with smaller icon region. Preserve independent scrolling, native labels, stock gating and all delivery logic.
- Compilation and runtime visual validation pending.

# v0.0.7b11_fix1 — Unity Transform compile fix

- Access fleet row children through GameObject.transform at both call sites (CS1061). No behavior changes.
- Runtime compilation and validation pending.

# v0.0.7b11 — Stock admission and fleet sidebar

- Block zero-stock requests in both UI and backend; logical pending count reduces available stock on each asteroid. Not an exclusive physical reservation; native delivery still owns fetch allocation.
- Legacy pending requests are checked once after five simulation ticks with world inventory available; unsupported stock requests cancel. Already installed items and newly admitted requests are preserved. Legacy requests whose stock is not visible during migration may require reassignment.
- Move the cartridge slots toward the left/center of the header, separate title and counts; keep hover and removal behavior.
- Rebuild profile with portrait, centered points and XP placeholders, status and locate; full-width selectable fleet rows. No actual XP or energy percentage added.
- Keep canvas scaling, scrollbars, native item localization and all unrelated systems.
- Runtime compilation and visual testing required.

# v0.0.7b10 — Native UI polish (preview)

- Recursive hover highlights of prerequisite nodes and wires.
- Four independent functional scrollbars; adaptive cartridge columns.
- Native SkillsScreen stock labels, assigned-slot strings, item descriptions and assignment summaries.
- Localized BIONICBOOSTERSLOTS and CARRYAMOUNT attribute names resolved at display time; fallbacks if unavailable.
- No XP or skill acquisition yet: insufficient-points warnings are deferred until actual progression exists.
- Existing physical assignment, pending requests, and single functional slot unchanged.
- Native tooltip key discovery for prerequisites is best effort; fallback wording is used if no matching parameterless field is found.
- Runtime compilation and visual validation required.

# v0.0.7b9 — Cartridge assignment in slot

- Show requested cartridge immediately in the slot, desaturated while pending, with assigned count and pending status. Physical delivery remains required.
- Click the occupied/pending slot to eject/cancel; remove separate action buttons. Native tooltip explains the action.
- Requests without stock remain pending using the existing saved fetch request. No synthetic items, inventory reservation or new slots are introduced.
- Retains b8 native localized names and +2 slot preview. Runtime validation pending.

# v0.0.7b8 — Native cartridge names and three-slot preview

- Use Assets.GetPrefab(tag).GetProperName(), matching vanilla SkillsScreen, instead of manual names; fallback to tag if unavailable. IDs and physical delivery unchanged.
- Multiprocessing preview now grants +2 cartridge slots (one initial + two future = three total). Show two locked slots; current physical limit remains one until progression is implemented.
- No changes to XP, skill effects, storage capacity, battery or rescue logic. In-game compilation and text layout validation pending.

# v0.0.7b7 — Native-style fullscreen refinement (experimental)

- Removes the custom Close button; retains native ManagementMenu Escape and tab navigation. No zoom.
- Reads native SkillsScreen prefab text, node dimensions and row pitch when available, with safe defaults in canvas units. Scrollable tree and responsive outer anchors; rebuilds on canvas size changes.
- Hover tooltips show effects and missing prerequisites, without point cost or separate description panel.
- Attempts to resolve native bionic skill sprites from matching skill resources; falls back to existing vanilla booster sprites if unavailable. No new textures.
- Preview only; learned magenta color is defined but not displayed until actual progression exists. No XP or gameplay changes.
- Compilation, tooltip behavior, sprite resolution and scaling in ONI require player validation.

# v0.0.7b6 — Fullscreen management and draggable tree (experimental)

- Uses the validated b5 overlay host, with edge-to-edge layout and native navigation kept above the fleet surface where they share a parent. Different canvas hierarchies retain a 48-unit navigation strip.
- Registers fleet state through ManagementMenu.IsFullscreenUIActive; does not instantiate or alter native research or skills data.
- Locks camera control while shown and restores the previous state on hide.
- Tree viewport supports horizontal and vertical left-mouse dragging; minimum diagram 1100 x 420 UI units. Preserves scroll position when refreshing. No zoom in this iteration.
- Progression is still a preview; no changes to battery, booster, rescue or docking logic.
- Requires in-game testing of tab visibility, camera restoration, drag, and screen transitions.

# v0.0.7b5 — Skills-inspired fleet layout (experimental)

- Keeps the ScreenSpaceOverlay registration and diagnostics of b4_fix1.
- Left 28%: selected robot icon, battery status, future XP/level placeholders and scrollable fleet grouped by world.
- Upper right 57%: all 15 preview nodes, actual drawn prerequisite connections, selected-node description. No purchases or effects.
- Lower right 43%: five supported physical booster cards with native prefab sprites, local stock counts, native slot icons, existing request/eject/cancel methods. A second slot remains locked. Zero stock does not prevent requesting future physical delivery.
- Local inventory counts are indicative, not reserved availability. No new gameplay, persistence, XP, reset or debug features.
- Validation: source review, archive integrity and shell syntax only. Compilation and layout in ONI remain untested; most skill icons and native portrait rendering are deferred.

# v0.0.7b4 — Upgrade tree UI preview (experimental)

Based on b3, not yet player-validated. Adds a separate read-only 15-node upgrade preview with three groups, prerequisites and proposed attributes, and scrollable details. No XP, point spending, resets, debug tools or attribute changes. Physical booster operations unchanged. UI layout and compilation require in-game verification.

# v0.0.7b3 — Fleet layout correction (experimental)

Uses the Skills management container, ignores parent layout sizing, separates header and counters, reserves fixed margins for scrollable list, and selects the first visible robot automatically. No changes to booster delivery or simulation. Requires in-game verification.

# Robot Docking Station v0.0.7b2 — Skills-inspired fleet layout (experimental)

Replaces pagination with a scrollable fleet grouped by asteroid, native world names/colors/icons, optional world filter and separate booster detail panel. Retains existing ManagementMenu registration and physical booster logic. Uses a separate UI rather than instantiating SkillsScreen, which depends on duplicant identities. Mouse wheel and scaling need in-game validation. No gameplay changes.

# Robot Docking Station v0.0.7b1 — Experimental fleet management screen

Adds a native ManagementMenu tab with a paginated fleet list, physical booster controls and native locate/select. Monitoring remains available without a dock. Per-asteroid delivery rules remain unchanged. Individual menu retains a single shortcut when registration succeeds, otherwise original controls remain. No new skills or attributes. Compilation and in-game UI validation required.

# Robot Docking Station v0.0.7b — Physical booster installation (experimental)

Based on v0.0.7a, whose gameplay validation is still pending. Dock moved to Utilities, without changing its ID or research. Adds a dedicated physical booster storage (25 kg) and one requested booster per Flydo through native fetch chores. Five verified vanilla IDs supported. No skill, movement, water or cargo bonus yet. A completed dock on the same asteroid is required to request or resume delivery. Removing the last dock pauses the request without ejecting the installed item. Removing a booster returns the actual item. Pending selection is serialized and native delivery is rebuilt on load. An Enhanced storage with its known ID suppresses RDS requests; this is a preliminary guard, not a complete compatibility guarantee. Temporary individual menu actions will be consolidated later. Test with other mods disabled first. No game DLLs available for compilation in the packaging environment.

# Robot Docking Station v0.0.7a — Configurable battery quantities
Base: v0.0.6d_fix1 (42/42 player tests; zero compiler warnings).

- Independent global settings: target batteries per Flydo (1–100, default 2) and physical spare batteries per dock (1–100, default 5; old settings inherit previous parking capacity on migration). Restart required.
- Preventive supply adds at most one individual fully charged compatible bank per dock update per parked robot, checks actual storage free mass, and protects all installed banks against absorption during transfer. Unknown installed stacks are skipped. Native deliveries are unchanged and may exceed the target; reducing the target never ejects installed batteries. Rescue reservations remain protected.
- No changes to ECO, native storage capacity, rescue, parking or individual filters. No new dependencies.
- Booster cartridges and inter-mod compatibility changes are not implemented in this release.
- Compilation and gameplay validation pending. Test 1, 2, 5, 10 and 100 targets gradually in a disposable save.

---
Historical notes below apply to earlier versions.

# v0.0.6d — Global rescue settings / Configurações globais de resgate

Base: v0.0.6c. Options (restart required): rescue enabled (true), initial wait 30 s (10–120), pending order timeout 180 s (60–600), cooldown 60 s (0–300), prefer rechargeable (true). Times are simulation seconds. Disabled rescue cancels only owned pending orders; native transport in progress is left intact until unloaded. Local recovery and preventive supply remain available. Old per-save preference fields are retained for serialization compatibility but no longer determine preference; the global JSON setting applies to every save, default true. Battery type filters remain per save. No changes to native transport, ECO, parking or suspension. Diagnostic stays Debug-only. No new dock buttons.

# Robot Docking Station v0.0.6a — Diagnóstico de resgate
Base exclusiva: v0.0.5f (38/38 testes do jogador).

- Observação somente leitura de cada Flydo a cada segundo de simulação.
- Confirma ausência de energia em todas as baterias internas e estado nativo NoElectroBank. Exclui robôs mortos ou armazenados.
- Classifica Local (zona existente), Remote (doca no mesmo mundo fora da zona), NoDock (nenhuma doca no mesmo mundo). Não verifica caminhos, estoque ou filtros para resgate remoto.
- Registra transições envolvendo estados descarregados em RescueScan. Botão Diagnóstico de resgate (log) em qualquer doca gera RescueReport com totais de toda a colônia e localização dos descarregados. IDs são temporários da sessão.
- Não modifica tarefas, consumo, estoque, filtros, estacionamento ou recuperação local. Não cria entrega remota nem transporta robôs. Sem persistência adicional: diagnóstico reconstruído ao carregar.
- Instalação: extraia em ~/Projetos, entre em RobotDockingStation_v0.0.6a e execute chmod +x build.sh e ./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods".
- Compilação e comportamento no jogo pendentes.

---
## Histórico das versões anteriores
# Robot Docking Station v0.0.5e — Política global de baterias
Base exclusiva: v0.0.5d ECO Rebase (14/14 testes do jogador). ECO e estacionamento inalterados.

## Instalação
Extraia em ~/Projetos, entre em RobotDockingStation_v0.0.5e e execute `chmod +x build.sh` e `./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"`. Faça backup do save.

## Política de baterias
- Selecione tipos no painel de filtro nativo de qualquer doca. A política é compartilhada por toda a colônia (incluindo outros mundos), salva em componente do SaveGame. O botão de liberar todas restaura o padrão dinâmico.
- Novos Flydos sem seleção começam em Automático; os antigos com seleção não vazia migram para Personalizado. Não é possível distinguir um filtro antigo vazio intencional de um nunca configurado.
- O botão Bateria alterna Automático / Personalizado / Qualquer compatível. Editar o filtro nativo ativa Personalizado. A seleção personalizada é preservada entre modos. Sem docas, Automático permite todos os tipos compatíveis.
- A política restringe a reposição da reserva da doca. Estoque incompatível é devolvido ao chão, sem destruir baterias. Baterias instaladas são preservadas.
- A preferência global por recarregáveis controla a transferência direta da reserva; não modifica a escolha do transporte Vanilla. Modos individuais não tornam uma bateria proibida disponível na reserva global, mas podem recebê-la pelo transporte Vanilla.
- Tipos são descobertos pelos prefabs registrados com ChargedPortableBattery e Electrobank; a UI nativa pode exigir descoberta de recursos. Após seleção explícita, novos tipos precisam ser autorizados manualmente ou usando liberar todas.
- Abastecimento preventivo da segunda bateria ainda não implementado.

## Validação
ZIP e script verificáveis; compilação e persistência real do componente SaveGame precisam ser testadas no jogo. As referências fornecidas não incluem SaveGame.cs.

---
## Histórico da base ECO
# Robot Docking Station v0.0.5d — ECO Multibaterias (base D original)
Base: v0.0.5d original, sem fix1/fix2.

## Instalação
Feche o ONI, extraia o ZIP em ~/Projetos, entre em RobotDockingStation_v0.0.5e e execute `chmod +x build.sh` e `./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"`. Teste em cópia do save. O instalador preserva as configurações existentes.

## Funcionamento
- Reserva física de uma bateria por vaga, sem consumo elétrico de armazenamento. Estoque privado e reposição por transporte nativo, como na v0.0.5c.
- A doca identifica pedidos nativos de bateria e atende Flydos sem bateria na própria área (célula de estacionamento e duas células imediatamente abaixo, na mesma coluna e mundo). Não envia robôs nem recupera Flydos distantes.
- Instala somente uma unidade física totalmente carregada e permitida pelo filtro nativo do Flydo. Não cria energia, não cria baterias nem remove baterias instaladas. O esgotamento e descarte são responsabilidade do jogo, inclusive dos patches do Flydo Enhanced.
- Usa Storage.Transfer sem bloquear eventos para ativar a lógica nativa de atualização da bateria e recuperação. Cancela a entrega pendente do robô antes da transferência e verifica novamente as condições.
- Preferência por recarregáveis ativada por padrão, com fallback para outra bateria compatível. Botão individual alterna entre preferência e qualquer compatível; não muda o filtro nem o estoque. Estado serializado e copiado entre docas.
- Após transferência, o estoque solicita reposição nativa. A substituição não exige conexão elétrica. Estacionamento e opções globais permanecem inalterados.

## Testes
1. Compile e instale, abra uma cópia do save anterior; confirme opções, estoque e botão de preferência.
2. Encha uma doca com baterias. Para isolar a substituição, coloque um Flydo sem bateria na célula de estacionamento ou diretamente abaixo e aguarde o pedido nativo. Confirme que sai exatamente uma bateria do estoque, entra uma no robô e ele volta a funcionar. Se o Debug estiver ligado, desative a recarga instantânea para testar corretamente.
3. Teste bateria original, descartável e Flydo Enhanced; teste preferência, fallback e filtro que proíbe o tipo disponível. Teste sem eletricidade, estoque vazio e reposição posterior, reserva desativada e robô distante.
4. Teste dois robôs solicitando a última bateria, duas docas, entrega nativa concorrente e save/load. Confirme que nenhum objeto é duplicado ou perdido. Teste bateria instalada com carga restante: a doca não deve trocá-la (entrega original do jogo continua independente).
5. Verifique regressões de estacionamento, suspensão, ECO proporcional, Debug, limites, cópia de configuração, armazenamento e desconstrução.

## Limitações
Não compilado contra DLLs do ONI neste ambiente. O aviso CS0618 anterior permanece. A recuperação depende de o pedido nativo ser emitido e de a máquina de estados reconhecer os eventos de armazenamento; precisa ser validada no jogo. Pilhas com mais de uma unidade ficam armazenadas mas não são usadas automaticamente nesta versão, para evitar divisão incorreta de objetos de terceiros. Baterias ainda instaladas, mesmo com carga zero, não são removidas manualmente; a doca aguarda a remoção nativa. Não implementa resgate remoto nem a nova política de filtros coletivos/individuais. A preferência usa a ordem do estoque quando não houver preferência por recarregáveis. A opção de reserva continua a controlar a substituição.

## ECO multibaterias
- Recarga normal: uma bateria recarregável por atualização de 200 ms, priorizando a ativa até o limite da doca. Depois passa para a reserva interna. Ignora descartáveis.
- Mantém potência por robô e atualiza o indicador apenas quando carrega a bateria ativa. Debug instantâneo contempla todas as recarregáveis elegíveis.
- O abastecimento preventivo de segunda bateria não foi implementado; BatteryReplacement permanece idêntico ao D original.
- Testar primeira descartável e segunda recarregável, duas recarregáveis, limite parcial, potência e regressões da substituição original.

## v0.0.5e1 pre1
- Comando coletivo na doca: Todos os Flydos: Automático.
- Preserva seleções personalizadas e inclui robôs descarregados.
- O botão individual anterior permanece até a integração da caixa no painel nativo.
- Sem alteração no ECO, estacionamento ou reserva.
- Ação imediata, sem diálogo de confirmação nesta prévia.

### v0.0.5e1
- Native Flydo filter: adds Automatic beside the collection-only row, with manual selection still available. Unchecking Automatic retains the visible filter. Existing Any mode is displayed as manual (all compatible).
- Dock action sets all registered Flydos to Automatic, including powerless robots. Immediate action, no confirmation dialog yet.
- No dock: checkbox disabled; the existing automatic fallback remains all compatible. Rebuilding a dock restores synchronization.
- Native UI integration uses a cloned MultiToggle row; if initialization fails, the legacy mode button is enabled as a fallback. Test in game required.

## v0.0.5f — Abastecimento preventivo / Preventive supply

- Base: v0.0.5e1. Ativado por padrão por doca; opção individual persistente e copiável.
- Flydo estacionado com uma bateria física ativa recebe uma segunda unidade compatível, totalmente carregada, se houver estoque.
- Flydo sem bateria mantém recuperação local anterior; segunda unidade somente após estacionar.
- Não altera 21 kg do transporte Vanilla nem capacidade do Storage. Sem recarga ou consumo elétrico adicional.
- Não divide pilhas desconhecidas: somente unidades individuais são transferidas. Respeita Somente coleta na reposição preventiva.
- Não impõe limite global ao transporte Vanilla; a doca não acrescenta baterias acima de duas.
- ECO e filtros permanecem intactos. Compilação e testes no jogo pendentes.


## v0.0.6b — experimental native rescue
After 30 simulation seconds without a battery, a remote Flydo can receive a native Movable relocation order to a compatible stocked dock if a powered Flydo can currently reach both endpoints. No remote battery withdrawal, no chore precondition patch, no forced worker. Existing moves are respected. The native task may be executed by a duplicant; actual Flydo execution and transport mass need in-game validation. No stock reservation or timeout for a pending native task yet. Manual cancellation may be followed by a new automatic attempt after 30 seconds. Diagnostics button requires Ctrl+F4; redundant allow-all button removed. Global rechargeable preference remains per colony.

## 0.0.6c experimental
Logical reservation of individual physical batteries, native proxy ownership tracking, 180 s grounded timeout and 60 s cooldown plus normal 30 s detection delay. Saved references; no remote transfer. In-flight orders are left to native transport until unloaded. Existing orders from older versions are treated as manual.

## v0.0.6d_fix1

- Atualiza as duas inscrições CopySettings para Subscribe(int, Action<object, object>, object).
- Remove dois campos serializados não utilizados da antiga preferência de baterias; a opção global permanece intacta.
- Sem mudanças intencionais de comportamento. Validar compilação e cópia de configurações em saves existentes.

## v0.0.7b2_fix1
- Added the UnityEngine.UIModule reference required by Canvas.ForceUpdateCanvases and checked it in build.sh. No gameplay or UI logic changes.

## v0.0.7b4_fix1
Use the native overlay canvas instead of the skills container; log registration, native toggle, opening and refresh exceptions. Read-only upgrade preview unchanged. Runtime testing required.

## v0.0.7b12
- 15 custom 64x64 skill sprites extracted from the approved concept sheet, embedded as RGBA in the DLL; PNG source copies in src/Icons. Native fallback if loading fails.
- Alternating vertical tree bands; final nodes aligned with upper branch; both prerequisites retained. Alternating booster card column backgrounds.
- Planned progression cap: 15 points / 15 levels. XP and acquisition are not implemented in this preview. No gameplay changes.

## v0.0.7b13a — Maintenance routing preview
Physical installation/removal deliberately paused. Requests persist; ordinary jobs filtered at idle boundary; existing parking routes to dock without normal 30-second delay. Click slot to cancel. Existing cartridges remain installed. Worker chores follow in b13b/b13c.

## v0.0.7b13a_fix1
- Filter new chore candidates while maintenance is pending, including during current work; preserve current chore, idle and death. Native survival guards remain.
- Shorten native idle scheduling to 0.5s when a reachable dock is available and the robot is not parked.
- Log maintenance transitions and first filtered candidate batch. Physical installation/removal remain disabled in this routing test.

## v0.0.7b13a_fix2 — Maintenance idle dispatch
- Track native idle loop/move entry; on the existing 1-second simulation tick, dispatch a pending maintenance robot from idle loop through native IdleStates.GoMove, bypassing an already scheduled idle movement timer. Preserve ordinary 30-second parking and current chores.
- Keep fix1 filter and 0.5-second idle callback as fallback. No physical installation or removal yet. Runtime compilation and timing tests pending.

## v0.0.7b13a_fix3 — Maintenance chore wake-up
Preserve idle priority-class candidates as well as the Idle chore type. Notify the native choreRulesChanged delegate on cancellation and gate changes; retry notification once per simulation second while maintenance is pending with no current chore. Normalize diagnostic robot IDs. No physical installation or removal in this test build. Runtime validation required.

## v0.0.7b13b1 — Physical dock booster inventory (experimental)
- Separate Storage ID RDSDockBoosterStorage, public item removal enabled, native contents UI.
- Global BoosterCapacity defaults to 10, range 1–100; independent of battery reserve. Capacity is a native kg budget plus a unit limit on this mod's own fetch orders.
- Parked installation requests trigger one native RepairFetch per dock at a time, one unit per order, only when local stock is below parked demand. No anticipatory stocking.
- Cancelled requests stop outstanding fetches; delivered stock remains in the dock. No installation or removal completion yet.
- Native retrieval by other workers, UI display of both storages, and save migration require in-game verification. No exclusive physical reservations yet; stock may be retrieved by competing native chores. Smart dock selection and timed work are later steps.
- Existing battery reserve is selected explicitly by storage ID, and parking/maintenance gate remain unchanged.

## v0.0.7b13b1_fix1 — Native delivery diagnostic
Second ManualDeliveryKG explicitly bound to booster Storage, with the same PowerFetch baseline as batteries (temporary diagnostic, not final Supply categorization). Battery delivery is selected by storage reference. Combined dock status shows booster units and pending demand. No manual filter, installation, exclusive reservation or smart dock selection yet. Configuration UI unchanged; log reports effective booster capacity. Game compilation and logistics validation required.

### d1d2_fix3 (alpha.58)
Import STRINGS in RdsElectrobank.cs and RdsBatteryCodex.cs to resolve CS0103 for UI. No behavioral changes.

### d1d3 (alpha.59)
- Adds Sealed (180 kJ) and High-Density (240 kJ) power banks with charged/empty prefabs, approved KAnim assets, localized names and native Codex entries.
- Recipes: 10 kg steel + 5 kg polypropylene + 5 kg sulfur (60 s); 10 kg aluminum + 5 kg niobium + 5 kg super coolant (90 s). Output is one empty 20 kg bank. All three temporarily inherit the native Acoustics tech pending d1d5 balancing.
- Native conversion preserves model; newly charged advanced banks initialize at model capacity. Water damage skipped only for charged models 2 and 3. Bionic/discharger exclusions extended to all three.
- No new periodic timers. Charger progress uses existing normalized meter (450/600 s). Existing ECO and fleet capacity patches retained.
- Test in Sandbox: recipe registration, six Codex links, charged spawn, empty-to-full conversion, save/reload of partially discharged advanced banks, actual energy usage, native robot meter, ECO/reserve/rescue. Native meter and low-charge thresholds are not yet modified; full integration is d1d4. Charger display art deferred to d1d5.
- Source/static archive checks only; local game compilation and runtime validation required.

### d1d3_fix1 (alpha.60)
- Manufacture one fully charged RDS bank per recipe (120/180/240 kJ), per user preference. Native rechargeable Electrobank recipe in the supplied reference actually outputs EmptyElectrobank; this is an intentional RDS-specific balance change.
- Recipe ingredients, mass, fabrication time, tech and battery prefab IDs unchanged. Recipe IDs change with their output: existing queued orders for the former empty-output recipes may need to be recreated.
- Recipe title, sprite and startup audit now refer to charged output. Native Codex made/used generation automatically associates recipes with charged pages; empty entries remain.
- Capacity patches, serialized charge, animations, reserve/rescue and inventory behavior unchanged. No new timers.
- Static verification only; compile and test fabrication, energy, and save/reload in game. Sandbox deletion/inventory regression remains under investigation for d1d4.

### d1d4 (alpha.61) — integration audit, mixed banks
- Advanced RDS active bank: native low-charge threshold uses its capacity, with total installed charge as before. Vanilla and RDS I retain native threshold.
- Fleet active battery card tooltip shows active model and total installed energy/capacity.
- Existing ECO, reserve and rescue paths already use individual charge/full status and physical prefab tags. No new timers or global inventory patches.
- Defensive guards for destroyed ECO targets and dead pending battery requests. These do not establish or fix the Sandbox inventory incident.
- Native AmountInstance max/display still requires its own reference; do not write unknown max APIs.
- Runtime checks and compilation pending.

### d1d5a (alpha.62) — battery research progression
- Model I retains the native rechargeable battery research (Acoustics); model II uses Plastics; model III uses Catalytics (Supermaterial Refinery). All IDs verified in supplied Database.Techs.cs. Missing tech falls back to the native recipe unlock with a warning.
- Recipe IDs, materials, charge, times, sprites and Codex IDs unchanged.
- Removed obsolete GetDlcIds from the RDS entity config, following supplied ElectrobankConfig.cs. Required DLC3 restriction remains.
- No new timers or energy patches. Native meter and charger symbol overrides deferred until references are available. Research tree icons are not added; recipe gates use requiredTech.
- Static verification only: compile and test each unlock in a non-debug test save.

## v0.0.7d2c1 (alpha.75) — Multiprocessamento
- Skill 4 unlocks three physical cartridges in the existing RDS storage. No new storage component; old single-cartridge saves retain their item.
- One maintenance request per robot at a time. Installation uses the next free display position; removing a cartridge compacts the display. Duplicate tags are rejected. Different tiers are allowed, with existing non-stacking permission logic.
- Removal target is saved as a Tag; old pending removal uses the first installed cartridge. Native delivery, technical qualification, dock power and physical transfer/drop remain unchanged.
- Existing permission snapshots combine the cartridges; no new periodic update or Harmony patch. External slot owner still takes precedence.
- Requires in-game validation of migration, storage capacity, removal and cancellation, power loss, death, multiple docks and combined permissions. Not compiled in this environment.

## v0.0.7d2d (alpha.76) — Energia e mobilidade
- IDs 5/6/9: ECO consumption multipliers 0.85/0.70/0.50, highest tier replaces lower tiers. Existing activity and cargo surcharges remain multiplicative. Applied only in existing installed-bank discharge guard; parked suspension takes precedence; dock charging unchanged.
- IDs 7/8: Navigator.defaultSpeed multiplied by 1.25/1.50 at spawn and skill acquisition; runtime-only baseline restored before changing tiers and on cleanup/death if still owned. Actual movement and external navigation overrides require testing; late external writes may override the bonus.
- Fleet consumption estimate includes efficiency; flight telemetry displays configured Navigator speed. No new timers, Harmony patches, save fields, icons or dependencies.
- Mobility drain logs first requested discharge per tier per spawn (before native method, not measured battery delta); Mobility speed logs configured speed changes. Compile and runtime testing pending.


## v0.0.7d2e_reset (alpha.81) — Reinício ambiental

Base Alpha.76, sem patches ambientais, grade adicional ou troca de navegação. IDs 10–14 temporariamente bloqueados para novas aquisições; bits aprendidos e pontos gastos mantidos. Descrições PT/EN mostram a progressão planejada 25/40/60/80/100%, sem efeito ativo. Vedação I futuramente libera transporte e Operação Anfíbia libera trabalho autorizado por cartuchos. Testar em cópia de save, preferencialmente anterior à grade RDS. Não modificar o Flydo Enhanced.


## v0.0.7d2e_sealing1a (alpha.82) — Vedação I, parte A
Base: alpha.81. Apenas ID 10 reativado no ramo ambiental. Proteção individual contra morte por afogamento via DrowningMonitor.canDrownToDeath, aplicada na aquisição e no spawn. Não altera fuga, navegação, tarefas, velocidade ou proteção externa. IDs 11–14 permanecem bloqueados para aquisição; bits e pontos anteriores preservados. Sem novos campos serializados ou temporizadores. Um patch OnSpawn reaproveitado da alpha.77. Testar sem Flydo Enhanced em cópia do save; confirmar sobrevivência, ativação imediata e Save/Load. Navegação e transporte aquático são etapas futuras.


## Alpha.83 — Vedação I, parte B (experimental)
Base Alpha.82. Grade exclusiva, capacidade calculada antes da alocação, troca durante a partida após conclusão da busca assíncrona. Sem alteração de velocidade. Diagnóstico wetReachable registra células líquidas alcançáveis no primeiro resultado. Estado de afogamento/submersão suprimido somente na grade RDS ativa. Flydo Enhanced preservado. Não usar em save principal: restrição de trabalhos submersos ainda não implementada. Compilação e teste no ONI pendentes.

## Alpha.84 — sealing1b_fix1
Fix stale ECO charge requests after sandbox destruction. Requests retain the Unity owner and validate owner, parking and current monitor before charging. Both debug and normal charging use the same guard. No navigation or skill changes. Runtime validation pending.

## Alpha.85a — Dismantle request only
- Fleet action with two-click confirmation, cancel, serialized request, existing powered maintenance return and chore selection.
- Existing cartridge service excludes dismantling requests; no physical operation, resource recovery, or destruction yet. Existing maintenance routing permits normal chores while waiting for a reachable powered slot; already parked dismantle requests hold during blackout.
- Next stages: 60 s base duplicant operation, HP-proportional fabrication material recovery, original battery charge and cartridges, native removal.
- Cancellation resumes normal work (does not restore former hibernation). External cartridge slots excluded until integration is verified.

## Alpha.85b — Dismantle physical work test
- Reuses native Fabricate work chore and technical qualification, duplicant only for dismantle. 60 s base work; existing 120 W service demand. No material delivery, recovery or destruction.
- Completion is serialized once per request; robot stays parked until cancellation. Cancel and request again to repeat. Incomplete work restarts on loss of power or save/load, as service work is runtime-only. Existing cartouche behavior unchanged. Compile and runtime verification pending.

## Alpha.85c — Dismantling recovery preview
Read-only diagnostics at completion of the existing 60 s operation. Native Health, PrimaryElement, Deconstructable, matching single-input inherited-material Flydo recipes, installed batteries, cartridges and transport storage. Ambiguous material recovery is reported, never guessed. No resource spawning or destruction. Previously completed test requests must be cancelled and requested again. Before release, reduce verbose RDS diagnostics using the existing VerboseDiagnostics option and appropriate native debug/sandbox checks; keep actionable warnings and errors.

## Alpha.85d — Final dismantling (experimental)
- Requires new explicit request: all older pending/completed test requests remain on hold until cancelled and requested again.
- Reuses powered technical Fabricate work (60 s base). Resolves one unambiguous native material recipe and current Health fraction; unknown inputs hold safely with no resources returned.
- Spawns structural ore once via native Substance.SpawnResource and invokes native DeleteObject, whose Storage queue-destroy event drops original batteries, cartridges and cargo. No cloned inventory.
- Persistent commit guard prevents automatic retry/cancellation after finalization begins. If native finalization fails, restore a backup save; do not manually retry. No transactional rollback is claimed.
- Detailed recovery preview uses VerboseDiagnostics or instant-build debug; warnings/errors remain visible. General log cleanup is still planned.
- Not compiled or game-tested in this environment. Test with backup save first.

### Alpha.85f1 — Duplicant rescue diagnostics
Read-only native RescueIncapacitatedChore candidate diagnostics before/after maintenance selection, failed precondition IDs, and native Begin/End. Enabled only with VerboseDiagnostics or instant build; unchanged candidate states are suppressed. No new timers, rescue orders, hospital reservations or speed changes. Native suffocation/medical definitions still need inspection before implementing new rescue behavior. Keep Alpha.85e as rollback.

### Alpha.85f2a — Native hospital rescue, aerial access (experimental)
- Preserve native bed assignment, pickup distance, transport, animations, and completion.
- Redirect only the initial and waiting-for-pickup patient clinic reach checks. Vanilla ground success remains unchanged. Otherwise require a live, powered, non-service RDS Flydo in the same world with reach to the patient cell and clinic approach.
- Add a native chore precondition for reaching the assigned clinic, using immutable approach-cell data and native path costs. No fake path, new timer, or global navigation patch.
- Fail closed if the two native IL call sites cannot be identified. Diagnostic logs report hook installation and hospital chore creation; candidate diagnostics recognize both rescue types.
- Not included: suffocation rescue changes, new bed selection/reservations, emergency speed, maintenance preemption. Native assignment still selects the bed. Test ground and aerial rescues before proceeding.

### Alpha.85f2c3 (experimental)
- Separate Flydo-only evacuation chore; native human resuscitation remains unchanged except for per-patient active evacuation exclusion.
- Native pickup/place and storage/drop; no medical success or breath restoration. One pending/active evacuation per patient. Destination revalidation and bounded replanning at arrival. Safe current cell blocks new evacuation.
- If no safe replacement exists or the chore fails, native storage release is a safety fallback, not a successful evacuation. Save/load during transport, robot destruction, and cancellation need in-game validation. Thermal/medic rejection edge cases remain pending.

### Alpha.85f2c3_fix2
- Revert warning suppression; expose the chore type publicly like native RescueIncapacitatedChore, keeping its constructor internal. Public state fields remain owned by the native reflection initializer. Explicitly verify all 12 state/target fields before wiring transitions. No explicit null initialization, manual state construction, or warning suppression.
- Build and native initialization must be verified in-game. No transport logic changes.

### Alpha.85f2c3_fix3
- Match hospital rescue pickup: Chattable approach, patient pickup animation, guarded storage on pickup exit.
- Verify actual storage membership and transform parent; validate predicted and actual release cells instead of requiring identical robot/patient cell.
- Reject stale chores and reserve each robot for one patient. Replan from robot cell during transport.
- No warning suppression, no medical animation on robot. Runtime validation pending.

### Alpha.85f2c3_fix4
- Queue native patient carry_loop after confirmed pickup (hospital carried-state equivalent).
- Predict delivery from carrier navigation anchor instead of animated patient transform; keep native drop and check actual cell.
- Exclude failed destinations within the current task when replanning.
- No changes to hospital rescue or place animation.

### Alpha.85f3a (experimental)
Evacuation selection ranks native pickup plus delivery cost, then installed battery charge, then instance ID. A viable pending reservation is retained. Empty batteries and dismantle requests are excluded. Aquatic eligibility remains native navigation-grid based. No energy-to-distance estimate yet; hospital selection unchanged.

### Alpha.85f3b (experimental)
- Rescue activity: 5 XP/s using native powered update; no fixed reward.
- Native looping Hover transitions: 3x speed, capped at 9 for native baseline <=9; preserve externally higher baseline, no global speed mutation.
- Movement power: actual speed ratio x1.25; existing cargo and energy efficiency retained. Swim transitions unchanged.
- Evacuation initial selection uses conservative weighted route cost proxy, 5 s handling, 20% cargo allowance and 20% energy margin. Recheck waiting reservation; active reroute not blocked by estimate. Hospital selection unchanged until f3c.
- Compile/runtime not verified outside game; especially transition speed, powered tick XP, and conservative estimate.

### Alpha.85f3c (experimental) — Hospital worker selection

- Keep native clinic assignment (including manual assignment and existing aerial fallback), native human eligibility, and native patient transport. Add main-thread robot-only admission to native hospital chore.
- Compare pickup native navigation cost plus native PathFinder cost from victim to an assigned clinic approach cell; use Alpha.85f3b conservative energy estimate, charge tie-break then instance ID. Reject invalid routes, depleted batteries, dock return, dismantle, other active rescues and cross-type pending reservations. No battery swap or measured ETA.
- Keep a viable pending winner; release on native Begin/End or invalidation. Native in-progress rescue is not reassigned. Cross-type pending reservations use weak robot keys; no new scheduler or save fields. Human rescuers remain eligible through existing native preconditions.
- Diagnostic hospital selection result=reserved/noEligibleRobot, pickupCost, deliveryCost, totalCost, chargeJ, requiredJ, energyRejected. Existing flight, XP and power unchanged. No modification to bed choice policy. Source-only; compile/test locally, including contention, low energy and interrupted routes.

### Alpha.85f5 (experimental) — Rescue lifecycle and save/load

- Native suffocation task End/replacement invalidates only its own custom evacuation. Dead robot cancels its custom rescue, freeing patient and reservation through existing End; prevent late pickup during termination. Native hospital task remains responsible for its own active transport.
- Both reservation tables use weak keys; clear robot reservations on death/cleanup. Hospital plan registered at construction. No new scheduler or save fields. Scene cleanup does not explicitly cancel robot transport or drop cargo; native storage owns destruction/unloading.
- Restore native incapacitate_loop after custom release for a living still-suffocating patient. Preserve native medical recovery and death.
- Vanilla FetchDroneConfig transport Storage.dropOnLoad=true and Storage.Deserialize calls Drop. No custom resume/teleport or save mutation: loaded patient is released and native tasks should reconstruct a fresh plan. This is a source-derived expectation, not a verified runtime result. Test both rescue types before pickup and while carrying, death, deletion, cancellation, reload across colonies, and normal cargo/battery behavior.
- Source-only; compile and validate in game. Existing power, XP, speed and selection unchanged.

### Alpha.85f6 (experimental) — Rescue final optimization

- Fresh hospital and evacuation selection skips delivery searches when pickup alone exceeds the best eligible complete route. Native delivery costs are nonnegative; equality remains eligible for charge and instance-ID tie-break. Pending reservations are fully revalidated; no cross-update cache or timer. `routePruned` counts skipped candidates; energy/thermal rejections describe evaluated candidates only.
- Candidate diagnostics omit initial empty reports and repeated alternating rejected snapshots. Actual begin/end/delivery events and selected rescue reports retain existing logging.
- Energy, speed, XP, bed assignment, transport, save/load and persistent data unchanged. Source-only; compile and test locally. No measured performance claim.

### Alpha.86a (experimental) — Initial aquatic movement penalty

- Sealing I retains native Hover navigation, but looping displacement transitions touching substantial liquid use 25% of the supplied speed. Includes entry/exit transitions and external navigation on sealed RDS Flydos. No permanent speed mutation. Wet movement takes precedence over emergency flight acceleration.
- Battery power calculation unchanged; slower travel therefore consumes more energy per distance. For sealed robots the rescue estimate conservatively assumes the entire weighted route could be wet (4x normal distance energy); this may reject otherwise feasible dry routes. No measured wet-route fraction yet.
- Existing skill IDs and saves preserved. Higher environmental skills remain paused. Research requirements and underwater work restrictions deferred to separate validation steps. No new timers or persistent fields. Compile and test locally.


### Alpha.86a1 — Live fleet speed telemetry

- Fleet speed card reads native ActiveTransition.speed for active looping displacement, shows signed temporary percentage relative to configured Navigator speed, green for buff and orange-red for debuff. When idle, explicitly shows configured speed rather than stale transition data. Tooltip includes configured RDS mobility skill bonus and active transition value.
- Uses existing 0.75 s visible UI refresh. No new timer, patch, save field, movement or battery changes. Transition speed is not measured physical displacement, and brief transitions can be missed. Compile and validate layout locally.


### Alpha.96c2 - Compact individual action buttons

- Reduce individual action row height and transfer six percent of fleet panel height to the list. Preserve portrait, XP, energy summary, fleet rows and service behavior. Compile and verify layout locally.

## Alpha.97a1
Cartridge installation uses the existing exclusive pre-delivery dock reservation and waits for a complete physical cartridge before dispatch. Removal and dismantle retain their existing flow. Existing stock admission retained. Runtime tests pending.

## Alpha.98a.fix2
EntityConfigManager selects the legacy DLC path only for a non-null GetDlcIds result. Return null explicitly for net48 and retain IHasDlcRestrictions.GetRequiredDlcIds returning DLC3. No warning filtering, save or balance changes. Compile and validate locally.

## Alpha.111b — Physical parking and maintenance destinations (phase 1)
- 148 candidate observations in Alpha.111a: all valid, dry, non-solid, same world and reachable (3 docks, 15 robots).
- Existing 6x4 dock: normal ECO destination (-1,-1), maintenance-ready destination (+1,-1), relative to original shared Target. Native navigation and arrival required. Other dock sizes retain old target.
- Maintenance checks now require physical service cell; ECO/battery/rescue retain general parked checks. Rescue delivery keeps its original target.
- Render offsets compensate actual movement. The 30s blackout hold retains the physical service cell, with its existing ECO visual pose; no local physical transfer during the hold in this phase. Queue of maintenance-ready robots retains existing shared reservation behavior; exclusive physical recipient and physical blackout transfer are deferred.
- No new scheduling, serialization fields, assets, changes to item transaction or service timer. Compile and in-game tests pending.

## Alpha.111c — Exclusive physical maintenance bay and blackout transfer
- Alpha.111b log: 65 physical arrival observations, all at assigned cells; 5 installation and 7 removal commits. Five visual service poses occurred on ECO before arrival; fixed by deriving resting alignment from the physical bay.
- Service cell admission is exclusive across live idle reservations (including inbound and departing Flydos) and existing service recipient. Busy powered docks can queue regular no-material maintenance requests in ECO; other powered free bays take precedence. Material requests still reserve and stage first.
- Once the previous 30s grace has actually armed, dispatch the reserved recipient to ECO via native IdleStates transition, without dropping materials or relinquishing the recipient. Grace validity during movement is limited to the same live reservation and the three-cell corridor; blocked ECO leaves the recipient on the service cell. On restored power return to the reserved service bay, require physical arrival before creating another chore. A second outage before return does not arm a fresh grace. On expiry release using the prior transaction path.
- Maintenance artwork follows physical dock bay instead of recipient status. No new animation assets, timers, persistent fields or transaction changes. Compile/runtime validation needed.

## Alpha.111c.fix1 — Duplicant-only dock operators
- Keep all five existing cartridges, tags, installed items, slots, native construction perks and advanced conveyor construction permissions. No balance or save migration.
- All RDS dock maintenance tasks (installation, removal, repair, reset, dismantle) require qualified duplicants, including bionic duplicants. Remove Flydo maintenance admission from the concrete WorkChore permission, technical precondition and worker start/completion guards. Retain the mechatronics construction perk domain, rename its internal helper to clarify purpose.
- Alpha.111c sample: 15 installations, 49 dock arrivals, no mod exceptions in submitted excerpt. No power-grace events in excerpt; grace recovery/expiry still require validation.
- Future backlog after physical capacity and virtual queue: investigate native bionic cartridge selection UX; request a replacement for occupied slot, leave current physical cartridge installed until new one arrives and commit both operations in one dock service with interruption-safe transaction, no duplicate items. Do not remove Mechatronics or change slot capacity before review.
- No changes to routing, power grace, work duration or animation. Compile and runtime tests pending.

## Alpha.111d — Independent ECO and maintenance capacity
- Existing configurable ECO capacity remains unchanged; one exclusive service lease is separate. Prepared reservation no longer consumes an ECO slot, and non-material service routing does not need a free ECO slot.
- Grace transfer temporarily uses the ECO physical area while retaining the service lease. After completion/expiry it may convert to ordinary ECO only if there is capacity; no ordinary parked Flydo is displaced. If full, the former service robot follows the native idle/work route or another available dock.
- Only ordinary ECO leases participate in configured ECO charging power; the maintenance recipient retains parked suspension but does not add a sixth charging load. Separate maintenance watts unchanged.
- Existing native idle reservations and simulation callbacks reused; runtime-only flags, no new save data/timers. Verbose DockBayRoute now reports lease type, ecoReserved and serviceReserved. Waiting queue remains Alpha.111c physical behavior until virtual queue stage.
- Source and package checks only; compile and validate full ECO plus one service, interruption and expiry in game.

## Alpha.111e — Shared maintenance admission
- All five service types use the existing exclusive dock recipient and a runtime-only FIFO pending list per asteroid. New requests join immediately when eligible; saved requests rejoin on existing robot ticks. Cancellation, death, cleanup, and world changes remove or update membership. No additional saved fields.
- A free powered dock's existing 1000ms callback examines at most one pending candidate; uses the robot's current native navigation cost to select the nearest reachable free powered service bay in the same world. An unreachable candidate rotates to the end so it cannot block the others. No new timer, repeated pending-robot path search, duplicant scan, or physical waiting queue. Existing reservation reachability checks still run; this is not a measured performance benchmark.
- Repair and cartridge installation keep physical advance delivery, the exact dock/recipient lease, and do not dispatch until matching material is physically present. Removal, dismantle and reset use the same lease without requesting material. A reserved robot finishes its current task; queued robots can continue normal work or use regular ECO parking. Once reserved, no periodic reassignment by distance; only existing invalidation/power rules release the lease. A released still-valid request rejoins the tail.
- Preserve 5 configurable independent ECO places plus one service bay, 30s armed power-loss grace, native worker cancellation, qualified duplicant-only service, all five cartridges, construction perks, animations, and physical resource commits. A reset awaiting native navigation restoration retains its parked bay until finalization.
- Test: mixed services across two powered docks; fill ECO independently; inaccessible head; cancel queued and reserved requests; deliver one physical item; power loss before arrival and after arrival; save/load; no Flydo as operator. Source/package checks only; compilation and in-game behavior pending.

## Alpha.111e.fix1 — Preserve the armed blackout lease during local transfer
- Submitted Alpha.111e trace: 15 distinct removal completions, 21 reservations, 30 queue admissions, two physical cartridge deliveries; no exception/assert in the excerpt. All five observed armed power grace periods invalidated immediately after local ECO dispatch.
- Keep the exact dock recipient/backlink as the runtime authority during the already-armed hold. Validate actual position in the three-cell service/ECO corridor, same world, recipient request, staged material and robot eligibility; do not depend on a transient native idle entry or Idle tag for that hold. Initial arming and work/commit still require actual parked service arrival. Reattach native idle entry at the same dock on movement. No changes to pending list, delivery transaction, 30s timer, assets or save schema.
- Add invalidation details to diagnose remaining grace failures. Validate power cut <30s and >30s in game, including full ECO and installation with staged cartridge. Source/package validation only; compile and runtime still pending.

## Alpha.111e.fix2 — Include native vertical step in the armed local grace envelope
- Fix1 runtime trace: all four grace invalidations report idleTag=True, idleObserved=True, material still received, but local=False. On both docks the physical cell is exactly 636 less than the original service cell (124757 -> 124121; 124780 -> 124144), consistent with a one-row descent during local Hover navigation.
- Extend only the already-armed grace/recovery position check from the three horizontal cells to their immediately lower three cells. Keep same-world, usable-cell and robot eligibility checks, exact recipient and request, actual material, and the original 30s timer. No grace for inbound remote requests. No authorization to operate/commit anywhere except actual service bay. No changes to routing, queue, assets, work permissions, or saves.
- Add grid width and usable-cell flag to invalidation logs to verify the interpretation if another issue appears. Compile and runtime confirmation pending.

## Alpha.112a — One-service cartridge replacement
- Stable base Alpha.111e.fix2: submitted log confirmed six armed blackouts, three recoveries, three expirations, no premature invalidation or exception in excerpt.
- Investigated reference SkillsScreen.cs: vanilla separates assigned booster from physically installed booster, unassigns by slot then assigns an available concrete component. RDS keeps its existing shared dock reservation and physical delivery instead of attaching the bionic monitor to Flydos.
- Select an occupied cartridge in the fleet screen; a temporary UI-only selection offers Remove, Cancel, or selecting another available cartridge. Draft alone never schedules physical removal, so a technician cannot finish removal while the player is deciding. Clicking a replacement assigns the outgoing tag and incoming desired tag in the existing saved fields; the occupied slot shows the incoming icon faded and the tooltip names both. Count is unchanged. Duplicate types are still forbidden. Only one request per Flydo.
- Existing installation queue, inventory stock budget, staged delivery and 30s blackout hold apply to replacements. The dock snapshots both tags. Old physical cartridge and permissions remain until actual qualified duplicant work completes. One 50 simulation-second base task (sum of existing removal 20s and install 30s). At completion, temporarily expand only the robot's native storage capacity inside the synchronous transfer/drop callback; transfer incoming real item first and verify it moved, then eject outgoing original to the ground. Restore capacity and recalculate permissions. Native failure rolls back the incoming physical item to staging, or drops it if that transfer fails; inconsistent ownership cancels instead of automatically retrying. No spawning/cloning. Physical rollback caveat: if native drop itself fails, inspect diagnostics and storage.
- User selection is not saved; confirmed requests reuse desired/removalTag without new fields. Older ordinary requests are unchanged. Do not downgrade a save with a pending replacement to an older mod that doesn't understand it.
- Test single slot and full three slots; no stock; cancel before arrival and during operation; blackout <30 and >30; save/load confirmed request; inspect actual old/new item count and perks, ordinary installation/removal regression. Source/package verification only, compile and game testing pending.

## Alpha.112b — Maintenance animation, first pass (v0.0.8e_anim1)
Return to Alpha.112a; do not integrate the separate Alpha.113a audit changes yet.
- Retain the original 6x4 artwork, lever animation, native operator interaction, and native robot graphic obtained at runtime (not copied into the mod). A new original procedural pose for the temporary graphics-only Flydo responds to the actual dock pre/loop animation. Lower 0.12 cells as the arm deploys, sway up to 0.10 cells and tilt up to 5 degrees in the loop, change height by up to 0.07 cells. Return towards the native parked pose in the last two remaining work units. Interruption restores the real Flydo immediately using the existing cleanup. No extra gameplay delay or changed work time.
- Motion reads native animation elapsed time and frame rate. LateUpdate exists only on the visual child while actively displayed, with a small transform write threshold. No permanent new simulation callback or independent timer. Keep native parked pose, actual battery symbol and current physical Flydo. This is a first choreography, not a new Flydo sprite sheet or articulated robot model.
- Body remains in existing layer; proxy now BuildingFront; arm TransferArm, both behind native Move. If graphics-only proxy cannot be initialized, the real Flydo remains visible; arm may then be behind it, rather than in front of passing duplicants. Native layer sorting requires runtime visual validation.
- Use the same visual only after authorized operator start on installation/replacement, removal, repair, reset and dismantle, provided the native parked pose is eligible. This extends visuals only, not maintenance capability. No work authorization, save schema, material transaction, grace, navigation, charging or timing changes.
- Reuse existing synchronous cleanup on completion, cancellation, release and destruction; existing ECO reconciliation also checks active visual ownership. Graphics errors restore the actual recipient. Still no new saved fields or Harmony patches.
- Static validation only. The locally extracted native sources confirm GetElapsedTime, numFrames, frameRate, Rotation in degrees and the named SceneLayers. No local compiler/game libraries; verify compilation, z order, animation contact and pause/speed behavior in game. The current lever position and operator interaction remain unchanged; arrival/exit and per-service distinct tools/effects are future passes.

Tests: installation and replacement; watch both pre and loop at 1x, 2x and 3x; pause and resume; verify body/arm/operator occlusion with a different duplicant passing; verify icon and no duplicate Flydo; test repair/removal/reset/dismantle; disable power during working, restore, expire 30s; cancel, save/load, and deconstruct. Inspect MaintenancePose, MaintenanceVisual, DockVisual, power grace and service completion. The 6x4 dock does not require rebuilding.

## Alpha.112c — Temporary native animation viewer (v0.0.8e_animview1)
Base Alpha.112b unchanged except one development component attached to completed docks.
User's local asset inventory verified 27 clips at 30 FPS in StreamingAssets/dlc3_bundle, zero extraction warnings. No extracted native files included. The viewer references swoopy_bot_kanim at runtime and enumerates the current game's actual clips, so it is not hard-coded to that list.
- Select a 6x4 dock with open space above it (three free cells above top is recommended); no power, materials, research interaction or real Flydo is required. Use "Visualizar animações do Flydo". A graphical child appears above the dock at a slightly enlarged 1.35x scale. Only one preview at once: opening elsewhere removes the previous one.
- Select previous/next clip with wraparound; play/replay, cycle speed 1x/0.25x/0.5x/2x, toggle loop or single playback. Previous/next frame uses native paused playback and positioning. Re-select dock if menu labels do not update on this game build. Keep game running at 1x for consistent viewing; native animation time may also follow pause/game speed.
- Logs include AnimationPreview opened, clip name/index/frames/FPS/speed/loop, frame index and closed. No simulation timer, no Harmony patch, no saved fields, no copied native assets, no robot prefab instantiation, no inventory or chore. Closure or dock cleanup destroys graphical child. Preview is independent of actual maintenance visual and does not start a service or change power state.
- This is a temporary development build, with viewer buttons available on the dock without toggling debug or sandbox. Later remove it from release configuration. The existing Alpha.112b animation work remains experimental and unchanged.
- Verify compilation locally, open preview, check 27 clips, speed and single/loop modes, frame stepping, no actual Flydo added, closing and opening on another dock, save/load and deconstruction. If no preview appears check Player.log. Native render registration and menu Refresh/paused frame positioning must be validated in-game; no game assembly or compiler locally.

## Alpha.112d — Native shutdown and awakening choreography (v0.0.8e_anim2)
- Base Alpha.112c. The temporary animation viewer is detached from the dock (source remains for development). No game assets or user screenshots added to the package.
- Only the existing temporary visual proxy samples the native power_down_pre, power_down_pst and power_up clips; clip counts and rates are read from the loaded asset. Shutdown is compressed to finish by frame 16 of the dock's working_pre, then holds the final shutdown frame while the arm works. The native shutdown graphic can show a red battery indicator: this is strictly visual, not a change to battery charge.
- Existing original small mechanical sway remains. In the last three remaining work units (not necessarily wall-clock seconds), non-dismantle jobs start the original arm's working_pst/off sequence; when the arm has retracted, the proxy samples power_up against the remaining work. StopWork does not replay an already-retracting arm. Dismantle remains powered down. Short/fast jobs can complete before full awakening; the real completion is always authoritative and the proxy is released immediately.
- No new save fields, scheduler, navigation changes, grace changes, qualification changes, resources or gameplay delay. Existing visual-only LateUpdate samples frames, existing 200ms verification and synchronous cleanup remain in place. If a native clip or proxy setup fails, restore the visible real Flydo. No proprietary animation file copied into mod.
- Test 1x/fast speeds, pause, installation/replacement, removal/repair/reset, dismantle (no wake), cancel/restart, blackout recovery and expiration, save/load and dock destruction. Inspect MaintenancePose native/phase/retract, MaintenanceVisual proxy created/released, DockVisual and service completion logs. Existing 6x4 docks need no rebuild. Compilation and in-game rendering not validated locally.

## Alpha.112d.fix1 — Correct duplicated rendering and native final phase
- Alpha.112d runtime excerpt shows four graphics-only proxies created, three corresponding completed physical removals and normal proxy release; the fourth service is still underway at the log boundary. Three sequences replay working_pst after power_up started. Captures show a white Flydo-shaped image overlapping the service robot. Likely the real controller remains visible through its highlight/overlay despite alpha=0 (not conclusively diagnosed from log alone).
- Supplement alpha masking with native batch symbol visibility for the real controller only; snapshot the originally visible symbols before obscuring them and restore them in synchronous cleanup, including initialization failure. Preserve non-visible symbols, keep native proxy overrides, never copy the mask to the proxy on a symbol refresh. Use the viewer's neutral tint and leave its default overlay instead of copying potentially transient selection colours. Existing active-only reconciliation falls back if the real parked pose or symbol visibility changes externally. No extra scheduler.
- Remove speculative early arm playback: allow the game's synchronized operator to enter working_pst at its native time. Once the arm is clear and wake begins in the final three work units, keep waking even if the native clip changes. If no safe interval exists, immediate real Flydo restoration wins. Dismantle cannot wake.
- No changes to chore, transactions, dock size, assets, grace, saves or research. Test at 1x, selection/unselection and mouse hover over robot/dock, remove/install, blackout/cancel, fast work and completion. Verify hiddenSymbols count and no white silhouette or double draw; check release and actual visible robot. Source/archive/asset validation only; compile and runtime pending.


## Ramificação de auditoria 113a (não integrada)

# Alpha.113a — primeira auditoria de desempenho e estabilidade

Base: v0.0.8-alpha.112a (4 trocas concluídas de 6 solicitações no trecho de log enviado; todas as conclusões com 1/1 slots; uma reserva de energia restaurada e outra expirada). Não certifica troca de três slots, save/load, ejeção visual ou ausência de erros fora do trecho.

## Escopo

- Open fleet screen: reuse the same stock snapshot for the signature and cartridge cards; use one full traversal of Live to build the installed exclusion set and outstanding reservations for all five tags instead of two traversals per tag. Native inventory still queries each tag. Snapshot is fresh each refresh and is not used to authorize subsequent requests.
- Admission and periodic checks use the same shared calculation for a single tag, maintaining self/checked-only filters, world isolation for reservations, installed exclusion across all worlds, assignable check, nonnegative result and unknown inventory sentinel. No physical item ownership changes.
- Existing diagnostic option VerboseDiagnostics (default false) now accessible through mod options, section Development. Preserve existing values on load, reset to false on Restore Defaults. Save and restart.
- Routine maintenance status, chore search notification, immediate dispatch and ECO visual transition logs now require verbose diagnostics. Maintenance state displayed in UI unchanged. Actual chore rules events, visual state changes, completion/cancellation, blackout grace and warning calls unchanged.
- No new Harmony patches, scheduler, saved fields, assets, maintenance timings, service materials or new dependency. No change to 6x4 dock, positions, batteries, skills, queues or grace.

## Audit map (static, not profiling)
73 HarmonyPatch attribute occurrences, not necessarily 73 distinct native methods.
6 ISim200ms component declarations, 2 ISim1000ms declarations.
FleetMenu: existing 0.75s unscaled refresh, active screen only; snapshot lifetime one refresh.
RescueDetection: existing 200ms callback accumulates elapsed time before inspection every 1s.
EcoCharging / DockBoosterStorage: shared native work and power grace reconciliation; do not slow blindly.
Remaining priority: inspect early exits and allocation/cost in individual battery policies, native navigation and pending queues; review Harmony ownership/conditional compatibility and persistence; profile realistic colonies rather than require a 600-robot synthetic game.

## Tests for Douglas
1. Build without errors; load an existing save, no rebuild of docks.
2. In options > Development, toggle verbose diagnostics and restart; verify setting persists.
3. Open fleet screen and select several Flydos, including another asteroid if available; counts must reflect the selected world. Close and reopen; no errors.
4. Deliver one available cartridge, request it, cancel and check that count follows reservations. Check unavailable stock is grey and no duplicate request. Test existing one-slot swap, then test full three-slot swap and old physical cartridge on floor.
5. Power cut while service awaits operator, restore within 30 simulated seconds; repeat past 30 seconds. Same reservation/expiry rules as Alpha.112a.
6. Save/load an active service and verify no duplicate resources. With verbose off, service completions and power grace remain logged; with verbose on, additional state and ECO logs appear.

Limits: static audit only; no ONI assemblies or compiler in this environment. No runtime FPS measurements. Do not downgrade a save with confirmed pending cartridge replacements to a mod older than Alpha.112a.

## Inventário de pacotes disponíveis nesta sessão (nomes e hashes, não prova de testes)

- `RobotDockingStation_v0.0.7d2h_alpha98b.zip` — SHA-256 `76958122f87830ac514aea91b4059f086ebca9881e0a4e7a2cbaf3a6d6acd611`
- `RobotDockingStation_v0.0.7d2h_alpha99a.zip` — SHA-256 `d865539f32e68a54813df973f6138b5d6c9f0b5c7b658a3074a31cf28acd9adf`
- `RobotDockingStation_v0.0.7d2h_alpha99b.zip` — SHA-256 `4486d53c1c87360d4b18ff98fd9c1bb6ed43bcdd1ac5d99ff700d4eaa8c06e42`
- `RobotDockingStation_v0.0.7d2h_alpha99c.zip` — SHA-256 `1fdb6781fc23a3255b39539e94fbabdf39c2654dac34f7d8bcf5727ae1fb8111`
- `RobotDockingStation_v0.0.7d2h_alpha99c_fix1.zip` — SHA-256 `f72ecdd25bfcaefff21f56218660cfd2fb436540d2774b27b1b236f111957fca`
- `RobotDockingStation_v0.0.7_alpha100.zip` — SHA-256 `6caf27b796ab83afd1f20a5c052c649285a16688ecbd5cbc30cb57da9fb7c5a9`
- `RobotDockingStation_v0.0.8a_alpha101.zip` — SHA-256 `721d5d4a441545716c5a396c69cbc4e34b866e3608202494223d41a1fc14d752`
- `RobotDockingStation_v0.0.8a_fix1_alpha102.zip` — SHA-256 `6945a3b03185bbed0a2c97d3ae8c8df51d760b0235e2b7ad3f190f380105c640`
- `RobotDockingStation_v0.0.8b_alpha103.zip` — SHA-256 `281b9284123521597e563cbee26b198c11a0ef3a59dcff78cb6013086c5def80`
- `RobotDockingStation_v0.0.8b_fix1_alpha104.zip` — SHA-256 `2bfd64686b96f700bcc99922ca323f9ac2762d6d7208699a8599398755c73bf9`
- `RobotDockingStation_v0.0.8b_fix2_alpha105.zip` — SHA-256 `f29f4a61c883af37e0324e70fd89577fb13ef93cd239163fb096fae13740241d`
- `RobotDockingStation_v0.0.8c_alpha106.zip` — SHA-256 `81525c321cb495160f7597f38d120453db77e8af912fb080d66ad7ad5c47e73f`
- `RobotDockingStation_v0.0.8c_fix1_alpha107.zip` — SHA-256 `92cc230fd4d027b1cb8bff1e56c79161084d261d2e0a0691990c0c0457d84c86`
- `RobotDockingStation_v0.0.8c_fix2_alpha108.zip` — SHA-256 `ac6c173542cfb717b36b4a113ef156f3baf627b6447d9ba1d0bc78bb99e929e2`
- `RobotDockingStation_v0.0.8c_fix3_alpha109.zip` — SHA-256 `dcbe44c45823c1aa142f02508ca1a4345f64b3e2e77c7c6b3740331b19df42cd`
- `RobotDockingStation_v0.0.8c_proxy1_alpha110b.zip` — SHA-256 `bb51b6494a5bd127d4ac680cc7386ee2f6c8f439d297b43399495cdf70fdb88c`
- `RobotDockingStation_v0.0.8c_proxy1_fix1_alpha110b1.zip` — SHA-256 `659f695c9f5763732789545416c416bdb5df7aa8047afc0c56bfdaefc00f446f`
- `RobotDockingStation_v0.0.8c_proxy1_fix2_alpha110b2.zip` — SHA-256 `dcd1d703370b58c23dec9d9ffd56dedf76d2e989a168bc2b73a45ce93e224fee`
- `RobotDockingStation_v0.0.8c_proxy1_fix3_alpha110b3.zip` — SHA-256 `7d63a4c18505332d3e5c0d8ad0fb7012ea4fcb98db6cf5adeb3c6a31b91fe562`
- `RobotDockingStation_v0.0.8c_bays1_alpha111a.zip` — SHA-256 `098c5a750e4f747aba4c5f8d2f717cd6506f606529403694cca16f64866d25ad`
- `RobotDockingStation_v0.0.8c_bays2_alpha111b.zip` — SHA-256 `614d450379d88920271080da7bf8cbca38b71d675480c1ab6a5ea5c66aa9a8ba`
- `RobotDockingStation_v0.0.8c_bays3_alpha111c.zip` — SHA-256 `6cc013881c002d72e49888d947642ab9aa69e814fa1d15741c918f3bd6411204`
- `RobotDockingStation_v0.0.8c_bays3_fix1_alpha111c.zip` — SHA-256 `c727b16c5db73e5ccb8702ad018c8ef7466630d0c744233c0a0fe2534a185f6c`
- `RobotDockingStation_v0.0.8c_bays4_alpha111d.zip` — SHA-256 `3cd12f839c66292909d21c668bbe204dd64c2734dd3ba38feec04b63ed652e02`
- `RobotDockingStation_v0.0.8c_bays5_alpha111e.zip` — SHA-256 `59fbca73096cc3829a325eeaad968e5a249879fba1cf6824a5b866da9d04f535`
- `RobotDockingStation_v0.0.8c_bays5_fix1_alpha111e.zip` — SHA-256 `11049083d62f40ad57e48edcbbf5df535db2294671788ee10f281922e6c00afb`
- `RobotDockingStation_v0.0.8c_bays5_fix2_alpha111e.zip` — SHA-256 `fe844463eb0576dc6f25384b479d557e933ca29f237ae406873f6a4a43a32786`
- `RobotDockingStation_v0.0.8d_swap1_alpha112a.zip` — SHA-256 `adcc18f7e1fe33643a9890997b76255fe249ddf126eda05f6b90537bf6c96a02`
- `RobotDockingStation_v0.0.9_audit1_alpha113a.zip` — SHA-256 `5860764c042dfa739a6e672324a042b7fd4b1b69af3e9eb87017bd422a0c2d24`
- `RobotDockingStation_v0.0.8e_anim1_alpha112b.zip` — SHA-256 `712065fe0fc9608ef0a182fd4e32f31bb59ede59f653750e319c5327da154e04`
- `RobotDockingStation_v0.0.8e_animview1_alpha112c.zip` — SHA-256 `cf4ec226443e41ffe0b5247128e35af4125fb9e9c123160374029e0451fdd09e`
- `RobotDockingStation_v0.0.8e_anim2_alpha112d.zip` — SHA-256 `b140a6ccfa318243dd2340d5b8f2629fae4a5efc6a25928b76bb632f3aaefde2`
- `RobotDockingStation_v0.0.8e_anim2_fix1_alpha112d.zip` — SHA-256 `4d430680c58e1fc649f096ac66ebadca41e27c820041986bea7fea42db93917e`

## Outros pacotes catalogados pelo nome na Library (limite de 100 resultados)
Não são todos os pacotes já produzidos. Os que não estavam presentes no workspace foram identificados por metadados, não inspecionados individualmente; ver README integral para o histórico técnico.

- `RobotDockingStation_v0.0.8e_anim2_fix1_alpha112d.zip`
- `RobotDockingStation_v0.0.8e_anim2_alpha112d.zip`
- `RobotDockingStation_v0.0.8e_animview1_alpha112c.zip`
- `RobotDockingStation_v0.0.8e_anim1_alpha112b.zip`
- `RobotDockingStation_v0.0.9_audit1_alpha113a.zip`
- `RobotDockingStation_v0.0.8d_swap1_alpha112a.zip`
- `RobotDockingStation_v0.0.8c_bays5_fix2_alpha111e.zip`
- `RobotDockingStation_v0.0.8c_bays5_fix1_alpha111e.zip`
- `RobotDockingStation_v0.0.8c_bays5_alpha111e.zip`
- `RobotDockingStation_v0.0.8c_bays4_alpha111d.zip`
- `RobotDockingStation_v0.0.8c_bays3_fix1_alpha111c.zip`
- `RobotDockingStation_v0.0.8c_bays3_alpha111c.zip`
- `RobotDockingStation_v0.0.8c_bays2_alpha111b.zip`
- `RobotDockingStation_v0.0.8c_bays1_alpha111a.zip`
- `RobotDockingStation_v0.0.8c_proxy1_fix3_alpha110b3.zip`
- `RobotDockingStation_v0.0.8c_proxy1_fix2_alpha110b2.zip`
- `RobotDockingStation_v0.0.8c_proxy1_fix1_alpha110b1.zip`
- `RobotDockingStation_v0.0.8b_fix2_alpha105.zip`
- `RobotDockingStation_v0.0.8b_fix1_alpha104.zip`
- `RobotDockingStation_v0.0.8b_alpha103.zip`
- `RobotDockingStation_v0.0.8a_fix1_alpha102.zip`
- `RobotDockingStation_v0.0.8a_alpha101.zip`
- `RobotDockingStation_v0.0.7_alpha100.zip`
- `RobotDockingStation_v0.0.7d2h_alpha99c_fix1.zip`
- `RobotDockingStation_v0.0.7d2h_alpha99c.zip`
- `RobotDockingStation_v0.0.7d2h_alpha99b.zip`
- `RobotDockingStation_v0.0.7d2h_alpha99a.zip`
- `RobotDockingStation_v0.0.7d2h_alpha98b.zip`
- `RobotDockingStation_v0.0.7d2h_alpha98a_fix2.zip`
- `RobotDockingStation_v0.0.7d2h_alpha98a_fix1.zip`
- `RobotDockingStation_v0.0.7d2h_alpha98a.zip`
- `RobotDockingStation_v0.0.7d2h_alpha98.zip`
- `RobotDockingStation_v0.0.7d2h_audit97b.zip`
- `RobotDockingStation_v0.0.7d2h_audit97a1.zip`
- `RobotDockingStation_v0.0.7d2h_audit97a.zip`
- `RobotDockingStation_v0.0.7d2h_repair1e.zip`
- `RobotDockingStation_v0.0.7d2h_repair1d.zip`
- `RobotDockingStation_v0.0.7d2h_skillui3_fix1.zip`
- `RobotDockingStation_v0.0.7d2h_skillui3.zip`
- `RobotDockingStation_v0.0.7d2h_skillui2b.zip`
- `RobotDockingStation_v0.0.7d2h_skillui2a.zip`
- `RobotDockingStation_v0.0.7d2h_skillui2.zip`
- `RobotDockingStation_v0.0.7d2h_skillui1.zip`
- `RobotDockingStation_v0.0.7d2h_repair1c3.zip`
- `RobotDockingStation_v0.0.7d2h_repair1c2.zip`
- `RobotDockingStation_v0.0.7d2h_repair1c1.zip`
- `RobotDockingStation_v0.0.7d2h_repair1c.zip`
- `RobotDockingStation_v0.0.7d2h_repair1b.zip`
- `RobotDockingStation_v0.0.7d2h_repair1a.zip`
- `RobotDockingStation_v0.0.7d2h_icons3.zip`
- `RobotDockingStation_v0.0.7d2h_icons2.zip`
- `RobotDockingStation_v0.0.7d2h_icons1.zip`
- `RobotDockingStation_v0.0.7d2h_audit1.zip`
- `RobotDockingStation_v0.0.7d2h_emergency1.zip`
- `RobotDockingStation_v0.0.7d2h_hospital1.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic6.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic5d.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic5c.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic5b.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic5a.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic5.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic4b.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic4a.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic3c.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic3b_fix1.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic3b.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic3a.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic2b.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic2_fix1.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic2.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic1a.zip`
- `RobotDockingStation_v0.0.7d2g_aquatic1.zip`
- `RobotDockingStation_v0.0.7d2f_rescue6.zip`
- `RobotDockingStation_v0.0.7d2f_rescue5.zip`
- `RobotDockingStation_v0.0.7d2f_rescue3c.zip`
- `RobotDockingStation_v0.0.7d2f_rescue3b.zip`
- `RobotDockingStation_v0.0.7d2f_rescue3a.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c3_fix4.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c3_fix3.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c3_fix2.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c3_fix1.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c3.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c2.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2c1.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2b_fix2.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2b_fix1.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2b.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2a_fix2.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2a_fix1.zip`
- `RobotDockingStation_v0.0.7d2f_rescue2a.zip`
- `RobotDockingStation_v0.0.7d2f_rescue1.zip`
- `RobotDockingStation_v0.0.7d2f_dismantle1e.zip`
- `RobotDockingStation_v0.0.7d2f_dismantle1d.zip`
- `RobotDockingStation_v0.0.7d2f_dismantle1c.zip`
- `RobotDockingStation_v0.0.7d2f_dismantle1b.zip`
- `RobotDockingStation_v0.0.7d2f_dismantle1a.zip`
- `RobotDockingStation_v0.0.7d2e_sealing1b_fix1.zip`
- `RobotDockingStation_v0.0.7d2e_sealing1b.zip`
- `RobotDockingStation_v0.0.7d2e_sealing1a.zip`
- `RobotDockingStation_v0.0.7d2e_reset.zip`

**19/12 — pausa explícita:** Alpha.112d.fix1 entregue e mantida, sem mexer na integração/animação até obter console mais baixo e avaliar a nova animação do duplicante. Nenhuma confirmação de aprovação de fix1 recuperada.
