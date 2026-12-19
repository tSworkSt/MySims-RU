# How the patch works

## Command line

Use Command Prompt from the extracted project directory on Windows. The folder argument is the game root containing its EXE. The optional second folder is a MySims donor and can point to Steam MySims or the older PC version. Dragging a game folder onto Install.cmd or Restore.cmd also supplies the target path.

These examples assume that the project folder sits beside both game folders in the same Steam library. Run one command at a time for the game you want. If the project is inside the game folder, omit the paths to use automatic detection.

```bat
Run.cmd check "..\MySims"
Run.cmd check "..\MySims Kingdom" "..\MySims"
Run.cmd install "..\MySims"
Run.cmd install "..\MySims Kingdom"
Run.cmd restore "..\MySims Kingdom"
Run.cmd restore "..\MySims"
```

| Command | Effect |
| --- | --- |
| `check` | Compile, read verified originals, resolve translations and validate an in-memory build. No game files written. |
| `editor` | Write `_local/<game>/Translate.html` containing local English and Russian context. Translate.cmd also opens it. |
| `build` | Write a private copy under `_local/<game>/drop-in`, including originals and install receipts for recovery. Keep private. |
| `install` | Preflight every target, save verified originals, then replace the text tables and, in Kingdom, one font. Run again to apply updated translations. |
| `restore` | Restore recognized files from verified originals. The backup remains available. No donor files are required. |

The default target is the parent of the project folder. Kingdom looks for a sibling folder named `MySims`. If absent, it prints a notice and uses community entries only. Passing `-` as the donor explicitly selects that mode. After choosing a donor in a different location, pass it again for subsequent builds, editor sessions or installs.

## What was compared

The inspected original PC installation has 22 PC languages. Its English and Russian `.str` and `.xml` files are byte-identical to their four counterparts under Steam MySims `data/GameData/Text/pc`. Thus the original disc installation is optional. Kingdom's bundled Wii text includes 14 language pairs and no Russian. Each Steam PC TextEAGLE directory has eight language pairs and no Russian pair.

The comparison uses XML IDs and the corresponding decoded English text. CRLF and LF are treated as the same line break for comparison. The baseline for Kingdom is its own Wii English file, which is useful for tracking changes and does not provide a Russian translation.

| English inventory | PC MySims → Steam MySims | Wii Kingdom → Steam Kingdom |
| --- | ---: | ---: |
| Older records | 5,378 | 9,496 |
| Same ID and English text | 5,263 | 9,369 |
| Same ID, revised English | 90 | 104 |
| New IDs in the Steam file | 418 | 342 |
| Older IDs omitted on Steam | 25 | 23 |
| Steam records | 5,771 | 9,815 |

Only 213 Kingdom records share both ID and text with PC MySims. Many are keyboard symbols or internal values. In PC MySims itself, 779 entries in the Russian table are identical to the English ones. Neither ID counts nor old table sizes measure Russian coverage.

For the first release, all editable new or changed IDs outside credits have Russian text with a donor. The remaining new English entries are 118 MySims and 148 Kingdom credit lines. Some older entries are names, unused prompts or test strings. Run `python tools/check.py` for current progress by file.

## Data flow

1. Recognize stock English XML and STR files by SHA-256. If already installed, read the saved originals after verifying the live changes. Source fingerprints in [Patch.cs](src/Patch.cs), [Tables.cs](src/Tables.cs) and [Font.cs](src/Font.cs) identify the builds supported here.
2. Each row of `catalog/<game>.tsv` records the XML ID, editable group or a dash, comparison status, optional legacy STR key in hexadecimal, and a placeholder signature. Catalogs contain identifiers and formatting information. Game text comes from the user's installation.
3. For an inherited translation the donor English text must equal the current text. The initial mapping uses the same ID where possible, then unambiguous exact English matches with context checks. No fuzzy matching. At runtime the catalog fixes the donor for each ID. Missing mappings, missing donor data in community-only mode and unmatched entries use English.
4. A nonempty Russian JSON override takes priority. The builder checks dynamic variables, callouts, special bracketed names, markup, literal line-break escapes, backticks and repeated placeholders. A dash in the group column protects file paths, keyboard characters, URLs, some credits and other non-dialogue data.
5. The builder preserves the target's record order and 32-bit keys. Each STR starts with a 32-bit version and count. Each record contains a 32-bit key, a 32-bit UTF-8 byte length, the text and a zero terminator. MySims uses little-endian v1 and LF. Kingdom uses big-endian v3 and CRLF. XML stays in the English language element. The generated pair is decoded again and compared record by record before installation.

## Language selection and fonts

Both PC executables contain references to `GameData/TextEAGLE/pc/eng_us.str`. MySims also references a Russian path, but the inspected PC files do not establish an accessible selector for it. No equivalent PC Russian STR path was found in the inspected Kingdom EXE. This patch uses English for both and leaves the other language slots alone.

The MySims English face `trebucbd.ttf` covers Russian. Static inspection of the Kingdom PC language table indicates that English uses Montara Gothic, which lacks Cyrillic. For that game the patch aliases the locally installed Trebuchet EA Bold font under the name expected by the game. It rebuilds the font name table and checksums, retaining the source glyphs. All 66 Russian uppercase and lowercase letters were found, including Ё and ё. No fonts are installed in Windows. The substitute can affect spacing anywhere the game uses this face.

## Recovery

Close the game before every change. The installer refuses an unknown live file, mismatched source, corrupt backup or incompatible build. It stages each change beside the destination and checks the result, with rollback on an ordinary write failure. An interrupted install can be retried if the files still match a known state.

If the live file is missing or another mod edited it, first preserve that mod's files. For manual recovery on the **same build**, use these paths relative to the game root.

| Saved file under `MySims-RU.backup` | Destination |
| --- | --- |
| `eng_us.str` | `data/GameData/TextEAGLE/pc/eng_us.str` |
| `eng_us.xml` | `data/GameData/TextEAGLE/pc/eng_us.xml` |
| `Montara-BoldGothic.ttf` | Kingdom only, `data/GameData/fonts/Montara-BoldGothic.ttf` |

If Steam has updated the game, avoid copying older files onto the newer build. Preserve other mods before using Steam's file verification. It can replace edited files. Recheck the new tables, catalogs and font versions before supporting a new build.

## Verification and limits

The included test uses disposable copies of the tables and fonts with empty EXE markers. It checks installation, reinstallation, third-party changes, exact restoration, the private build, editor data and rejection of invalid translations. Run it from a writable Windows folder with Python 3.9 or later and both Steam games installed.

```bat
python tools\check.py
python tools\test_install.py "..\MySims" "..\MySims Kingdom"
```

The automated checks do not launch either game. A player confirmed that Russian text displays in Kingdom and that some dialogue gets cut off. The first editing pass shortened 33 longer entries without changing the font, box dimensions or page breaks. These are candidates selected by length. The exact affected lines and the revised layout still need in-game verification. Check character names, controller prompts and the last word of each page. The patch does not change videos, artwork containing text, achievements, launcher text, platform overlays or saves.
