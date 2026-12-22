## 1.0.2-dev.arm1 — repouso lateral aprovado para teste

generate_arm.py usa REST_TARGET e PARK_TRANSITION_FRAMES para alterar os extremos dos clipes sem reprocessar os contatos. O solver original e a calibração histórica permanecem como referência. Regenerar na ordem arm, tool_fx, arm_composite; executar os três validadores e validate_park_delta.py apontando para a fonte 1.0.1 verificada. O scanner do reset tem novas janelas exclusivamente visuais. Consulte ARM_REST_1.0.2.md.

## Alpha112t — manutenção R2

`generate_maintenance_halo.py` usa somente os dois strips R2 já arquivados e a calibração original. `validate_maintenance_halo.py` verifica os arquivos nativos gerados. O banco de manutenção é independente do ECO R5 e do braço composto. Veja README e MAINT_HALO_R5_TEST.md.

## Alpha112s — ECO halo

import_eco_r3.py extrai seis tiras do ZIP de arte fornecido, com hashes e metadata em eco_r3_source_manifest.json. generate_eco_halo.py gera o banco rds_r5_eco_halo, mantém luminária/pad antigo em espera e compõe faixa, aura, ondas e partículas durante transferência. validate_eco_halo.py valida os quatro clipes. Não precisa do ZIP externo para regenerar o banco a partir das tiras já importadas.

## Alpha112r.fix2 — tabela de intensidade

BOOST em generate_arm_composite.py define alfa da textura, escala e alfa do elemento por FX. Mantém origem e quadros. A validação lê os pixels e confirma alfa saturado, RGB inalterado, pivôs e transforms do braço idênticos. Altere somente os multiplicadores para calibrar após o teste.

## Alpha112r.fix1 — composição nativa

generate_arm_composite.py combina diretamente BILD/ANIM de braço e FX, preservando fontes e matrizes sem regenerar solver. validate_arm_composite.py compara os bancos e máscaras quadro a quadro. A camada independente anterior não é mais instanciada; banco mantido para histórico/geração. Veja README e TOOL_FX_R4_TEST.md.

## Alpha112r — efeitos da ferramenta

`generate_tool_fx.py` usa diretamente o banco ANIM hidráulico congelado, fonte/calibração R4 original e mapa de contatos para gerar a camada independente de efeitos. `validate_tool_fx.py` lê ambos os bancos e confere as posições, máscaras e sprites. Não regenerar o braço aprovado para esta etapa. Consulte TOOL_FX_R4_TEST.md na raiz.

## Alpha112q — braço hidráulico instalado como piloto

`generate_arm.py` gera `anim/assets/rds_r4_hydraulic_arm`, `arm_manifest.json` e `src/Systems/HydraulicArmMap.cs` a partir dos mesmos sprites e calibração preservados. `validate_arm.py` verifica pixels, pivôs, juntas, cilindro e mapa. A dinâmica é pré-calculada; a fase usa o tempo nativo no jogo, não o relógio do chore. Consulte README principal e HYDRAULIC_ARM_R4_TEST.md. O texto prep1 abaixo é histórico.

# R4 · preparação de integração 01 — 20/12/2026 (histórico)

**Atualização Alpha112k:** piloto ECO separado gerado por generate_eco_pilot.py e instalado via anim/assets/rds_r4_eco_pilot. O texto abaixo registra especificamente R4-prep1; não descreve a instalação da 112k. Consulte ECO_PILOT_TEST.md na raiz e o README principal.
Base de jogo: Alpha112j. Referência visual: Visual Lab 0.9 e calibração exportada por Douglas, aprovada como ponto de partida R4. **Não é uma versão jogável nova.** O pacote completo mantém a implementação, a arte instalada e o metadado de versão 112j intactos. Os candidatos abaixo estão em tools/r4/kanim_candidates, fora de anim/assets; o build.sh não os instala.

## O que está congelado
- Canvas 1200×800, tile 200 px, origem de prévia canto superior esquerdo; transform local proposto do KAnim existente: (x-600,y-800), ainda precisa de prova in-game. Não confundir com a coordenada real de célula do Flydo.
- Flydo: serviço [643,647], ECO [224,606], largura 210, fonte originalmente carregada de pasta local. Nenhuma arte nativa do Flydo empacotada; o proxy nativo existente continua responsável pelo robô real/visual.
- Braço hidráulico v0.9: peças originais do RDS em source/arm (ombro arredondado e opção anterior); três coreografias, geometria/pivôs, cores, amortecimento e limites preservados em calibration.json e source_manifest.json. O JS de referência preserva a dinâmica, estabilização de contato e espera de até 2,5 s. Ainda não convertido para KAnim.
- 49 efeitos, todos em Auto. O cone ECO original e o indicador do tanque continuam disponíveis como candidatos mas suprimidos em Auto na prévia. A luminária verde é eco_work_lamp_green. R2/R3/LAB preservados.
- Alguns efeitos de Flydo têm âncoras nominais antigas; não mover automaticamente. Na ligação runtime, decidir se devem acompanhar a vaga e verificar a sobreposição. Tool FX devem acompanhar a ferramenta conforme anchors() do laboratório.

## Arquivos
- calibration.json: cópia byte a byte do JSON do usuário.
- source_manifest.json: proveniência, pivôs, nomes, dimensões, hash SHA-256 dos strips e peças do braço.
- source/effects/*.png: os 49 strips RGBA do Visual Lab; source/arm: partes próprias. Não inclui sprites extraídos do jogo.
- generate_effects.py: separa frames sem recorte, padding de 2 px, organiza atlas por canal, gera BILD v10/ANIM v5 com layouts binários do gerador 112j. Um símbolo com múltiplos frames por efeito; clipes com fps aprovado, exceto status_led (fps 0 -> três clipes estáticos de um frame, a selecionar por estado).
- kanim_candidates/: sete bancos, 49 símbolos, 621 frames, 51 clipes, texturas <=2048. Candidatos estáticos; descoberta pelo loader e suporte ao runtime ainda não verificados.
- integration_manifest.json: mapeamento efeito/banco/símbolo/clipe, âncoras, posição local proposta, camada, blend, modo, estados, presets. runtime_blend_required marca composição não alpha normal. O ANIM não codifica composição lighter/screen nem regras Auto/one-shot: implementar explicitamente no controlador e testar.
- visual_lab_v0.9_reference.js: JS extraído da prévia original (necessita DOM/asset-data do HTML; não executar como C# ou script standalone).
- validate_effects.py / VALIDATION.txt: leitor estrutural separado, confere hashes, UVs, bounds, sem sobreposição, transform e FPS; compara RGBA de **todos** os 621 frames por bytes. Pivôs fracionários comparados com tolerância 1e-5 (float32). Validação estática somente.

## Regenerar e validar (Linux, na raiz desta cópia)
    python3 tools/r4/generate_effects.py
    python3 tools/r4/validate_effects.py
    python3 tools/validate_dock_kanim.py
    bash -n build.sh

Requer Pillow. Sem DLL do jogo para esta etapa. Não executar o instalador para testar R4-prep1: ele continuaria instalando exclusivamente 112j.

## Decisões e limitações
Os sete atlas preservam integralmente frames, sem trim/redução. Total teórico decodificado RGBA: 72 MiB, antes de overhead e mipmaps; **não é medição de VRAM no ONI**. Não carregar tudo sem medir. Otimização posterior por trim de transparência e compartilhamento de banco/camadas somente após verificar pivôs, UVs e aparência. A 112j mantém seu footprint 6×4, controller e sincronização atuais. Não alterar recursos, tempo de trabalho, energia, inventário, identidade, reservas e mecânica por fase visual. Não tratar tempo de keyframe como tempo do WorkChore.

## Próxima etapa proposta (Alpha112k — piloto, ainda não implementada)
1. Testar a luminária ECO verde e efeitos do chão (pad/ring), sem braço R4 ou manutenção; verificar API de cena/camada/material local, descoberta do banco, blend real, escala/âncora e alpha. O anel só aparece em recarga real; não confundir vaga ocupada com recarga ativa.
2. Carregar somente bancos do piloto; instanciar controllers exclusivamente visuais com ownership da doca, fallback e limpeza em despawn/desconstrução/load. Validar 0, 1 e vários Flydos, ociosidade, limite de carga, blackout/retorno, várias docas, pausa e velocidades. Observar Player.log e GPU/CPU.
3. Acrescentar tubulações, console e luzes de manutenção em camadas separadas, sincronizar gestos nativos do duplicante (grade preservada). Após validar efeitos, converter braço hidráulico e coreografias em clipes específicos, considerando posição final do Flydo e contato. Usar estados reais, cancelamento e fallback do proxy existente.
4. Regressão completa, auditoria separada 113a, desempenho e localização de todos os idiomas nativos + PT-BR antes de 1.0.0 (ver ROADMAP.md).

## Rollback
O ZIP Alpha112j original é o baseline independente. R4-prep1 não modifica código nem recursos carregados; dispensar esta pasta de preparação não exige migração de save.
