from pathlib import Path
from tempfile import NamedTemporaryFile

import joblib
from sklearn.ensemble import RandomForestClassifier

from split_playtest import split_by_session
from validate_playtest import DEFAULT_DATA, read_playtest


DEFAULT_MODEL = Path(__file__).resolve().parent / "model" / "behavior_model.pkl"


def train_model(data_path: Path, model_path: Path) -> tuple[int, int]:
    with data_path.open(encoding="utf-8-sig", newline="") as stream:
        train, test = split_by_session(read_playtest(stream))

    features = [row[:4] for row in train]  # v, omega, C, R
    labels = [row[4] for row in train]
    forest = RandomForestClassifier(n_estimators=100, random_state=42)
    forest.fit(features, labels)

    # Ganti model lama hanya setelah penulisan model baru selesai.
    model_path.parent.mkdir(parents=True, exist_ok=True)
    with NamedTemporaryFile(dir=model_path.parent, delete=False) as stream:
        temporary = Path(stream.name)
    try:
        joblib.dump(forest, temporary, compress=3)
        temporary.replace(model_path)
    finally:
        temporary.unlink(missing_ok=True)
    return len(train), len(test)


if __name__ == "__main__":
    try:
        trained, reserved = train_model(DEFAULT_DATA, DEFAULT_MODEL)
    except (OSError, ValueError) as error:
        raise SystemExit(f"Pelatihan gagal. {error}") from error
    print(f"Latih {trained} sampel. Disisihkan untuk evaluasi {reserved} sampel.")
    print(f"Model tersimpan di {DEFAULT_MODEL}")
