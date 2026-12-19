# MySims RU — Русификатор MySims и MySims Kingdom 💚

Всё началось с моей любимой девочки, которой захотелось поиграть в MySims на русском. А я что, зря подписку на нейронку покупал? :3
Пораскинули совместно с интеллектом мозгами, и всё, что можно было достать из оригинальных переводов - теперь реально в игре.

Это простая программа, которая мутит мутки, включая в игре русский. В комплекте - инструмент для перевода! Поскольку тот же Kingdom переведён совсем чуть-чуть, каждый может внести свой вклад.
Пользуйтесь! 💚

---

> **Вайбкодили от души :3** Большую часть кода для патча и редактора написали вместе с ИИ.
>
> Инструкции по установке и помощи в переводе дальше сгенерированы ИИ.

[Установка](#установка) · [Помочь с переводом](CONTRIBUTING.md) · [English instructions](#english)

## Установка

Патч рассчитан на версии MySims и MySims Kingdom для Windows в Steam. Выберите **English** в настройках языка. Отдельный пункт «Русский» в меню не появится. Там, где ещё нет перевода, останется английский текст.

1. Закройте игру. Скачайте проект через **Code → Download ZIP** и распакуйте архив целиком.
2. Положите папку проекта рядом с `MySims.exe` или `MySimsKingdom.exe`. Имя папки может быть любым. Внутри неё должны находиться `Install.cmd`, `src`, `catalog` и `locales`. Для установки в обе игры сделайте по копии папки в каждой.
3. Откройте **Install.cmd**. Дождитесь сообщения **Installed**. Запустите игру с языком **English**. Если доступ к папке ограничен, запустите патч из доступного для записи места и передайте путь к игре, как в [инструкции для командной строки](TECHNICAL.md).
4. Чтобы убрать патч, закройте игру и запустите **Restore.cmd**. До восстановления не удаляйте папку `MySims-RU.backup` рядом с игрой.

Нужен .NET Framework 4.x с компилятором C#. При запуске командный файл собирает программу из исходников на вашем компьютере. Подключение к сети для установки не требуется.

Для полного набора доступных переводов Kingdom установите также MySims в той же библиотеке Steam. Если игры лежат отдельно, укажите папку MySims вручную. Подойдёт и старое издание для ПК с теми же русскими файлами. Без источника Kingdom получит только переводы участников. Патч не меняет исходные русские файлы, исполняемые файлы игр или сохранения.

**Совместимость.** Если версия файлов отличается или другой мод уже поменял их, программа остановится. [Что делать в таком случае](TECHNICAL.md#recovery).

## Приглашаем переводчиков

**Помогите уместить реплики в окошки Kingdom!** При проверке в игре выяснилось, что у некоторых русских реплик обрезается конец. Мы сократили часть длинных фраз, но их ещё нужно проверить в игре. Если заметите такую реплику, [расскажите, где она встретилась](../../issues/new?template=translation.md). Укажите героя и первые слова фразы. Особенно пригодятся снимок окна диалога и ваш вариант покороче, в котором герой всё ещё звучит как он сам.

В MySims уже переведена основная часть игры. В Kingdom по-русски можно пройти вступление, обучение и испытания со скипетром. Большинство следующих заданий и разговоров пока на английском.

Знакомы с каким-нибудь островом в Kingdom? Возьмите разговор или цепочку заданий, чтобы герои говорили последовательно. Можно начать с одной фразы. Полезны и отчёты о пропавших буквах, неверных кнопках и надписях, которые не помещаются на экране.

Запустите **Translate.cmd**. Редактор открывается локально в браузере. В нём можно искать фразы, сравнивать перевод с оригиналом и скачивать исправленный JSON. [Инструкция для первого pull request](CONTRIBUTING.md) · [MySims](locales/ru-RU/mysims) · [Kingdom](locales/ru-RU/kingdom)

| Игра | Из русской версии | Новые переводы | Осталось на английском | Служебные и защищённые | Всего |
| --- | ---: | ---: | ---: | ---: | ---: |
| MySims | 4 590 | 654 | 286 | 241 | 5 771 |
| MySims Kingdom | 405 | 1 506 | 7 638 | 266 | 9 815 |

Числа относятся к первой сборке с источником MySims. В них учтены все записи, включая титры и неиспользуемые реплики. В редакторе служебные строки не входят в расчёт. Новые переводы подготовлены с помощью ИИ и нуждаются в вычитке носителями языка и проверке в игре.

## English

This unofficial Windows patch uses the **English** slot in both Steam releases. Untranslated text stays in English. MySims has 5,244 records with Russian text. Kingdom has 1,911, including the opening and scepter trials. Most of Kingdom still needs translation. The numbers count string records, not play time.

1. Close the game and extract the entire project. Place the project folder alongside the game's executable. Repeat for the second game if desired.
2. Run **Install.cmd** in that folder, then play in **English**. The installer uses the Windows .NET Framework 4.x C# compiler. Keep the adjacent `MySims-RU.backup` folder for **Restore.cmd**.
3. Kingdom looks for MySims in the same Steam library. For a different library or an older PC installation, [pass its folder explicitly](TECHNICAL.md). Without a matching donor, Kingdom uses only the 1,506 community entries.

**Help shorten Kingdom dialogue.** Some Russian lines get cut off in the dialogue box. We’ve shortened a first batch and need playtesters. Please report the scene, speaker and first few words, ideally with a cropped screenshot. Shorter wording that keeps the character’s voice is especially welcome.

**Help finish the translation.** Run **Translate.cmd** to generate an offline editor with English context from your installation. Choose a scene, save the edited JSON to the matching game folder under `locales/ru-RU`, and open a pull request. AI-assisted drafts need native-speaker review and in-game layout testing. [Contribution guide](CONTRIBUTING.md) · [Comparison, verification and recovery](TECHNICAL.md)

Only the patch code, ID catalogs and community overrides belong in this repository. Leave generated game files, fonts, editor exports with English text and backups on your own computer. This is a fan project with no affiliation to EA or Maxis.
