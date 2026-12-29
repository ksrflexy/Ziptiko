"""Repackage existing, checked preview binaries under the Ziptiko product names."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

downloads = Path(__file__).resolve().parents[1] / "downloads"
expected = {n: h for h,n in (line.split() for line in (downloads / "SHA256SUMS.txt").read_text().splitlines())}
tools = {
    "Pulse": "Monitor", "Orbit": "Dock", "Relay": "Connect", "Atlas": "Space",
    "Wave": "Audio", "Lens": "Launcher", "Gauge": "Memory", "Sweep": "Cleaner", "Trace": "ApiStudio"
}
package = {}
digests = []
def bundle(name, files):
    path = downloads / name
    with ZipFile(path, "w") as z:
        for filename, data in sorted(files.items()):
            entry = ZipInfo(filename, date_time=(2026,12,30,0,0,0))
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            z.writestr(entry, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(path) as z:
        assert z.testzip() is None and set(z.namelist()) == set(files)
        for filename, data in files.items():
            assert z.read(filename) == data
    digests.append(sha256(path.read_bytes()).hexdigest()+"  "+name)

for brand, old in tools.items():
    file = downloads / ("Flexy"+old+".zip")
    if sha256(file.read_bytes()).hexdigest() != expected[file.name]:
        raise ValueError("Source hash mismatch: " + file.name)
    with ZipFile(file) as z:
        files = {n:z.read(n) for n in z.namelist()}
    assert "Flexy"+old+".exe" in files
    guide = ("Ziptiko "+brand+"   /   0.9.0   /   Windows x64\n\n"
             "Klasörü ayıkla ve Flexy"+old+".exe dosyasını aç. Ziptiko araçları bu sürümde Flexy adını taşır.\n"
             "Extract the folder and open Flexy"+old+".exe. This preview retains the Flexy application name.\n\n")
    files["START.txt"] = (guide + files["START.txt"].decode("utf-8-sig")).encode("utf-8-sig")
    bundle("Ziptiko"+brand+".zip", files)
    package.update({brand+"/"+n:b for n,b in files.items()})

package["START.txt"] = ("Ziptiko   /   Windows 10-11 x64   /   0.9.0\n"
    "https://github.com/ksrflexy/Flexy-Desktop\n\n"
    "Tümünü ayıkla. İstediğin aracın klasöründeki START.txt dosyasını oku. Bu ön sürümde uygulamalar Flexy adını taşır.\n"
    "Extract all. Read START.txt in the chosen folder. The applications in this preview retain their Flexy names.\n\n"
    + "\n".join(f"{b:10}   Flexy{old}.exe" for b,old in tools.items())+
    "\n\n.NET Framework 4.8  /  İmzasız ön sürüm  /  Unsigned preview\n").encode("utf-8-sig")
bundle("Ziptiko-Windows-x64.zip",package)
(downloads/"Ziptiko-SHA256.txt").write_text("\n".join(digests)+"\n",encoding="ascii")
