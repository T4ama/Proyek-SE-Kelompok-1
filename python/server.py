from collections.abc import Callable
import json
from math import isfinite
import socket
from time import monotonic

from hysteresis import HysteresisFilter, LABEL_TO_STATE


HOST = "127.0.0.1"
MAX_PACKET_SIZE = 4096
MAX_WINDOW_GAP = 0.9
MAX_FLOAT32 = 3.4028234663852886e38  # Batas masukan pohon keputusan scikit-learn.


def make_predictor(model):
    if (getattr(model, "n_features_in_", None) != 4
            or set(getattr(model, "classes_", ())) != set(LABEL_TO_STATE)
            or not callable(getattr(model, "predict_proba", None))):
        raise ValueError("Model harus mendukung predict_proba dengan 4 fitur dan kelas 0, 1, 2.")

    def predict(features):
        probabilities = model.predict_proba([features])[0]
        best = probabilities.argmax()
        return int(model.classes_[best]), float(probabilities[best])

    return predict


def decode_packet(packet: bytes) -> tuple[tuple[float, float, int, int], int | None, bool | None]:
    if len(packet) > MAX_PACKET_SIZE:
        raise ValueError("Paket telemetri melebihi 4096 byte.")

    try:
        payload = json.loads(packet.decode("utf-8"))
        features = payload.get("features") if isinstance(payload, dict) else None
        if not isinstance(features, list) or len(features) != 4:
            raise ValueError("Paket harus memuat empat fitur.")
        if any(type(value) not in (int, float) or not isfinite(value) or not 0 <= value <= MAX_FLOAT32
               for value in features):
            raise ValueError("Fitur harus berupa angka nonnegatif dalam rentang float32.")
    except (OverflowError, RecursionError) as error:
        raise ValueError("Paket telemetri di luar batas.") from error

    v, omega, c_count, r_count = features
    if c_count % 1 or r_count % 1:
        raise ValueError("C dan R harus bilangan bulat.")
    run_id = payload.get("run_id")
    if "run_id" in payload and (type(run_id) is not int or not 0 < run_id < 2**63):
        raise ValueError("run_id harus berupa bilangan bulat positif 64 bit.")
    look = payload.get("hesitation_look")
    if "hesitation_look" in payload and not isinstance(look, bool):
        raise ValueError("hesitation_look harus berupa boolean.")
    return (float(v), float(omega), int(c_count), int(r_count)), run_id, look


def decode_features(packet: bytes) -> tuple[float, float, int, int]:
    return decode_packet(packet)[0]


def run_server(
    predict: Callable[[tuple[float, float, int, int]], tuple[int, float]],
    recv_port: int = 5005,
    send_port: int = 5006,
) -> None:
    """Jalankan UDP lokal dengan fungsi yang mengembalikan kelas dan confidence."""
    hysteresis = HysteresisFilter()
    client_address = None
    current_run = None
    last_window_at = None

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind((HOST, recv_port))
        sock.settimeout(MAX_WINDOW_GAP)
        print(f"UDP menerima di {HOST}:{sock.getsockname()[1]}", flush=True)

        while True:
            try:
                packet, address = sock.recvfrom(65535)
            except (TimeoutError, ConnectionResetError):
                hysteresis.interrupt()
                last_window_at = None
                continue
            except KeyboardInterrupt:
                return

            received_at = monotonic()
            try:
                features, run_id, look = decode_packet(packet)
            except ValueError:
                if address == client_address:
                    hysteresis.interrupt()
                    last_window_at = None
                continue

            # Paket terlambat dari permainan sebelumnya tidak boleh mereset sesi aktif.
            if address == client_address and current_run is not None and (
                run_id is None or run_id < current_run
            ):
                continue
            if address != client_address or run_id != current_run:
                hysteresis = HysteresisFilter()
                current_run = run_id
            elif last_window_at is not None and received_at - last_window_at > MAX_WINDOW_GAP:
                hysteresis.interrupt()

            client_address = address
            last_window_at = received_at
            predicted_label, confidence = predict(features)
            response = {
                "state": hysteresis.update(predicted_label, confidence, *features, hesitation_look=look),
                "predicted_state": LABEL_TO_STATE[predicted_label],
                "confidence": confidence,
            }
            if run_id is not None:
                response["run_id"] = run_id
            try:
                sock.sendto(json.dumps(response).encode("utf-8"), (address[0], send_port))
            except ConnectionResetError:
                hysteresis.interrupt()
                last_window_at = None


if __name__ == "__main__":
    import joblib
    from train import DEFAULT_MODEL

    try:
        model = joblib.load(DEFAULT_MODEL)
        run_server(make_predictor(model))
    except (OSError, ValueError, EOFError) as error:
        raise SystemExit(f"Server AI gagal dijalankan. {error}") from error
    except KeyboardInterrupt:
        pass
