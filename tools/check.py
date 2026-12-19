"""Check both Russian locale trees without game files. Python 3.9+."""
import csv
import json
import re
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOKEN = re.compile(r'\$[a-zA-Z0-9_]+\$|\[(?:Sim [Nn]ame|town name)\]|%s|<[^>\r\n]+>|\x60|\\+n')
BAD = re.compile(r'[\x00-\x09\x0b-\x1f\ufffd-\uffff\ud800-\udfff]')


def unique(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate key {key}")
        result[key] = value
    return result


def require(ok, message):
    if not ok:
        raise ValueError(message)


def validate(game, count):
    with (ROOT / 'catalog' / (game + '.tsv')).open(encoding='utf-8', newline='') as source:
        catalog = list(csv.DictReader(source, delimiter='\t'))
    require(len(catalog) == len({row['id'] for row in catalog}) == count, f'{game} catalog IDs')
    directory = ROOT / 'locales' / 'ru-RU' / game
    groups = {r['group'] for r in catalog} - {'-'}
    require(groups == {p.stem for p in directory.glob('*.json')}, f'{game} group names')
    totals = Counter()
    print(f'\n{game}                       manual   legacy     open')
    for group in sorted(groups):
        path = directory / (group + '.json')
        text = path.read_text(encoding='utf-8-sig')
        values = json.loads(text, object_pairs_hook=unique)
        rows = [r for r in catalog if r['group'] == group]
        require(list(values) == [r['id'] for r in rows], f'{path} keys or key order changed')
        stats = Counter()
        for row in rows:
            key = row['id']
            msg = f'{path.name}  {key}'
            value = values[key]
            require(isinstance(value, str), f'{msg} must be a string')
            if not value:
                stats['legacy' if row['legacy_key'] != '-' else 'open'] += 1
                continue
            require(bool(value.strip()) and not BAD.search(value), f'{msg} has invalid characters')
            expected = row['tokens']
            actual = '|'.join(sorted(TOKEN.findall(value)))
            require(actual == expected and all(value.count(x) == expected.count(x) for x in '$<>'),
                    f'{msg} expected tokens {expected!r}, found {actual!r}')
            stats['manual'] += 1
        totals.update(stats)
        print(f"{group:26} {stats['manual']:7} {stats['legacy']:8} {stats['open']:8}")
    print(f"{'Total':26} {totals['manual']:7} {totals['legacy']:8} {totals['open']:8}")
    print(f"{count - sum(totals.values())} protected rows")


if __name__ == '__main__':
    validate('mysims', 5771)
    validate('kingdom', 9815)
