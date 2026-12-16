import argparse
from collections import Counter, defaultdict
from pathlib import Path
from random import Random

from hysteresis import LABEL_TO_STATE
from validate_playtest import DEFAULT_DATA, Sample, read_playtest


def split_by_session(samples: list[Sample]) -> tuple[list[Sample], list[Sample]]:
    """Pisahkan sesi utuh dengan jumlah sampel uji sedekat mungkin ke 20%."""
    groups = defaultdict(list)
    for *_, label, session in samples:
        groups[session].append(label)

    sessions = sorted(groups)
    Random(42).shuffle(sessions)
    # Dua pilihan dengan jumlah uji dan cakupan kelas yang sama punya opsi lanjutan identik.
    states = {(0, frozenset(), frozenset()): ()}
    for session in sessions:
        labels = frozenset(groups[session])
        size = len(groups[session])
        next_states = {}
        for (count, train_labels, test_labels), chosen in states.items():
            next_states.setdefault((count, train_labels | labels, test_labels), chosen)
            next_states.setdefault((count + size, train_labels, test_labels | labels),
                                   chosen + (session,))
        states = next_states

    valid = ((count, chosen) for (count, train_labels, test_labels), chosen in states.items()
             if train_labels == test_labels == LABEL_TO_STATE.keys())
    best = min(valid, key=lambda option: abs(option[0] - len(samples) / 5), default=None)
    if best is None:
        raise ValueError("Tidak bisa membagi sesi dengan tiga kelas di kedua kelompok. "
                         "Tambahkan sesi Play terpisah.")

    test_sessions = set(best[1])
    train = [row for row in samples if row[5] not in test_sessions]
    test = [row for row in samples if row[5] in test_sessions]
    return train, test


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Periksa pembagian sesi playtest.")
    parser.add_argument("--data", type=Path, default=DEFAULT_DATA)
    args = parser.parse_args()
    try:
        with args.data.open(encoding="utf-8-sig", newline="") as stream:
            samples = read_playtest(stream)
        train, test = split_by_session(samples)
    except (OSError, ValueError) as error:
        parser.exit(1, f"Gagal membagi data playtest. {error}\n")

    for name, rows in (("Latih", train), ("Uji", test)):
        sessions = {row[5] for row in rows}
        counts = Counter(row[4] for row in rows)
        print(f"{name} - {len(rows)} sampel ({len(rows) / len(samples):.1%}), {len(sessions)} sesi")
        for label, state in LABEL_TO_STATE.items():
            print(f"  {state} = {counts[label]}")
