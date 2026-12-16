import json
from pathlib import Path
from queue import Queue
import socket
import subprocess
import sys
from threading import Thread
from time import sleep
import unittest

from sklearn.tree import DecisionTreeClassifier

from server import decode_features, make_predictor


class UdpServerTests(unittest.TestCase):
    def test_predictor_returns_winning_class_and_probability(self):
        features = (1.7, 70, 0, 0)
        model = DecisionTreeClassifier().fit([features] * 4, [0, 1, 1, 2])
        predict = make_predictor(model)
        self.assertEqual(predict(features), (1, 0.5))

    def test_incompatible_model_is_rejected_before_listening(self):
        for width, labels in [(3, [0, 1, 2]), (4, [0, 1, 3])]:
            model = DecisionTreeClassifier().fit([[0] * width] * 3, labels)
            with self.subTest(width=width, labels=labels), self.assertRaises(ValueError):
                make_predictor(model)

    def test_decode_features_rejects_invalid_packets(self):
        for packet in (
            b"not JSON",
            b'{"features": [1, 2, 3]}',
            b'{"features": [true, 2, 3, 4]}',
            b'{"features": [-1, 2, 3, 4]}',
            b'{"features": [NaN, 2, 3, 4]}',
            b'{"features": [1, Infinity, 3, 4]}',
            b'{"features": [1e100, 0, 0, 0]}',
            b'{"features": [1, 2, 3.5, 4]}',
            b'{"features": [1, 2, 3, 4], "run_id": true}',
            b'{"features": [1, 2, 3, 4], "run_id": -1}',
            b'{"features": [1, 2, 3, 4], "hesitation_look": "false"}',
            b'{"features": [1, 2, 3, 4], "hesitation_look": 1}',
            b'{"features": [1, 2, 3, 4]}'.ljust(4097),
        ):
            with self.subTest(packet=packet[:60]):
                with self.assertRaises(ValueError):
                    decode_features(packet)

    def test_loopback_replies_and_restarts_streak_after_invalid_packet_and_gap(self):
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as client:
            client.bind(("127.0.0.1", 0))
            client.settimeout(2)
            script = (
                "from server import run_server; import sys; "
                "run_server(lambda features: (1, 0.85) if features == (0.64, 55, 0, 0) "
                "else (0, 1.0), recv_port=0, send_port=int(sys.argv[1]))"
            )
            with subprocess.Popen(
                [sys.executable, "-B", "-c", script, str(client.getsockname()[1])],
                cwd=Path(__file__).parent,
                stdout=subprocess.PIPE,
                text=True,
            ) as server:
                try:
                    ready = Queue()
                    Thread(target=lambda: ready.put(server.stdout.readline()), daemon=True).start()
                    address = ("127.0.0.1", int(ready.get(timeout=5).rsplit(":", 1)[-1]))
                    packet = b'{"features": [0.64, 55, 0, 0]}'

                    def check_reply(state, run_id=None):
                        client.sendto(packet, address)
                        response, sender = client.recvfrom(4096)
                        self.assertEqual(sender, address)
                        self.assertEqual(json.loads(response), {
                            "state": state, "predicted_state": "Ragu-Ragu", "confidence": 0.85,
                            **({"run_id": run_id} if run_id is not None else {}),
                        })

                    check_reply("Tenang")
                    check_reply("Tenang")
                    client.sendto(b"invalid", address)
                    check_reply("Tenang")
                    check_reply("Tenang")
                    sleep(1.05)
                    check_reply("Tenang")
                    check_reply("Tenang")
                    check_reply("Ragu-Ragu")
                    packet = b'{"features":[0.64,55,0,0],"run_id":101}'
                    for state in ("Tenang", "Tenang", "Ragu-Ragu"):
                        check_reply(state, 101)
                    sleep(1.05)
                    check_reply("Ragu-Ragu", 101)
                    packet = b'{"features":[0.64,55,0,0],"run_id":102}'
                    check_reply("Tenang", 102)
                    client.sendto(b'{"features":[0.64,55,0,0],"run_id":101}', address)
                    check_reply("Tenang", 102)
                    check_reply("Ragu-Ragu", 102)
                    packet = b'{"features":[0.64,55,0,0],"run_id":103,"hesitation_look":false}'
                    for _ in range(4):
                        check_reply("Tenang", 103)
                    packet = packet.replace(b"false", b"true")
                    check_reply("Ragu-Ragu", 103)
                finally:
                    server.terminate()
