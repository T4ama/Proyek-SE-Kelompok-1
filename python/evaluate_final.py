from itertools import groupby
from statistics import median

import joblib
from sklearn.metrics import classification_report, confusion_matrix

from evaluate_hysteresis import replay, transition_stats
from hysteresis import LABEL_TO_STATE, ORIGINAL_CONFIG
from split_playtest import split_by_session
from train import DEFAULT_MODEL
from validate_playtest import DEFAULT_DATA, read_playtest


def compare_test(model, rows):
    """Gunakan satu urutan probabilitas uji untuk ketiga versi."""
    _, test = split_by_session(rows)
    blocks = [session for session, _ in groupby(row[5] for row in test)]
    if len(blocks) != len(set(blocks)):
        raise ValueError("Sesi uji terpisah. Periksa urutan CSV.")
    if list(model.classes_) != list(LABEL_TO_STATE):
        raise ValueError("Urutan kelas model tidak sesuai dengan label playtest.")

    probabilities = model.predict_proba([row[:4] for row in test])
    raw, original = replay(test, probabilities, ORIGINAL_CONFIG)
    _, calibrated = replay(test, probabilities)
    return test, {
        "Random Forest": raw,
        "Histeresis awal": original,
        "Histeresis baru": calibrated,
    }


def print_results(test, outputs):
    sessions = [row[5] for row in test]
    actual = [row[4] for row in test]
    labels = list(LABEL_TO_STATE)
    names = list(LABEL_TO_STATE.values())
    print(f"Data uji | {len(set(sessions))} sesi | {len(test)} sampel")
    for name, predicted in outputs.items():
        matrix = confusion_matrix(actual, predicted, labels=labels)
        print(f"\n{name} | Benar {matrix.trace()}/{len(test)}")
        print(classification_report(actual, predicted, labels=labels, target_names=names,
                                    zero_division=0, digits=4))
        print("Baris aktual, kolom prediksi | " + " | ".join(names))
        print(matrix)
        changes, departures, delays = transition_stats(actual, predicted, sessions)
        print(f"Pergantian {changes} | Meninggalkan status benar saat label tetap {departures}")
        for label, state in LABEL_TO_STATE.items():
            hits = [delay for delay in delays[label] if delay is not None]
            lag = median(hits) if hits else "-"
            print(f"{state} | Segmen cocok {len(hits)}/{len(delays[label])} | Median jeda {lag} sampel")


if __name__ == "__main__":
    try:
        with DEFAULT_DATA.open(encoding="utf-8-sig", newline="") as stream:
            samples = read_playtest(stream)
        print_results(*compare_test(joblib.load(DEFAULT_MODEL), samples))
    except (OSError, ValueError) as error:
        raise SystemExit(f"Evaluasi akhir gagal. {error}") from error
