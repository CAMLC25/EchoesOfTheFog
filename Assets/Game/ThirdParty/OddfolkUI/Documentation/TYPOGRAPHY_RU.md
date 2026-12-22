# Oddfolk UI — типографика

Underdog Regular 400 используется для заголовков; Golos Text 400/600 для текста и интерфейса. Включённые шрифты и TextCore assets поставляются с исходниками и точной записью происхождения в [font-provenance.json](FontSources/font-provenance.json). В R10 проведены нативные проверки Editor и Player, в том числе типографики и сохранения font assets; точные результаты и ограничения — в [COMPATIBILITY.md](COMPATIBILITY.md). Для обычного импорта не нужно пересоздавать шрифты.

## 1. Реальные роли

Размеры ниже — логические единицы UI Toolkit до `PanelSettings.ScaleWithScreenSize`. Три значения соответствуют обычному / большому / самому большому тексту. Единый источник размеров — `Resources/OddfolkUI/Oddfolk.uss`; `OddfolkTypography.uss` задаёт семейства и реальные начертания.

| Роль / используемые селекторы | Семейство / настоящий вес | Размеры | Межстрочный интервал источника* | Длина и перенос |
| --- | --- | --- | --- | --- |
| Название игры `.title` | Underdog Regular 400 | 52 / 60 / 68 | 60,11 / 69,36 / 78,61 | До 36 знаков в обычном заголовке; `white-space: normal`, более длинное название переносится, не уменьшается автоматически |
| Экран, раздел, крупная карточка `.heading`, `.expedition-title` | Underdog Regular 400 | 28 / 32 / 36 | 32,37 / 36,99 / 41,62 | Ориентир до 48 знаков; высота по содержимому, перенос разрешён |
| Основной текст, диалог, описание, поля ввода, значения, `.body-copy`, `.component-copy`, `.expedition-copy` | Golos Text Regular 400 | 17 / 20 / 24 | 20,4 / 24 / 28,8 | Слова и предложения переносятся; длинное содержимое остаётся доступным через существующие ScrollView |
| Подсказки, статусы, второстепенные подписи `.quiet`, `.expedition-small` и небольшие значения | Golos Text Regular 400 | 16 / 18 / 20 | 19,2 / 21,6 / 24 | Перенос разрешён для текста; короткие численные значения остаются одной строкой |
| Обычные кнопки и вкладки `.button`, `.settings-tab` | Golos Text SemiBold 600 | 16 / 18 / 20 (компактные: 14 / 16 / 18) | 19,2 / 21,6 / 24 (компактные: 16,8 / 19,2 / 21,6) | Проверять строку вместе с иконкой/полями; `wide-label` сохраняет одну строку |
| Подписи полей `.unity-base-field__label` | Golos Text SemiBold 600 | 17 / 20 / 24 в стандартных slider/toggle/choice-group | 20,4 / 24 / 28,8 | Длинные подписи переносятся; размеры определяет роль контрола |
| Кнопки главного меню `.menu-actions > .button` | Golos Text SemiBold 600 | 16 / 18 / 20 | 19,2 / 21,6 / 24 | Перенос, без декоративного начертания и обрезки по высоте |
| Короткие имена предметов/точек `.expedition-slot-name`, `.expedition-map-name` | Golos Text SemiBold 600 | 16 / 18 / 20 | 19,2 / 21,6 / 24 | Ориентир до 48 знаков; текстовая область может расти, смысл не прячется в ellipsis |
| Место HUD `.hud-location` (заголовок цели использует body-size) | Golos Text SemiBold 600 | 22 / 25 / 28 | 26,4 / 30 / 33,6 | Перенос, минимальная ширина текстовой области 0, без искусственного bold |
| Имя говорящего `.expedition-speaker-name` | Underdog Regular 400 | 28 / 32 / 36 (через `.expedition-title`) | 32,37 / 36,99 / 41,62 | Display-роль; описание роли и реплика используют Golos |
| Маленькая навигация `.expedition-hud-label` | Golos Text SemiBold 600 | 16 / 18 / 20 | 19,2 / 21,6 / 24 | Существующие длинные/короткие подписи переключаются адаптивным layout; перенос сохранён |
| Марка `.brand-stamp`, только `#brandLabel` | Underdog Regular 400 | `.brand-stamp` скрыт; подпись 16 / 18 / 20 | Подпись 18,50 / 20,81 / 23,12 | OF. сохранён скрытым; ODDFOLK UI использует display-face, общая `.eyebrow` его не наследует |

\* Native line-height в этой версии не подменяется браузерным CSS `line-height`. Используются метрики bundled font face: Golos `hhea` 980/−220/0 на 1000 em, то есть 1,20 размера; Underdog 909/−247/0 на 1000 em, то есть 1,156. В подготовленных TextCore assets размер выборки 90: Golos lineHeight 108; Underdog исходный 104,04. Это расчёт из исходников, **не измерение native layout**. Реальную геометрию строк, переносов, rich-text/native text-engine и масштабирования нужно подтвердить в Unity. Ограничения числа знаков — рекомендация контент-дизайна; код не обрезает пользовательский текст до этих чисел.

Все назначения `-unity-font-style: normal`. Реальный SemiBold выбран отдельным TextCore asset, с контурами оси `wght=600`. Нет выдуманных Underdog Bold/Italic; для новых assets `boldStyleWeight=0`, `boldStyleSpacing=0`, `italicStyleSlant=0`. Таблица Golos связывает только реально включённые веса 400/600, без синтеза 700.

## 2. Официальные байты и происхождение

### Golos Text

- Официальный каталог: https://github.com/google/fonts/tree/c1eda9233c33ad7775b27efd794f931095cf6133/ofl/golostext
- Оригинал `GolosText[wght].ttf`: **184 292 байта**, Git blob `05ee5ecc570b97818e24e58693662cd8294fdfc9`.
- SHA-256: `17bb58fb69aec2dfb047a2ebf52534023e9b688c97a6b7ac795b0a72912c2063`.
- Внутренняя версия: **Version 2.004**. Ось `wght`: 400–900, default 400.
- `METADATA.pb` закрепляет upstream https://github.com/googlefonts/golos-text на commit `cf2e27222937d97c2d858fff0499bcc667a64e9d`.
- Точный notice: `Resources/OddfolkUI/OFL-GolosText.txt`; Git blob `4db2dc99dd31ec2dd9655d3b71565a9959394ab1`, 4394 байта. Copyright 2019 The Golos Text Project Authors. SIL OFL 1.1; Reserved Font Names в этом notice не объявлены.
- Оригинал включён без изменения байтов как `Documentation/FontSources/GolosText[wght].ttf.bytes` (архивный TextAsset). Суффикс `.bytes` исключает импорт variable font через TrueTypeFontImporter; metadata лежит рядом. Runtime использует только два статических TTF и не требует сети.

Для предсказуемого формата Unity подготовлены **производные статические TTF**, не выдаваемые за отдельную официальную static-загрузку. Инструмент: `fontTools 4.61.1`, `instantiateVariableFont(..., {wght:400|600}, optimize=True, updateFontNames=True)`, `recalcTimestamp=False`. Не редактировались рисунок шрифта, набор символов или лицензионные строки; применена штатная фиксация оси. В статических экземплярах нет `fvar`/`gvar`.

| Runtime TTF | Реальный вес | Байты | SHA-256 |
| --- | --- | --- | --- |
| GolosText-Regular.ttf | 400 | 70 396 | `48b33f25bc765409156e0637eae1f447240f04e060f06c4ccaf32cff57a0f359` |
| GolosText-SemiBold.ttf | 600 | 70 408 | `1490ca2e8f851dabb2f65f9427c8b377a9823376f3aec93dcf0a6ebd259baa8e` |

`Documentation/FontSources/instantiate_golos.py` остаётся только в полном dev-source: он воспроизводит и сверяет оба файла прежде, чем записать их. Покупательский состав исключает все `.py` и соответствующие `.meta`; оригинальные байты, metadata, хеши и derivation settings остаются. Python/fontTools не нужны для импорта и Player.

### Underdog

- Официальный каталог: https://github.com/google/fonts/tree/e2e05bcbd83b91df816ab6c908db1964c47a8bc9/ofl/underdog
- Существующий `Underdog-Regular.ttf` **не изменён**: 101 480 байт, Git blob `94950c2cf1feee22d32e1c9c87d133eb89b21527`, SHA-256 `33f9aee5b2aaeb85e1f433fb21916d0c6dbae74e23b94d978b8131bdbddc40c6`.
- Существующий точный `OFL-Underdog.txt` **не изменён**: Git blob `43714c7e2fcc80459b7282c83538710e0447a213`, SHA-256 `b0316f404a7b291e40921c605160181065791a5010a2d2d5691fc7e28cdbdff2`.
- SIL OFL 1.1; Reserved Font Name Underdog. Sergey Steblina, Jovanny Lemonad, copyright 2012. Единственный используемый вес — 400.

Полная машинно-читаемая запись источников, версии, axis, SHA/GUID и способов подготовки: `Documentation/FontSources/font-provenance.json`. Notice обоих семейств распространяется вместе с TTF и производными TextCore assets; шрифты сохраняют OFL отдельно от лицензии набора.

## 3. Самодостаточный путь Unity

1. Runtime TTF находятся в `Resources/OddfolkUI`; у Golos `.meta` явно включает `Include Font Data = true`, без OS fallback references. Бинарник и существующий GUID Underdog сохранены.
2. Общие assets лежат в `Resources/OddfolkUI/Fonts`: `GolosText-Regular SDF.asset`, `GolosText-SemiBold SDF.asset`, `Underdog SDF.asset` и `Oddfolk Text Settings.asset`.
3. Все три FontAsset — **Dynamic**, source-backed, не Dynamic OS. SDFAA, sampling 90, padding 9, atlas 1024×1024, multi-atlas enabled, clear dynamic data on build. Начальная 1×1 пустая atlas texture соответствует динамическому шаблону; она заполняется при использовании. Это совместимая с ATG стратегия, не готовая статическая запечённая атласная карта.
4. Общие FontAssets можно пересоздать штатным `OddfolkTypographyBuilder.RebuildForBatch` из bundled TTF. Основные GUID сохраняются. Regular имеет единственную ссылку weight 600 → SemiBold; SemiBold и Underdog не содержат self/backlinks.
5. `Oddfolk.uss` импортирует `OddfolkTypography.uss`. Любой самостоятельный `OddfolkComponentScope` получает ту же пару. Существующий обработчик native dropdown добавляет common stylesheet на собственный popup с классом `.odd-root`; font binding сохраняется за пределами component root без замены обработки native input.
6. Все `Generated/{Demo,Components,Expedition}/OddfolkFont.uss` импортируют общие роли. Каждые подготовленные `Oddfolk Text Settings.asset` задают Golos Regular как default и единственный явный panel fallback. Их `PanelSettings.textSettings` ссылки и все существующие `.meta` GUID сохранены.
7. Старые три `Generated/*/Underdog SDF.asset` сохранены как совместимые прежние идентичности для чужих ссылок. Новые примеры больше не выбирают их как общий шрифт. Новая роль заголовков использует общий Underdog asset.
8. `OddfolkSceneBuilder` проверяет/создаёт общие font assets через `OddfolkTypographyBuilder.EnsureAssets`, создаёт новые text/panel settings и импорт shared stylesheet. Повторное создание сцены по-прежнему получает уникальную папку; сохранённые сцены не заменяются.
9. `Tools → Oddfolk UI → Rebuild Bundled Typography` либо `-executeMethod OddfolkUI.Editor.OddfolkTypographyBuilder.RebuildForBatch` пересоздаёт native assets из bundled TTF, сохраняя основной local ID и GUID каждого существующего общего FontAsset. Atlas/material sub-assets заменяются: пользовательские прямые ссылки на старые sub-assets следует проверить. Это явное действие; нет import-time автозапуска, скачивания или требования системной установки.
10. `Validate Imported Kit` дополнительно проверяет исходные Font, Include Font Data, Dynamic/source ссылки, настоящие weight links, отсутствие faux-начертаний, репертуар исходных строк, настройки общих/трёх подготовленных панелей и notices. Это не тест переноса строк или Player.

Для отдельного host: назначить `Resources.Load<PanelTextSettings>("OddfolkUI/Fonts/Oddfolk Text Settings")` в `PanelSettings.textSettings` и загрузить обычный `Oddfolk.uss`/`OddfolkComponentScope`. TextCore assets также доступны через `Resources.Load<FontAsset>("OddfolkUI/Fonts/GolosText-Regular SDF")` и соответствующие имена остальных двух assets.

## 4. Покрытие и fallback

Source cmap проверяет символы каталогов en, ru, es, pt-BR, fr и de, включая диакритику и пунктуацию; подробнее в [LOCALIZATION_RU.md](LOCALIZATION_RU.md). Golos сохраняет также исходные latin-ext/cyrillic-ext. Декоративный Underdog покрывает русский и английский без подстановки части букв в слове. Полная произвольная Unicode/CJK/emoji-поддержка не заявляется; пользовательские данные вне проверенного repertoire требуют отдельного решения по шрифтам.

- Голосовой/текстовый интерфейс не зависит от установленных системных шрифтов для поставленного содержимого шести локалей.
- Explicit fallback только bundled Golos400; per-font fallback lists пусты. Emoji support отключён; недостающий символ задаётся `?` и включены предупреждения. Не заявляется универсальное отключение внутреннего fallback-поиска самого движка для произвольного чужого Unicode.
- Обнаруженный ранее декоративный `◇` отсутствовал в Golos; runtime artwork fallback заменён на проверенный `?`, вместо скрытого системного шрифта.
- Проверяется смешанная строка `Oddfolk — Ёжик, lantern №12: 75 / 100; «Да?»` и длинные RU/EN имена, числовые slider/progress строки во всех трёх размерах. FreeType/specimen и измерение TTF — только source evidence, не Unity capture и не подтверждение размещения рядом с контролами.

## 5. Проверка своих текстов и шрифтов

Результаты текущего R10 находятся в [COMPATIBILITY.md](COMPATIBILITY.md). Ниже — список для проверки изменённого содержимого или другого целевого окружения; он не означает, что все возможные сочетания уже пройдены:

- Compile/import Unity 6000.5.8f1, без font/USS warnings.
- При желании выполнить native rebuild общих FontAsset; сверить source/fontweight/reference invariants, открыть все три подготовленные сцены и новую сгенерированную сцену.
- EditMode и PlayMode: полный прогон, включая новые layout/font regressions, а не старые qualified результаты.
- en / ru / es / pt-BR / fr / de × три размера × Lantern/Mist/Dusk (сериализованные Ember/Moss/Dusk сохранены); 1920×1080, 1280×720, около 800×900; отдельно largest RU, High Contrast, reduced motion.
- Header/body/action/card/speaker роли в фактических пикселях; baseline, перенос, ширина цифр и знаков, многословные названия, popup вне корня, отсутствие случайной fallback-смеси.
- Slider/progress short labels не пересекаются с соседями; длинные кнопки и dialogue ответы доступны при scroll и keyboard focus.
- Player build с источниками шрифтов, холодный запуск без установленных Golos/Underdog и без сети; повторное открытие, смена размера/темы/языка.
- Clean buyer import и проверка комплектности TTF/OFL/.meta/TextSettings/PanelSettings; профилирование динамических atlas allocations на целевой платформе.

Для каждого этапа нужны собственные логи и native JPEG. Source specimen остаётся технической иллюстрацией, отдельно от нативной проверки.

## 6. Пиксельная диагностика и fallback

При проверке длинной строки сравнивайте natural/constrained размеры, content/world bounds и фактический panel-to-target pixel scale; сохраняйте lossless PNG и прокручивайте каждый вариант в viewport. Один физический пиксель соответствует `1 / actualPixelScale` логических единиц. Такой предел применим к геометрическому округлению, но не оправдывает лишнюю строку, обрезанный glyph или недоступный вариант. Геометрическое измерение дополняйте фактическим изображением.

Строка `GROẞ — Straße — ẞ ß` ранее отображалась в трёх ролях: Underdog heading, Golos SemiBold button, Golos Regular body. В основном Underdog cmap нет U+1E9E; символ есть в bundled Golos. Точный FontAsset-владелец отдельного glyph не извлекался, поэтому один resolved font у label не доказывает, что каждый glyph принадлежит этому шрифту. При добавлении своего текста проверяйте реальные строки, baseline, переносы и фактическую конфигурацию panel fallback.

## 7. Официальная техническая опора

- Unity font assets и Dynamic/SDFAA: https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-font-asset.html
- Unity Include Font Data: https://docs.unity3d.com/cn/2021.2/ScriptReference/TrueTypeFontImporter-includeFontData.html
- Unity C# reference, FontAsset API: https://github.com/Unity-Technologies/UnityCsReference/blob/6000.5.8f1/Modules/TextCoreTextEngine/Managed/TextAssets/FontAsset.cs

Конкретный сериализованный формат взят из поставленного с проектом asset, а не из предположения о текущем master Unity. Поддержка других Editor/платформ требует отдельной проверки.
