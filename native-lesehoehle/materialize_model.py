"""Unpack the versioned Unity candidate without external services."""
from pathlib import Path
import gzip
import hashlib
import sys

a = Path(__file__).parent / 'Unity/Assets/Federfuchs/Art/reference-layout-correction.glb'
expected = '772c2d3b02f3b17c26e78b672c956f5c79b96862598a6c8b7de0e9dddeafb530'
if '--current' in sys.argv:
    a = a.with_name('reference-interactive-room.glb')
    expected = 'e2c7cfbfad16af9485a2bdf156e382e05f8d8a118f45259c478fd54591df8d23'
data = gzip.decompress(a.with_suffix('.glb.gz').read_bytes())
if not data.startswith(b'glTF') or hashlib.sha256(data).hexdigest() != expected:
    raise SystemExit('GLB checksum mismatch; nothing written.')
if a.exists() and a.read_bytes() != data:
    raise SystemExit('Different existing GLB: move it aside; nothing overwritten.')
if not a.exists():
    a.write_bytes(data)
print('Verified:', a)
