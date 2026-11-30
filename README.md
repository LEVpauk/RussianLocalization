# ROUNDS Russian / Русификатор ROUNDS

Русский перевод интерфейса ROUNDS и популярных модов (UnboundLib, Infoholic, CardBarPatch, Classes Manager Reborn, RoundsWithFriends, Performance Improvements и др.) с шрифтом Noto Sans.

## Что переведено
- главное меню, настройки, режимы игры, страницы модов;
- описания и названия большей части карт (ванильные + Cosmic Rounds, Zodiac и др.);
- характеристики на карточках (`HP: 150 / 150` и т. п.).

Перевод **неполный**: что не переведено, остаётся английским. На карточках длинный русский текст местами может налезать.

## Установка
Через r2modman / Thunderstore Mod Manager: установите мод, зависимости подтянутся сами.

## Свои правки
Создайте `BepInEx/config/RussianLocalization/ru_user.txt` (формат `оригинал=перевод`, `\n` = перенос строки). Эти строки перекрывают основной перевод и не пропадают при обновлении.

## Помочь с переводом
В `BepInEx/config/ru.localization.rounds.cfg` поставьте `CollectMissing = true`. После игры в `missing.txt` окажутся все непереведённые строки.

## Настройки карточек
В `BepInEx/config/ru.localization.rounds.cfg`, раздел `[Cards]`:
- `StatFontScale` (по умолчанию 0.75): размер строк характеристик на карточках. Если строки налезают, поставьте меньше, например 0.65.
- `DescMaxLines` (по умолчанию 3): максимум строк в описании карты, длинное описание уменьшается.
- `DebugCards`: `true` пишет в лог размеры надписей на карточках.

## Лицензии
Шрифт Noto Sans: SIL Open Font License 1.1 (см. OFL.txt).

## Сборка из исходников (GitHub)
1. Установите .NET SDK и .NET Framework 4.8 Developer Pack.
2. Один раз запустите ROUNDS через r2modman с BepInExPack_ROUNDS.
3. `dotnet build -c Release -p:GameDir="D:\...\ROUNDS" -p:BepInExCore="...\BepInEx\core"`
4. Для готового zip под Thunderstore: `.\build_package.ps1`.

DLL игры (`Assembly-CSharp.dll` и др.) в репозиторий не добавляйте.
Шрифт собирается в Unity 2018.4.34f1 скриптом `tools/BuildBundle.cs` (Tools > Build Russian Bundle); в `package/` лежит готовый `russianlocalization`.
