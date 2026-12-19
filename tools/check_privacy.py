"""Inspect the Git index without printing matching text or local file paths."""
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RULES = {
    'absolute local path': r'(?i)(?:\b[A-Z]:[\\/]|/(?:home|Users)/[^/\s]+/|file:/{2}|\\\\[^\\\s]+\\(?:Users|home)\\)',
    'email address': r'(?i)[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}\b',
    'possible credential': r'(?i)(?:\bgh[pousr]_[a-z0-9]{20,}|github_pat_[a-z0-9_]{20,}|-----BEGIN [^\n-]*PRIVATE KEY-----|https?://[^/\s]+:[^/\s]+@)',
    'local build': r'(?i)(?:^|/)(?:_local|Private|MySims-RU\.backup|drop-in|SimsRevData|data|\.idea|\.vscode|\.vs)(?:/|$)|(?:^|/)\.env(?:\.|$)|(?:^|[/-])Translate\.html$|\.(?:str|xml|ttf|exe|dll|zip|log|bak|installed|pyc)$',
}


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT)


def main():
    issues = 0
    files = git('ls-files', '--stage', '-z').split(b'\0')
    for record in filter(None, files):
        meta, name = record.split(b'\t', 1)
        mode, sha, stage = meta.decode('ascii').split()
        path = name.decode('utf-8')
        if mode not in ('100644', '100755') or stage != '0' or re.search(RULES['local build'], path):
            print('Excluded local file or unsupported entry in index')
            issues += 1
            continue
        blob = git('cat-file', 'blob', sha)
        try:
            content = blob.decode('utf-8')
            if '\0' in content:
                raise ValueError()
        except ValueError:
            print('Unexpected binary file in index')
            issues += 1
            continue
        for label, pattern in RULES.items():
            if label == 'local build':
                continue
            if re.search(pattern, path):
                print(f'Filename contains {label}')
                issues += 1
                continue
            match = re.search(pattern, content)
            if match:
                line = content.count('\n', 0, match.start()) + 1
                print(f'{path} line {line} — {label}')
                issues += 1
    if issues:
        raise SystemExit('Review the index before pushing.')
    print(f'Checked {len(files) - 1} tracked files.')


if __name__ == '__main__':
    main()
