from dataclasses import replace
from itertools import groupby
from statistics import median

from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import classification_report
from sklearn.model_selection import GroupKFold, cross_val_predict

from hysteresis import HysteresisConfig, HysteresisFilter, LABEL_TO_STATE, ORIGINAL_CONFIG
from split_playtest import split_by_session
from validate_playtest import DEFAULT_DATA, read_playtest


def replay(rows, probabilities, config=HysteresisConfig()):
    """Putar ulang urutan CSV tanpa memberi label aktual ke filter."""
    label_for = {name: label for label, name in LABEL_TO_STATE.items()}
    raw, filtered = [], []
    previous_session = None
    for row, scores in zip(rows, probabilities, strict=True):
        if row[5] != previous_session:
            state = HysteresisFilter(config=config)
            previous_session = row[5]
        label = max(LABEL_TO_STATE, key=scores.__getitem__)
        raw.append(label)
        filtered.append(label_for[state.update(label, scores[label], *row[:4])])
    return raw, filtered


def transition_stats(actual, predicted, sessions):
    """Jeda sampai cocok pertama kali setelah label berubah, None jika terlewat."""
    changes = departures = 0
    delays = {label: [] for label in LABEL_TO_STATE}
    for i in range(1, len(actual)):
        if sessions[i] == sessions[i - 1] and predicted[i] != predicted[i - 1]:
            changes += 1
            if actual[i] == actual[i - 1] == predicted[i - 1]:
                departures += 1

    for (session, label), indices in groupby(range(len(actual)), key=lambda i: (sessions[i], actual[i])):
        segment = list(indices)
        start = segment[0]
        if start == 0 or session != sessions[start - 1]:
            continue
        delay = next((i - start for i in segment if predicted[i] == label), None)
        delays[label].append(delay)
    return changes, departures, delays


def compare_rules(train, probabilities, actual, sessions):
    walk = replace(ORIGINAL_CONFIG, hesitation_speed=2.2)
    candidates = {
        "Awal": ORIGINAL_CONFIG,
        "Jalan": walk,
        "Jalan + omega 45": replace(walk, hesitation_omega=45),
        "Jalan + R ragu 1": replace(walk, hesitation_turns=1),
        "Jalan + R panik 1": replace(walk, panic_turns=1),
        "Jalan + conf 80%": replace(walk, hesitation_confidence=0.80),
        "Jalan + 2 jendela": replace(walk, hesitation_windows=2),
        "Jalan + 4 jendela": replace(walk, hesitation_windows=4),
        "Kalibrasi aktif": HysteresisConfig(),
    }
    print("\nJalan = v < 2.2 m/s untuk indikator Ragu-Ragu. Recall T/R/P dalam persen.")
    print("Keliru = meninggalkan status benar saat label tetap. Jeda R dalam sampel.")
    print("Aturan                MacroF1    T     R     P    Ganti  Keliru  R cocok  Jeda R")
    for name, config in candidates.items():
        _, predicted = replay(train, probabilities, config)
        report = classification_report(actual, predicted, output_dict=True, zero_division=0)
        changes, departures, delays = transition_stats(actual, predicted, sessions)
        hits = [d for d in delays[1] if d is not None]
        recall = " ".join(f"{report[str(k)]['recall'] * 100:5.1f}" for k in LABEL_TO_STATE)
        print(f"{name:22} {report['macro avg']['f1-score']:7.2%} {recall} "
              f"{changes:6} {departures:7} {len(hits):5}/{len(delays[1])} {median(hits) if hits else '-':>6}")


def evaluate(rows):
    train, _ = split_by_session(rows)
    sessions = [row[5] for row in train]
    actual = [row[4] for row in train]
    blocks = [list(group) for _, group in groupby(train, key=lambda row: row[5])]
    if len(blocks) != len(set(sessions)):
        raise ValueError("Baris satu sesi terpisah. Periksa urutan CSV.")
    if any({row[4] for row in block} != LABEL_TO_STATE.keys() for block in blocks):
        raise ValueError("Validasi ini menggunakan sesi dengan ketiga kelas.")

    # Setiap baris diprediksi oleh model yang tidak dilatih dengan sesi baris itu.
    probabilities = cross_val_predict(
        RandomForestClassifier(n_estimators=100, random_state=42),
        [row[:4] for row in train], actual, groups=sessions,
        cv=GroupKFold(n_splits=4), method="predict_proba",
    )
    raw, filtered = replay(train, probabilities)
    print(f"Validasi 4 putaran, {len(blocks)} sesi, {len(train)} sampel")
    for name, predicted in (("Random Forest", raw), ("Histeresis", filtered)):
        report = classification_report(actual, predicted, output_dict=True, zero_division=0)
        changes, departures, delays = transition_stats(actual, predicted, sessions)
        print(f"\n{name} | Akurasi {report['accuracy']:.2%} | Macro F1 {report['macro avg']['f1-score']:.2%}")
        print(f"Pergantian {changes} | Meninggalkan label benar saat label tetap {departures}")
        for label, state in LABEL_TO_STATE.items():
            scores = report[str(label)]
            hits = [d for d in delays[label] if d is not None]
            lag = median(hits) if hits else "-"
            print(f"{state} | Recall {scores['recall']:.2%} | F1 {scores['f1-score']:.2%} | "
                  f"Segmen cocok {len(hits)}/{len(delays[label])} | Median jeda {lag} sampel")
    compare_rules(train, probabilities, actual, sessions)


if __name__ == "__main__":
    try:
        with DEFAULT_DATA.open(encoding="utf-8-sig", newline="") as stream:
            evaluate(read_playtest(stream))
    except (OSError, ValueError) as error:
        raise SystemExit(f"Evaluasi gagal. {error}") from error
