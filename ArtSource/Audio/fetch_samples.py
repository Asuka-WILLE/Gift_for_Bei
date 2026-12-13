"""Fetch the pinned CC0 instrument notes for score.py. No downloads at game runtime."""
from concurrent.futures import ThreadPoolExecutor
from hashlib import sha1
from pathlib import Path
from urllib.parse import quote
from urllib.request import urlopen

REVISION = '440300901dfe9275fd84e0b7763af1f8443ae62e'
BASE = f'https://raw.githubusercontent.com/sgossner/VSCO-2-CE/{REVISION}/'
DEST = Path('Builds/Samples')


def blob_id(data):
    return sha1(b'blob %d\0' % len(data) + data).hexdigest()


def fetch(line):
    expected, name = line.split('  ', 1)
    local = DEST / Path(name).name
    if local.exists():
        if blob_id(local.read_bytes()) != expected:
            raise ValueError(f'Unexpected existing sample: {local}')
        return
    for attempt in range(3):
        try:
            with urlopen(BASE + quote(name), timeout=45) as response:
                data = response.read()
            if blob_id(data) != expected:
                raise ValueError(f'Sample hash mismatch: {name}')
            local.write_bytes(data)
            return
        except OSError:
            if attempt == 2:
                raise


if __name__ == '__main__':
    DEST.mkdir(parents=True, exist_ok=True)
    samples = Path(__file__).with_name('samples.txt').read_text().splitlines()
    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(fetch, samples))
    print(f'Checked {len(samples)} samples.')
