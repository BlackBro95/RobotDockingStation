# Translate Robot Docking Station (RDS) / Traduzir o RDS

## English

Community translation permission: see TRANSLATION_LICENSE.txt next to the
templates. Copy, edit and share standalone JSON catalogs freely at no
charge, with RDS/DOUGLASDFS attribution and the permission notice. Keep
translator credit where known. No need to include the mod DLL or request
individual approval. Contributors retain rights in their own work;
official inclusion needs their permission.

Permissão comunitária: consulte TRANSLATION_LICENSE.txt junto aos modelos.
É permitido copiar, editar e compartilhar gratuitamente os JSON avulsos,
com crédito RDS/DOUGLASDFS e o aviso de permissão; preserve créditos dos
tradutores quando conhecidos. Não inclua a DLL do mod nem solicite
autorização individual para cada tradução. Os colaboradores mantêm os
direitos que detêm; a inclusão oficial exige sua permissão.


RDS does not need a translation mod or recompilation. Its own strings are
progressively moved into UTF-8 JSON catalogs with stable keys. The game keeps
its own language; native labels remain under the game's localization.

1. Find `translation_templates/en.json` in the installed mod (or
   `src/Translations/en.json` in the source package).
2. Copy it to the user translation folder described below; rename the copy to
   the desired language code, for example `es.json`, `fr.json`, `de.json` or
   `es-MX.json`. Do NOT edit keys on the left. Translate only values on the right.
3. Use UTF-8. Preserve JSON syntax, `{0}`, `{1}`, format fields, markup and units.
   Delete entries you have not translated (partial catalogs are supported).
4. Optional: validate with `python3 validate_translation.py /path/to/es.json`
   from the template directory. The validator needs only Python 3.
5. Restart ONI. In RDS options, click the language selector until your new
   code appears, save and restart. Auto uses an exact supported game locale,
   then its base language, then English (Portuguese variants can use pt-BR; common simplified Chinese
   variants zh/zh-CN/zh-Hans/zh-SG use zh-CN; Korean ko-KR uses ko; Russian ru-RU uses ru). An unsupported locale cannot change the game itself.

Example of a partial Spanish catalog (file `es.json`):
```json
{
  "dock.name": "Estación de acoplamiento de robots",
  "skill.00.name": "Procesamiento I",
  "battery.depleted": "{0} (Descargada)"
}
```

The user folder is `Application.persistentDataPath/RDS/Translations`
(creating it at launch when possible). Its exact path is logged in
Player.log as `RDSLocalization translations directory=`.
On Douglas's Linux installation the expected path is:

```
~/.config/unity3d/Klei/Oxygen Not Included/RDS/Translations/
```

On other platforms follow the log, not the mod's installation directory.
Templates in the install directory are reference copies; do not store personal
translations there. Game or mod updates may replace the templates, never the
separate user files. To customize a built-in language, use `en.json`, `pt-BR.json`, `zh-CN.json`,
`ko.json` or `ru.json` in the user folder. Remove the override and restart to restore defaults.

Lookup: selected external catalog → verified native term (only when game and RDS languages match) → selected embedded catalog (EN/PT-BR/zh-CN/ko/ru)
→ English external → English embedded → in-code English fallback.
Invalid files are ignored; invalid/unknown keys are ignored individually.
A file needs at least one usable key to appear in the selector. For a custom
locale with no embedded catalog, missing strings use English. The log reports
accepted/ignored counts; duplicate locale filenames are resolved in sorted order.
External catalogs are loaded once at launch; no hot reload.

The current 361 catalog keys are editable in Beta.6, including fleet, service,
battery policy, global options, rescue requirements and developer preview labels.
Remaining literal strings are native game content, technical IDs, units/symbols,
diagnostics, fallbacks and mod metadata; in-game coverage still needs review.
Native game texts and item names from other mods are not translated by RDS.
Language layout, font coverage and right-to-left scripts need in-game tests
and are not automatically guaranteed by JSON support. All currently targeted official interface languages have initial catalogs;
in-game validation is pending.

Share your own JSON file, optionally a short credits/readme note, and the RDS
version used. Do not include proprietary game files or entire third-party
translations. Recheck the catalog against the latest template after updates.

## Português (Brasil)

Copie o modelo em inglês para a pasta de traduções do usuário e renomeie pelo
código do idioma (`es.json`, `fr.json`, `pt-BR.json` etc.). Traduza somente os valores
à direita, preservando as chaves, parâmetros, unidades e tags. O exemplo acima
é uma tradução parcial válida. Salve em UTF-8.

O caminho exato é registrado no Player.log. No Linux do Douglas, esperado:
`~/.config/unity3d/Klei/Oxygen Not Included/RDS/Translations/`.
A pasta é independente da instalação: atualizar o RDS não sobrescreve os
arquivos pessoais. O instalador disponibiliza os modelos e este guia em
`translation_templates/`. Use o validador Python opcional para verificar o JSON.

Reinicie o jogo, selecione o código do idioma ou Auto nas opções do RDS, salve
e reinicie. Chaves faltantes ou inválidas recorrem ao idioma embutido quando
disponível e depois ao inglês. Para editar os textos oficiais, use `en.json`,
`pt-BR.json`, `zh-CN.json`, `ko.json` ou `ru.json` na pasta do usuário; remova o arquivo e reinicie para desfazer.

Nesta Beta.6 existem 361 chaves, incluindo central, serviços, bateria,
opções globais, requisitos de resgate e visualizador de desenvolvimento. Restam
verificação de cobertura no jogo, revisão linguística e testes dos cinco idiomas. Textos do jogo continuam sob o controle da tradução nativa.
Fonte, textos longos e escrita da direita para a esquerda ainda exigem testes.

### Referência terminológica PT-BR
Tradução e Adaptação para o idioma Português Brasileiro - PT-BR, versão 1.3.0,
Steam Workshop 3731631427, licença MIT declarada no arquivo recebido.
Créditos: Greisson Felski e Renan Torres, conforme cabeçalho do catálogo.
Usada como referência de terminologia (por exemplo Corvoado, Bateria Portátil,
Espaço de Cartucho). Não é dependência do RDS e nenhum catálogo dessa tradução
é redistribuído aqui. A central e as descrições de doca/bateria usam Corvoado/Corvoados; o alinhamento
completo dos demais textos continua nas etapas seguintes.

### 官方简体中文 / Simplified Chinese

RDS 提供 361 个简体中文文本条目。可复制 translation_templates/zh-CN.json 到用户翻译文件夹，修改值并保留键名及格式参数。重启游戏，在 RDS 选项中选择简体中文（zh-CN）。本版本为初步翻译，术语、字体和界面排版仍需在游戏内验证。

### 한국어 / Korean

RDS에는 361개의 한국어 번역 항목이 포함되어 있습니다. translation_templates/ko.json을 사용자 번역 폴더에 복사한 후 키와 서식 매개변수는 그대로 두고 값만 수정하세요. 게임을 다시 시작한 뒤 RDS 옵션에서 한국어(ko)를 선택하세요. 게임 내 글꼴, 배치 및 공식 용어는 추가 검증이 필요합니다.

### Русский / Russian

RDS содержит 361 текстовых записей на русском языке. Скопируйте translation_templates/ru.json в пользовательскую папку переводов, измените только значения, сохранив ключи и параметры форматирования. Перезапустите игру и выберите Русский (ru) в настройках RDS. Терминология, шрифты и размещение текста требуют проверки в игре.


### Dynamic native terms / Termos nativos dinâmicos

Alpha112ah reuses selected generic native labels, attribute names, the singular
Flydo name and technical skill names whenever the game locale matches RDS.
RDS external overrides of the corresponding keys always take priority. The
four new format keys allow translating surrounding phrases independently; the
previous complete phrases remain valid overrides and are fallbacks when native
names are unavailable or the languages differ. Never assume that the native
singular can be pluralized with a suffix in another language.

Alpha112ah usa alguns rótulos nativos, atributos, o nome singular do Corvoado
e as habilidades técnicas quando o idioma da partida coincide com o RDS.
O JSON externo tem prioridade. As quatro novas chaves de formato permitem
traduzir as frases sem duplicar nomes do jogo. As chaves completas antigas
continuam válidas como override e fallback. Se um texto nativo estiver
ausente ou inválido, o catálogo próprio mantém a interface funcional.
Ative Diagnóstico detalhado para registrar uma vez cada contexto resolvido
ou fallback. A leitura dos campos ainda precisa ser confirmada no ONI.


### Implicit English / Inglês implícito

The game may report no explicit locale in English. RDS uses its own catalog
during startup and allows native English when the existing per-save component
is active and no locale has been reported. A different or unsupported
explicit locale does not qualify for this inference. This affects only native
term reuse, not the language preference itself. The assumption must still be
verified in ONI. The diagnostic now includes phase, nativeLocale and nativeMatch.

O ONI pode não fornecer locale explícito para o inglês padrão. O RDS usa seu
catálogo no boot e permite termos nativos em inglês após a ativação do
componente por save se o locale continuar ausente. Um locale explícito
diferente ou não reconhecido não recebe esse tratamento. A inferência ainda
precisa de teste real. Os campos phase, nativeLocale e nativeMatch no log
permitem acompanhar essa transição.


### Number and native template formatting / Formatação numérica e templates

The RDS renders telemetry decimals using its selected locale, not the system
locale. Energy, mass, power, percentage and integrity format keys can change
word order or unit labels, but must not imply conversion to other units:
the numerical values are already expressed in kJ, kg, W, percent or HP.
The percentage is already multiplied by 100; do not add a .NET percent
format specifier. The new singular profile battery key is used for one battery
unless the existing full profile battery key has an external override.

Six native UI templates (cartridge header/count/stock, locked/empty slot,
rename tooltip) have catalog fallback keys. Overrides of these keys win.
Native templates are reused when the locale matches and their arguments are
compatible. Native rich text stays native. Item names, descriptions and
assignment information supplied by the game continue to follow game locale.

O RDS apresenta os decimais da telemetria na cultura selecionada; os templates
de unidade não realizam conversões. Preserve o significado e todos os
parâmetros. Porcentagens já estão multiplicadas por 100. O singular de bateria
no perfil respeita o override antigo da frase geral. Os seis templates de UI
possuem fallback próprio e prioridade para JSON externo. Nomes e descrições
de itens fornecidos pelo jogo continuam seguindo o idioma global do ONI.

### Beta.6 updated placeholders / Parâmetros atualizados na Beta.6

The four rescue descriptions (skill.16.effect, skill.17.effect, skill.20.effect,
skill.21.effect) now use {0}, the actual configured rescue boost cap formatted
in the selected RDS language. Keep that field. The Beta.3 maximum XP debug
tooltip uses {0:N0}. Older external overrides without the required fields
fall back to the current catalog for these entries; personal files are never
overwritten. Other keys and the existing native label resolution are unchanged.

As quatro descrições de resgate (skill.16.effect, skill.17.effect,
skill.20.effect, skill.21.effect) agora usam {0}, o limite real de aceleração
formatado conforme o idioma do RDS. Preserve esse campo. A descrição de XP
máximo do debug da Beta.3 usa {0:N0}. Overrides antigos sem os parâmetros
necessários recorrem ao catálogo atual para essas entradas; arquivos pessoais
não são sobrescritos. As demais chaves e resolução nativa continuam iguais.
