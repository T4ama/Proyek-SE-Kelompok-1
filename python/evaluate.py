import joblib
from sklearn.metrics import classification_report, confusion_matrix

from hysteresis import LABEL_TO_STATE
from split_playtest import split_by_session
from train import DEFAULT_MODEL
from validate_playtest import DEFAULT_DATA, read_playtest


def evaluate_model(model, samples):
    """Ukur prediksi model sebelum histeresis pada sesi uji Tahap 9.2."""
    _, test = split_by_session(samples)
    actual = [row[4] for row in test]
    predicted = model.predict([row[:4] for row in test])
    labels = list(LABEL_TO_STATE)
    report = classification_report(
        actual, predicted, labels=labels, target_names=list(LABEL_TO_STATE.values()),
        output_dict=True, zero_division=0,
    )
    return report, confusion_matrix(actual, predicted, labels=labels)


if __name__ == "__main__":
    try:
        with DEFAULT_DATA.open(encoding="utf-8-sig", newline="") as stream:
            samples = read_playtest(stream)
        report, matrix = evaluate_model(joblib.load(DEFAULT_MODEL), samples)
    except (OSError, ValueError) as error:
        raise SystemExit(f"Evaluasi gagal. {error}") from error

    print(f"Akurasi {report['accuracy']:.2%} ({matrix.trace()}/{matrix.sum()} sampel uji)")
    print(f"{'Kelas':14} {'Precision':>10} {'Recall':>10} {'F1':>10} {'Sampel':>8}")
    for name in [*LABEL_TO_STATE.values(), "macro avg", "weighted avg"]:
        row = report[name]
        print(f"{name:14} {row['precision']:10.2%} {row['recall']:10.2%} "
              f"{row['f1-score']:10.2%} {row['support']:8.0f}")

    print("\nConfusion matrix (baris aktual, kolom prediksi)")
    print(f"{'':14}" + "".join(f"{name:>12}" for name in LABEL_TO_STATE.values()))
    for name, counts in zip(LABEL_TO_STATE.values(), matrix):
        print(f"{name:14}" + "".join(f"{count:12}" for count in counts))
