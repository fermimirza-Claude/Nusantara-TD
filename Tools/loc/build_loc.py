"""Membangun Scripts/Core/LocData.cs dari tabel terjemahan.
Kunci = isi literal sumber C# apa adanya (escape \\n tetap), nilai = Inggris (juga gaya literal C#).
Jalankan: python3 Tools/loc/build_loc.py  (butuh /tmp/disp.json hasil ekstraksi saat pembuatan,
atau berkas Tools/loc/pairs.json yang sudah dibekukan)."""
import json, os, sys, re
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
pairs_path = os.path.join(here, 'pairs.json')
if os.path.exists('/tmp/disp.json') and '--freeze' in sys.argv:
    from en_part1 import T1
    from en_part2 import T2, TX
    disp = json.load(open('/tmp/disp.json'))
    pairs = {}
    for tab in (T1, T2):
        for i, en in tab.items():
            if en is None: continue
            pairs[disp[i][0]] = en
    pairs.update(TX)
    json.dump(pairs, open(pairs_path, 'w'), ensure_ascii=False, indent=1, sort_keys=True)
pairs = json.load(open(pairs_path))
pairs = {k: v for k, v in pairs.items() if k != v and len(k) >= 2}
def lit(s):  # literal sumber -> literal C# aman (kutip ganda belum ter-escape)
    return re.sub(r'(?<!\\)"', r'\\"', s)
out = ['// DIBUAT OTOMATIS oleh Tools/loc/build_loc.py — ubah Tools/loc/pairs.json lalu jalankan ulang.',
       'namespace NusantaraTD', '{', '    public static partial class Loc', '    {',
       '        static readonly string[] Pairs = {']
for k in sorted(pairs, key=lambda x: (-len(x), x)):
    out.append('            "%s", "%s",' % (lit(k), lit(pairs[k])))
out += ['        };', '    }', '}', '']
dst = os.path.join(here, '..', '..', 'Assets', 'NusantaraTD', 'Scripts', 'Core', 'LocData.cs')
open(dst, 'w').write('\n'.join(out))
print('pairs', len(pairs), '->', os.path.normpath(dst))
