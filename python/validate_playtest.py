import argparse
from collections import Counter
import csv
from math import isfinite
from pathlib import Path
from typing import TextIO

from hysteresis import LABEL_TO_STATE


DEFAULT_DATA = Path(__file__).resolve().parent / "data" / "evacuation_playtest.csv"
HEADER = ["v", "omega", "C", "R", "label", "session_id"]
Sample = tuple[float, float, int, int, int, str]


def read_playtest(stream: TextIO) -> list[Sample]:
    reader = csv.reader(stream, strict=True)
    samples = []
    try:
        if next(reader, None) != HEADER:
            raise ValueError(f"Baris 1 harus berisi {','.join(HEADER)}.")
        for row in reader:
            line = reader.line_num
            if len(row) != len(HEADER):
                raise ValueError(f"Baris {line} harus berisi enam kolom.")
            row = [field.strip() for field in row]
            for column, field in zip(HEADER, row):
                if not field:
                    raise ValueError(f"Baris {line}, kolom {column} kosong.")

            features = []
            for column, field in zip(HEADER[:4], row[:4]):
                try:
                    value = float(field)
                except ValueError:
                    raise ValueError(f"Baris {line}, kolom {column} harus berupa angka.") from None
                if not isfinite(value) or value < 0:
                    raise ValueError(f"Baris {line}, kolom {column} harus berhingga dan nonnegatif.")
                if column in ("C", "R") and not value.is_integer():
                    raise ValueError(f"Baris {line}, kolom {column} harus bilangan bulat.")
                features.append(value)

            v, omega, c, r = features
            if row[4] not in ("0", "1", "2"):
                raise ValueError(f"Baris {line}, label harus 0, 1, atau 2.")
            samples.append((v, omega, int(c), int(r), int(row[4]), row[5]))
    except csv.Error as error:
        raise ValueError(f"Baris {reader.line_num}, format CSV rusak ({error}).") from error

    if not samples:
        raise ValueError("CSV hanya berisi header. Belum ada sampel playtest.")
    return samples


def report(samples: list[Sample]) -> bool:
    """Periksa syarat minimum cakupan sesi sebelum mencoba pembagian data."""
    counts = Counter()
    sessions = {label: set() for label in LABEL_TO_STATE}
    for *_, label, session in samples:
        counts[label] += 1
        sessions[label].add(session)

    total = len(samples)
    print(f"Format valid. {total} sampel dari {len(set.union(*sessions.values()))} sesi.")
    for label, name in LABEL_TO_STATE.items():
        count = counts[label]
        print(f"{name} {count} sampel ({count / total:.1%}), {len(sessions[label])} sesi")

    insufficient = [name for label, name in LABEL_TO_STATE.items() if len(sessions[label]) < 2]
    if insufficient:
        print(f"Belum cukup sesi untuk {', '.join(insufficient)}. "
              "Tiap kelas perlu muncul di minimal dua sesi Play yang berbeda.")
        return False
    print("Cakupan sesi minimum terpenuhi. Pembagian data belum diuji.")
    return True


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Periksa CSV playtest IgnisEscape.")
    parser.add_argument("--data", type=Path, default=DEFAULT_DATA, help="Lokasi file CSV playtest.")
    args = parser.parse_args()
    try:
        with args.data.open(encoding="utf-8-sig", newline="") as stream:
            samples = read_playtest(stream)
    except FileNotFoundError:
        parser.exit(1, f"File playtest belum ditemukan di {args.data}.\n")
    except (OSError, ValueError) as error:
        parser.exit(1, f"Gagal membaca {args.data}. {error}\n")
    if not report(samples):
        raise SystemExit(1)
