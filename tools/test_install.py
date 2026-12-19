"""Windows integration checks against disposable copies. Does not launch either game."""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
TABLE = Path('data/GameData/TextEAGLE/pc')
FONT = Path('data/GameData/fonts')
LEGACY = Path('data/GameData/Text/pc')
RU_FONT = '0f4f7ff57ef2896735c4f78d9ed7012bc11fd7e943a18ee79f29481c39e39512'


def read(slot, kingdom):
    fmt = '>II' if kingdom else '<II'
    raw = (slot / 'eng_us.str').read_bytes()
    version, count = struct.unpack_from(fmt, raw)
    items = ET.parse(slot / 'eng_us.xml').getroot().find('ENG_US')
    assert version == (3 if kingdom else 1)
    assert count == len(items) == (9815 if kingdom else 5771)
    result = {}
    pos = 8
    for item in items:
        h, size = struct.unpack_from(fmt, raw, pos)
        pos += 8
        value = raw[pos:pos + size].decode('utf-8')
        pos += size
        assert raw[pos] == 0 and '\x00' not in value
        pos += 1
        assert item.findtext('text') == value.replace('\r\n', '\n')
        result[item.findtext('id')] = (h, value)
    assert pos == len(raw) and len(result) == len({v[0] for v in result.values()}) == count
    return result


def test(work, sources):
    mod = work / 'Mod files'
    for name in ('src', 'catalog', 'locales'):
        shutil.copytree(ROOT / name, mod / name)
    shutil.copyfile(ROOT / 'Run.cmd', mod / 'Run.cmd')
    exe = mod / '_local/RuPatch.exe'
    roots = [work / 'MySims', work / 'MySims Kingdom']
    for i, source in enumerate(sources):
        game = roots[i]
        files = [TABLE / ('eng_us.' + ext) for ext in ('str', 'xml')]
        if i:
            files += [FONT / 'TrebuchetEAbold.ttf', FONT / 'Montara-BoldGothic.ttf']
        else:
            files += [LEGACY / 'mspc_eng_us.str', LEGACY / 'mspc_rus_ru.str']
        for f in files:
            (game / f).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source / f, game / f)
        # Only the name is needed for title detection.
        (game / ('MySimsKingdom.exe' if i else 'MySims.exe')).touch()
    subprocess.run([os.environ['COMSPEC'], '/d', '/c', 'Run.cmd', 'check', '..\\MySims'],
                   cwd=mod, check=True)
    for i, game in enumerate(roots):
        def run(action, *args, fail=False):
            result = subprocess.run([str(exe), action, str(game), *args], capture_output=True)
            assert result.returncode == int(fail), (action, result.stdout, result.stderr)
            return result.stdout

        def snapshot():
            return {p.relative_to(game): p.read_bytes() for p in (game / 'data').rglob('*') if p.is_file()}

        slug = 'kingdom' if i else 'mysims'
        original = snapshot()
        before = read(game / TABLE, i)
        local = mod / '_local' / slug
        if i:
            run('check', '-')   # No MySims donor
        run('build')
        run('editor')
        assert snapshot() == original
        page = (local / 'Translate.html').read_text(encoding='utf-8')
        payload = re.search(r'<script id="data"[^>]*>([^<]+)</script>', page)[1]
        editor = json.loads(base64.b64decode(payload))
        assert len({row['id'] for row in editor}) == len(editor) > 5000
        run('install')
        after = read(game / TABLE, i)
        assert [(k, v[0]) for k, v in before.items()] == [(k, v[0]) for k, v in after.items()]
        for row in editor:
            key = row['id']
            assert before[key][1].replace('\r\n', '\n') == row['en']
            assert after[key][1].replace('\r\n', '\n') == (row['ru'] or row['base'] or row['en'])
        for key in before.keys() - {row['id'] for row in editor}:
            assert before[key] == after[key]
        installed = snapshot()
        assert len([p for p in original if original[p] != installed[p]]) == 2 + i
        if i:
            assert hashlib.sha256(installed[FONT / 'Montara-BoldGothic.ttf']).hexdigest() == RU_FONT
        run('install')
        assert snapshot() == installed
        target = game / TABLE / 'eng_us.str'
        target.write_bytes(b'other mod')
        conflict = snapshot()
        run('restore', fail=True)
        run('install', fail=True)
        assert snapshot() == conflict
        target.write_bytes(installed[TABLE / 'eng_us.str'])
        run('restore')
        assert snapshot() == original
        # Simulate the complete prebuilt folder on a clean copy, with its own backup.
        (game / 'MySims-RU.backup').rename(game / 'first-run')
        shutil.copytree(local / 'drop-in', game, dirs_exist_ok=True)
        assert snapshot() == installed
        run('restore')
        assert snapshot() == original
        # A bad contributor edit must fail before any file changes.
        row = next(r for r in editor if '$' in r['en'] and r['ru'])
        path = mod / 'locales/ru-RU' / slug / (row['group'] + '.json')
        text = path.read_bytes()
        table = json.loads(text)
        table[row['id']] = 'Ошибка'
        path.write_text(json.dumps(table), encoding='utf-8')
        run('install', fail=True)
        assert snapshot() == original
        path.write_bytes(text)
        print(f'{slug} passed  {len(before)} records, editor, install, conflict, restore, drop-in and invalid edit')


if __name__ == '__main__':
    if not __debug__:
        raise RuntimeError('Run tests without -O')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('mysims', type=Path)
    parser.add_argument('kingdom', type=Path)
    options = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix='mysims-ru-') as folder:
        test(Path(folder), [options.mysims, options.kingdom])
