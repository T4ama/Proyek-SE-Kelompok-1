"""Periksa dua arah termasuk komentar, string, nama berkas dan pengenal."""
import re
from pathlib import Path
from collections import Counter
import csv
import sys

root = Path(__file__).resolve().parent.parent
assets = root / "Assets"
data = assets / "Scripts" / "Data"
sources = set(data.rglob("*.cs")) | {root / "python" / n for n in ("server.py", "hysteresis.py")}
files = set(assets.rglob("*.cs")) | sources
names = {"Safepoint", "Simulation Room"}
for ext in ("*.unity", "*.prefab"):
    for file in assets.rglob(ext):
        names.update(x.strip() for x in re.findall(r"^  m_Name: (.+)$", file.read_text(encoding="utf-8-sig"), re.M) if x.strip())
terms = r"pemain|player|safepoint|simulation room|simulasi|Pintu|Kursi|Meja|Tumpukan|Plafon|Sirine|P_Fire|Panel|HUD|Tombol|Menu|tokoh|Kepala|Dinding|ExitZone|FireSource|SceneLoader|SceneDoor|RandomSpawnPoints|StartPoint|\b(Wall|Desk|Debris|Exit)\b"
blocked = re.compile(terms + r"|(?<!\w)(?:" + "|".join(map(re.escape, sorted(names))) + r")(?!\w)", re.I)
private = re.compile(r"kamera|camera|landmark|sensor|UdpTelemetryClient|TelemetryExtractor|TelemetryUdpSession|Python|mediapipe|WebCamTexture", re.I)
counts = Counter()
hits = 0
rows = []
for file in sorted(files):
    path = file.relative_to(root).as_posix()
    role = "data" if file in sources else "editor" if "Editor" in file.parts else "aplikasi"
    counts[role] += 1
    pattern = blocked if role == "data" else private
    findings = []
    for no, line in enumerate([file.name] + file.read_text(encoding="utf-8-sig").splitlines()):
        for match in pattern.finditer(line):
            findings.append(f"{no} {match.group()}")
    if role != "editor":
        hits += len(findings)
    rows.append((role, path, " | ".join(findings) or "bersih"))
if "--csv" in sys.argv:
    with (Path(__file__).parent / "Bukti" / "Audit-dua-lapis.csv").open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.writer(f)
        writer.writerow(("Peran", "Berkas", "Baris dan istilah"))
        writer.writerows(rows)
for role, path, result in rows:
    if result != "bersih":
        print(role, path, result)
print(f"{len(names)} nama | {dict(counts)} | {hits} temuan runtime")
sys.exit(int(hits != 0))

